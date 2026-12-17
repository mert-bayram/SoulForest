using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulForest.Network
{
    /// <summary>
    /// Owns one play session: Host (Relay, shows a join code), Join by code, or offline Single Player.
    /// Lives on the NetworkManager object of the MainMenu scene (DontDestroyOnLoad through NetworkManager).
    /// The host moves everyone to the game scene with NGO scene management and spawns players there.
    /// Returning to the menu destroys this object; the MainMenu scene creates a fresh one.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public partial class GameSession : MonoBehaviour
    {
        public enum Mode { None, SinglePlayer, Host, Client }

        public static GameSession Instance { get; private set; }

        /// <summary>Message the main menu shows after returning (disconnect reason etc.).</summary>
        public static string PendingMenuMessage { get; set; }

        /// <summary>Disconnect reason the host sends to a vote-kicked client; shown as-is in the menu.</summary>
        public const string VoteKickReason = "Oylamayla atıldın.";

        [SerializeField] string gameSceneName = "ForestArena";
        [SerializeField] string menuSceneName = "MainMenu";
        [SerializeField] NetworkObject playerPrefab;
        [SerializeField, Range(1, 4)] int maxPlayers = 4;
        [Tooltip("Max seconds to wait for leaving the online session before returning to the menu anyway.")]
        [SerializeField] float leaveTimeout = 5f;

        NetworkManager networkManager;
        ISession session;
        bool returningToMenu;
        bool quitting;

        public Mode CurrentMode { get; private set; }
        public bool IsBusy { get; private set; }
        public string SessionCode => session?.Code;

        /// <summary>Raised when mode, busy state or code changes.</summary>
        public event Action Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            networkManager = GetComponent<NetworkManager>();
            networkManager.NetworkConfig.LoadSceneTimeOut = 30;
        }

        void OnApplicationQuit()
        {
            quitting = true;
            Economy.PersistentProgress.Settle();
        }

        void OnDestroy()
        {
            UnhookNetwork();
            UnhookSession();
            if (Instance == this)
                Instance = null;
        }

        // ---------- Public API (called by the menu / overlay) ----------

        /// <summary>Starts an offline local host. No Unity Services, no internet.</summary>
        public string StartSinglePlayer()
        {
            if (IsBusy || CurrentMode != Mode.None)
                return L10n.T("Zaten bir oturum açık.");

            networkManager.NetworkConfig.ConnectionApproval = false;
            networkManager.ConnectionApprovalCallback = null;
            networkManager.NetworkConfig.ConnectionData = Array.Empty<byte>();
            if (networkManager.NetworkConfig.NetworkTransport is UnityTransport transport)
                transport.SetConnectionData(true, "127.0.0.1", 0, "127.0.0.1"); // loopback only, any free port

            if (!networkManager.StartHost())
                return L10n.T("Tek oyunculu oyun başlatılamadı.");

            EnterSession(Mode.SinglePlayer);
            return null;
        }

        /// <summary>Main menu "Tek oyunculu": local host without a lobby page; the match starts at once with this pick.</summary>
        public string StartSinglePlayerMatch(int pick)
        {
            var error = StartSinglePlayer();
            if (error != null) return error;
            soloPick = NormalizePick(pick);
            soloReady = true; // the lobby Update starts the match on the next frame (no countdown in single player)
            return null;
        }

        /// <summary>Creates an online session over Relay. Returns null on success, else a player-facing error.</summary>
        public async Task<string> HostAsync(bool isPrivate = true)
        {
            if (IsBusy || CurrentMode != Mode.None)
                return L10n.T("Zaten bir oturum açık.");

            SetBusy(true);
            try
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                await SignInAsync();
                long signIn = timer.ElapsedMilliseconds;
                var region = await ResolveRegionAsync();
                long resolve = timer.ElapsedMilliseconds;
                ConfigureOnline();
                var options = new SessionOptions
                {
                    MaxPlayers = maxPlayers,
                    IsPrivate = isPrivate,
                    Name = PlayerProfile.Nickname + " · Orman",
                    PlayerProperties = LobbyPlayerProperties(),
                }.WithHostMigration(this).WithRelayNetwork(new RelayNetworkOptions(region, preserveRegion: true)); // preserve: region is stored in the session for display

                session = await MultiplayerService.Instance.CreateSessionAsync(options);
                long create = timer.ElapsedMilliseconds;
                EnterSession(Mode.Host);
                LogRelayRegion(region);
                Debug.Log($"[Oturum] Host süreleri: giriş {signIn} ms, bölge {resolve - signIn} ms, oturum+Relay+NGO {create - resolve} ms, toplam {timer.ElapsedMilliseconds} ms");
                return null;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await AbandonSessionAsync();
                return SessionErrorMessages.ForHost(e);
            }
            finally
            {
                SetBusy(false);
            }
        }

        /// <summary>Joins a session by its code. Returns null on success, else a player-facing error.</summary>
        public async Task<string> JoinAsync(string code, bool byId = false)
        {
            if (IsBusy || CurrentMode != Mode.None)
                return L10n.T("Zaten bir oturum açık.");

            code = (code ?? string.Empty).Trim();
            if (code.Length == 0)
                return L10n.T("Önce oda kodunu gir.");

            SetBusy(true);
            try
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                await SignInAsync();
                long signIn = timer.ElapsedMilliseconds;
                // Completes after the NGO client connected and synchronized (game scene loaded).
                ConfigureOnline();
                var options = new JoinSessionOptions { PlayerProperties = LobbyPlayerProperties() }.WithHostMigration(this);
                session = byId ? await MultiplayerService.Instance.JoinSessionByIdAsync(code, options)
                    : await MultiplayerService.Instance.JoinSessionByCodeAsync(code.ToUpperInvariant(), options);
                long joined = timer.ElapsedMilliseconds;
                EnterSession(Mode.Client);
                LogRelayRegion(null);
                Debug.Log($"[Oturum] Katılma süreleri: giriş {signIn} ms, katılma+Relay+NGO {joined - signIn} ms, toplam {timer.ElapsedMilliseconds} ms");
                return null;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await AbandonSessionAsync();
                return SessionErrorMessages.ForJoin(e);
            }
            finally
            {
                SetBusy(false);
            }
        }

        /// <summary>Leaves the current session (or single player) and loads the main menu.</summary>
        public Task LeaveAsync() => ReturnToMenuAsync(null);

        // ---------- Session lifecycle ----------

        static Task signingIn;
        static Task SignInAsync()
        {
            if (signingIn == null || signingIn.IsCompleted) signingIn = EnsureSignedInAsync();
            return signingIn;
        }

        static async Task EnsureSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            var auth = AuthenticationService.Instance;
            if (!auth.IsSignedIn)
            {
                // Fresh anonymous id per process: two game instances on one PC (or Multiplayer Play Mode
                // clones) share PlayerPrefs and would otherwise sign in as the same player.
                auth.ClearSessionToken();
                await auth.SignInAnonymouslyAsync();
            }
        }

        void EnterSession(Mode mode)
        {
            CurrentMode = mode;
            HookNetwork();
            HookSession();

            InLobby = true;
            Changed?.Invoke();
        }

        /// <summary>Cleans up after a failed host/join attempt and stays in the menu.</summary>
        async Task AbandonSessionAsync()
        {
            var failed = session;
            session = null;
            if (failed != null)
                await LeaveWithTimeoutAsync(failed);
            else if (networkManager != null && networkManager.IsListening)
                networkManager.Shutdown();
        }

        async Task ReturnToMenuAsync(string message)
        {
            if (returningToMenu || quitting)
                return;
            returningToMenu = true;
            Economy.PersistentProgress.Settle();
            SetBusy(true);
            UnhookNetwork();
            UnhookSession();
            await Task.Yield(); // leave NGO / UI callbacks before tearing down

            if (session != null)
                await LeaveWithTimeoutAsync(session); // also stops NGO
            if (networkManager != null && networkManager.IsListening && !networkManager.ShutdownInProgress)
                networkManager.Shutdown();

            session = null;
            CurrentMode = Mode.None;
            PendingMenuMessage = message;

            if (quitting || this == null)
                return;
            // Destroy now (not end of frame) so the old NetworkManager/GameSession are gone before
            // the menu scene's fresh ones run Awake/OnEnable and register as singletons.
            var menu = menuSceneName;
            DestroyImmediate(gameObject);
            SceneManager.LoadScene(menu, LoadSceneMode.Single);
        }

        async Task LeaveWithTimeoutAsync(ISession s)
        {
            try
            {
                var leave = s.LeaveAsync();
                var finished = await Task.WhenAny(leave, Task.Delay(TimeSpan.FromSeconds(leaveTimeout)));
                if (finished == leave)
                    await leave; // surface exceptions
                else
                    Debug.LogWarning("[GameSession] Oturumdan çıkış zaman aşımına uğradı; yine de menüye dönülüyor.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSession] Oturumdan çıkarken hata (yok sayıldı): {e.Message}");
            }
        }

        void SetBusy(bool busy)
        {
            IsBusy = busy;
            Changed?.Invoke();
        }

        // ---------- Callbacks ----------

        void HookNetwork()
        {
            networkManager.OnClientStopped += OnNetcodeStopped;
            if (networkManager.IsServer)
                networkManager.SceneManager.OnSceneEvent += OnServerSceneEvent;
        }

        void UnhookNetwork()
        {
            if (networkManager == null)
                return;
            networkManager.OnClientStopped -= OnNetcodeStopped;
            if (networkManager.SceneManager != null)
                networkManager.SceneManager.OnSceneEvent -= OnServerSceneEvent;
        }

        void HookSession()
        {
            if (session == null)
                return;
            session.RemovedFromSession += OnRemovedFromSession;
            session.SessionHostChanged += HostChanged;
            session.SessionMigrated += Migrated;
            session.Network.MigrationFailed += MigrationFailed;
            session.Deleted += OnRemovedFromSession;
        }

        void UnhookSession()
        {
            if (session == null)
                return;
            session.RemovedFromSession -= OnRemovedFromSession;
            session.SessionHostChanged -= HostChanged;
            session.SessionMigrated -= Migrated;
            session.Network.MigrationFailed -= MigrationFailed;
            session.Deleted -= OnRemovedFromSession;
        }

        void OnNetcodeStopped(bool wasHost)
        {
            if (CurrentMode == Mode.None)
                return;

            string message;
            if (CurrentMode == Mode.Client)
            {
                var reason = networkManager.DisconnectReason;
                if (session != null && reason != VoteKickReason && reason != LoadTimeoutReason)
                {
                    BeginRecovery();
                    return;
                }
                message = reason == VoteKickReason || reason == LoadTimeoutReason ? L10n.T(reason)
                    : string.IsNullOrEmpty(reason)
                    ? L10n.T("Host ile bağlantı koptu. Host oyundan çıkmış veya internet kesilmiş olabilir.")
                    : L10n.F("Host ile bağlantı koptu: {0}", reason);
            }
            else
            {
                message = L10n.T("Ağ oturumu beklenmedik şekilde kapandı.");
            }
            _ = ReturnToMenuAsync(message);
        }

        void OnRemovedFromSession()
        {
            if (CurrentMode == Mode.Client)
                _ = ReturnToMenuAsync(L10n.T("Oda kapandı veya odadan çıkarıldın."));
        }

        /// <summary>Server only: spawn a player for everyone who reaches the game scene.</summary>
        void OnServerSceneEvent(SceneEvent sceneEvent)
        {
            switch (sceneEvent.SceneEventType)
            {
                case SceneEventType.LoadEventCompleted when sceneEvent.SceneName == gameSceneName:
                    if (restoring != null && Enemies.WaveDirector.Instance)
                    {
                        Enemies.WaveDirector.Instance.Recover(restoring);
                        restoring = null;
                    }
                    foreach (var clientId in sceneEvent.ClientsThatCompleted)
                        SpawnPlayer(clientId);
                    foreach (var id in sceneEvent.ClientsThatTimedOut)
                        DropUnloaded(id);
                    break;

                // A client that joins later finishes synchronizing into the already loaded game scene.
                case SceneEventType.SynchronizeComplete when SceneManager.GetActiveScene().name == gameSceneName:
                    SpawnPlayer(sceneEvent.ClientId);
                    break;
            }
        }

        internal void DropUnloaded(ulong id)
        {
            if (networkManager.IsServer && id != networkManager.LocalClientId &&
                networkManager.ConnectedClients.TryGetValue(id, out var client) && client.PlayerObject == null)
                networkManager.DisconnectClient(id, LoadTimeoutReason);
        }

        internal void AbortLoading() => _ = ReturnToMenuAsync(L10n.T(LoadTimeoutReason));

        const string LoadTimeoutReason = "Harita zamanında yüklenemedi.";

        void SpawnPlayer(ulong clientId)
        {
            if (!networkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject != null)
                return;

            // PlayerMovement moves the owner to its spawn point in OnNetworkSpawn.
            var player = Instantiate(playerPrefab);
            player.SpawnAsPlayerObject(clientId, destroyWithScene: true);
            if (CurrentMode == Mode.Host && Enemies.WaveDirector.Instance)
                Enemies.WaveDirector.Instance.Rejoin(player.GetComponent<Economy.PlayerWallet>(), KeyFor(clientId));
        }
    }
}
