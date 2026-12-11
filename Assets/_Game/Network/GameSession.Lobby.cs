using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Walogamejam.Network
{
    // Lobby class choice; the "character" player property stores the lower-case name.
    public enum CharacterClass : byte { Knight, Mage, Archer }

    public partial class GameSession
    {
        public bool InLobby { get; private set; }
        public bool LocalReady => session == null ? soloReady : Ready(session.CurrentPlayer);
        public bool CanEdit => InLobby && CurrentMode != Mode.Client && !LocalReady && !IsBusy && !starting;
        public bool FriendlyFire => Setting("friendly", "0") == "1";
        public int WaveInterval => int.TryParse(Setting("interval", "60"), out var n) ? n : 60;
        public string LobbyError { get; private set; }
        public int Countdown => deadline < 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt(deadline - Time.unscaledTime));
        public IReadOnlyList<IReadOnlyPlayer> Members => session?.Players;
        public string HostId => session?.Host;
        bool soloReady, starting;
        CharacterClass soloCharacter;
        public CharacterClass LocalCharacter => session == null ? soloCharacter : CharacterOf(session.CurrentPlayer);
        public bool LocalMage => LocalCharacter == CharacterClass.Mage;
        public static CharacterClass CharacterOf(IReadOnlyPlayer player)
        {
            if (!player.Properties.TryGetValue("character", out var value)) return CharacterClass.Knight;
            return value.Value switch { "mage" => CharacterClass.Mage, "archer" => CharacterClass.Archer, _ => CharacterClass.Knight };
        }
        public static bool MageSelected(IReadOnlyPlayer player) => CharacterOf(player) == CharacterClass.Mage;

        // Class chosen in the lobby by the player that owns this network client (host applies it at spawn).
        public CharacterClass SpawnClass(ulong clientId)
        {
            if (session == null) return soloCharacter;
            foreach (var p in session.Players)
                if (p.Properties.TryGetValue("client", out var value) && ulong.TryParse(value.Value, out var id) && id == clientId)
                    return CharacterOf(p);
            return CharacterClass.Knight;
        }
        public bool SpawnAsMage(ulong clientId) => SpawnClass(clientId) == CharacterClass.Mage;

        public Task SelectMageAsync(bool mage) => SelectCharacterAsync(mage ? CharacterClass.Mage : CharacterClass.Knight);

        public async Task SelectCharacterAsync(CharacterClass character)
        {
            if (!InLobby || IsBusy || starting || LocalReady) return;
            if (session == null) { soloCharacter = character; return; }
            await SaveLobbyChange(async () =>
            {
                session.CurrentPlayer.SetProperty("character", new PlayerProperty(character.ToString().ToLowerInvariant()));
                await session.SaveCurrentPlayerDataAsync();
            });
        }
        string soloInterval = "60", soloFriendly = "0";
        float deadline = -1;

        static Dictionary<string, PlayerProperty> LobbyPlayerProperties() => new()
        {
            ["nickname"] = new PlayerProperty(PlayerProfile.Nickname),
            ["ready"] = new PlayerProperty("0")
        };

        public static string MemberName(IReadOnlyPlayer p) =>
            p.Properties.TryGetValue("nickname", out var nick) ? nick.Value : "Oyuncu";
        // "ready" holds the lobby round it was given in; returning from a match bumps the round, so old flags expire at once.
        public static bool Ready(IReadOnlyPlayer p) =>
            p.Properties.TryGetValue("ready", out var flag) && flag.Value == CurrentRound;
        static string CurrentRound => Instance != null ? Instance.Setting("round", "1") : "1";
        bool lobbyReturn;
        Unity.Netcode.NetworkSceneManager hookedScenes;

        string Setting(string key, string fallback)
        {
            if (session == null) return key == "interval" ? soloInterval : key == "friendly" ? soloFriendly : fallback;
            return session.Properties.TryGetValue(key, out var property) ? property.Value : fallback;
        }

        public static async Task<IList<ISessionInfo>> FindRoomsAsync()
        {
            await SignInAsync();
            return (await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions { Count = 50 })).Sessions;
        }

        public async Task ToggleReadyAsync()
        {
            if (!InLobby || IsBusy || starting) return;
            var ready = !LocalReady;
            if (session == null) { soloReady = ready; return; }
            await SaveLobbyChange(async () =>
            {
                session.CurrentPlayer.SetProperty("client", new PlayerProperty(networkManager.LocalClientId.ToString()));
                session.CurrentPlayer.SetProperty("ready", new PlayerProperty(ready ? CurrentRound : "0"));
                await session.SaveCurrentPlayerDataAsync();
            });
        }

        public async Task ConfigureAsync(int seconds, bool friendly)
        {
            if (!CanEdit) return;
            string interval = Mathf.Clamp(Mathf.RoundToInt(seconds / 5f) * 5, 10, 120).ToString();
            string fire = friendly ? "1" : "0";
            if (session == null) { soloInterval = interval; soloFriendly = fire; return; }
            await SaveLobbyChange(async () =>
            {
                var host = session.AsHost();
                host.SetProperty("interval", new SessionProperty(interval));
                host.SetProperty("friendly", new SessionProperty(fire));
                await host.SavePropertiesAsync();
            });
        }

        public async Task KickAsync(string id)
        {
            if (CurrentMode != Mode.Host || !InLobby || IsBusy || starting || id == HostId) return;
            await SaveLobbyChange(() => session.AsHost().RemovePlayerAsync(id));
        }

        async Task SaveLobbyChange(Func<Task> save)
        {
            SetBusy(true);
            LobbyError = null;
            try { await save(); }
            catch (Exception ex)
            {
                LobbyError = "Lobi güncellenemedi: " + ex.Message;
                if (session != null) try { await session.RefreshAsync(); } catch (Exception) { }
            }
            finally { SetBusy(false); }
        }

        bool EveryoneReady() => session == null ? soloReady :
            session.Players.Count > 0 && session.Players.All(Ready) &&
            (!networkManager.IsServer || networkManager.ConnectedClientsIds.Count == session.Players.Count);

        /// <summary>Host / solo: after a match, move everyone back to the lobby. Characters and settings stay, ready resets.</summary>
        public async Task ReturnToLobbyAsync()
        {
            if (!networkManager.IsServer || InLobby || lobbyReturn || returningToMenu) return;
            if (session != null)
            {
                try
                {
                    var host = session.AsHost();
                    int.TryParse(CurrentRound, out var round);
                    host.SetProperty("round", new SessionProperty((round + 1).ToString()));
                    host.IsLocked = false;
                    await host.SavePropertiesAsync();
                }
                catch (Exception ex) { LobbyError = "Lobi güncellenemedi: " + ex.Message; }
            }
            var status = networkManager.SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started) LobbyError = "Lobiye dönülemedi: " + status;
        }

        // Every peer: the host's load of the menu scene puts us back in the lobby before the menu UI enables.
        void OnLobbySceneEvent(SceneEvent e)
        {
            if (e.SceneName != menuSceneName || e.ClientId != networkManager.LocalClientId) return;
            if (e.SceneEventType == SceneEventType.Load)
            {
                lobbyReturn = true;
                InLobby = true;
                soloReady = false;
                deadline = -1;
                if (session != null) _ = ClearReadyAsync();
                Changed?.Invoke();
            }
            else if (e.SceneEventType == SceneEventType.LoadComplete) lobbyReturn = false;
        }

        async Task ClearReadyAsync()
        {
            try
            {
                session.CurrentPlayer.SetProperty("ready", new PlayerProperty("0"));
                await session.SaveCurrentPlayerDataAsync();
            }
            catch (Exception) { }
        }

        void Update()
        {
            if (networkManager.SceneManager != hookedScenes)
            {
                if (hookedScenes != null) hookedScenes.OnSceneEvent -= OnLobbySceneEvent;
                hookedScenes = networkManager.SceneManager;
                if (hookedScenes != null) hookedScenes.OnSceneEvent += OnLobbySceneEvent;
            }
            if (lobbyReturn) return;
            if (InLobby && SceneManager.GetActiveScene().name == gameSceneName) { InLobby = false; Changed?.Invoke(); }
            if (!InLobby || starting || returningToMenu) return;
            PollLobby();
            if (IsBusy || !EveryoneReady()) { deadline = -1; return; }
            if (deadline < 0) deadline = Time.unscaledTime + 3;
            if (networkManager.IsServer && Time.unscaledTime >= deadline) StartReadyMatch();
        }

        // Lobby changes (ready, class, settings) normally arrive as lobby events. When the event socket drops,
        // the local view freezes (seen: host never saw a client's ready). A quiet refresh every few seconds covers that.
        const float LobbyPollSeconds = 3f;
        float nextLobbyPoll;
        bool polling;

        async void PollLobby()
        {
            if (session == null || polling || IsBusy || Time.unscaledTime < nextLobbyPoll) return;
            nextLobbyPoll = Time.unscaledTime + LobbyPollSeconds;
            polling = true;
            try
            {
                await session.RefreshAsync();
                Changed?.Invoke();
            }
            catch (Exception ex) { Debug.LogWarning("[Lobi] Yenileme başarısız: " + ex.Message); }
            finally { polling = false; }
        }

        async void StartReadyMatch()
        {
            starting = true;
            try
            {
                if (session != null)
                {
                    var host = session.AsHost();
                    host.IsLocked = true;
                    await host.SavePropertiesAsync();
                    await session.RefreshAsync();
                }
                if (returningToMenu) return;
                if (EveryoneReady())
                {
                    var result = networkManager.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
                    if (result != SceneEventProgressStatus.Started) throw new InvalidOperationException(result.ToString());
                    InLobby = false;
                    Changed?.Invoke();
                }
            }
            catch (Exception ex) { LobbyError = "Maç başlatılamadı: " + ex.Message; }
            finally
            {
                if (InLobby && !returningToMenu)
                {
                    if (session != null && session.IsHost && session.IsLocked)
                    {
                        session.AsHost().IsLocked = false;
                        await SaveLobbyChange(() => session.AsHost().SavePropertiesAsync());
                    }
                    if (LobbyError != null && LocalReady)
                    {
                        if (session == null) soloReady = false;
                        else
                        {
                            session.CurrentPlayer.SetProperty("ready", new PlayerProperty("0"));
                            try { await session.SaveCurrentPlayerDataAsync(); } catch (Exception) { }
                        }
                    }
                }
                deadline = -1;
                starting = false;
            }
        }
    }
}
