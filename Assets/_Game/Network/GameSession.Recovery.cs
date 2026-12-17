using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Turrets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulForest.Network
{
    public partial class GameSession : IMigrationDataHandler
    {
        readonly Dictionary<ulong, string> keys = new();
        readonly byte[] ticket = Guid.NewGuid().ToByteArray();
        byte[] backup;
        RunCheckpoint restoring;
        float peersUntil;
        bool recovering, migrating, matchEnded;
        readonly HashSet<string> roster = new();
        int recoveryAttempt;
        internal string RunKey => session == null ? null : session.Id + "/" + CurrentRound;
        internal bool WaitForPeers => session != null && Time.realtimeSinceStartup < peersUntil &&
            networkManager.ConnectedClientsList.Count < session.Players.Count;

        static string Key(byte[] data)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(data));
        }

        void ConfigureOnline()
        {
            keys.Clear();
            ClearCheckpoint();
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.ConnectionData = ticket;
            networkManager.ConnectionApprovalCallback = Approve;
        }

        // A reconnect uses the same opaque session ticket, never a nickname or recycled NGO ID.
        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool local = request.ClientNetworkId == NetworkManager.ServerClientId;
            byte[] payload = local ? ticket : request.Payload;
            response.CreatePlayerObject = false;
            response.Approved = false;
            if (payload == null || payload.Length != 16) return;
            string key = Key(payload);
            if (!local && ClientFor(key) != ulong.MaxValue) return;
            if (!local && session != null && session.IsLocked && roster.Count != 0 && !roster.Contains(key)) return;
            keys[request.ClientNetworkId] = key;
            response.Approved = true;
        }

        internal string KeyFor(ulong client) => keys.TryGetValue(client, out var id) ? id : string.Empty;

        internal ulong ClientFor(string key)
        {
            foreach (var pair in keys)
                if (pair.Value == key && networkManager.ConnectedClients.ContainsKey(pair.Key)) return pair.Key;
            return ulong.MaxValue;
        }

        internal void ReservePlayer(PlayerWallet wallet)
        {
            var arena = WaveDirector.Instance;
            if (returningToMenu || quitting || InLobby || !arena || !arena.IsSpawned || CurrentMode != Mode.Host ||
                arena.Phase is WavePhase.WaitingForPlayers or WavePhase.Defeat) return;
            var key = KeyFor(wallet.OwnerClientId);
            if (string.IsNullOrEmpty(key)) return;
            if (wallet.TryGetComponent<TurretPlacer>(out var placer)) placer.ServerCancel();
            arena.Reserve(wallet.Capture(key), wallet.OwnerClientId);
        }

        internal static byte[] Encode(RunCheckpoint state)
        {
            byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(state));
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Fastest, true))
                gzip.Write(json, 0, json.Length);
            return output.ToArray();
        }

        internal static RunCheckpoint Decode(byte[] data)
        {
            if (data == null || data.Length <= LobbyState.Length) return null;
            using var gzip = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            return JsonUtility.FromJson<RunCheckpoint>(reader.ReadToEnd());
        }

        internal void ClearCheckpoint()
        {
            backup = null;
            restoring = null;
            matchEnded = false;
            roster.Clear();
            peersUntil = 0;
        }

        internal void MatchEnded()
        {
            ClearCheckpoint();
            matchEnded = true;
        }

        void RememberRoster(RunCheckpoint state)
        {
            if (state == null) return;
            foreach (var p in state.players) roster.Add(p.key);
        }

        internal void SaveCheckpoint(RunCheckpoint state)
        {
            RememberRoster(state);
            backup = Encode(state);
            // Keep a peer copy even if Lobby has not finished its periodic upload yet.
            WaveDirector.Instance.MirrorCheckpointRpc(backup);
        }

        internal void Mirror(byte[] data)
        {
            backup = data;
            if (roster.Count == 0) RememberRoster(Decode(data));
        }
        // Lobby rejects zero-length migration uploads even before the first wave.
        static readonly byte[] LobbyState = { 0 };
        byte[] IMigrationDataHandler.Generate() => backup ?? LobbyState;

        void IMigrationDataHandler.Apply(byte[] data)
        {
            if (backup == null && !matchEnded && session != null && session.IsLocked && data?.Length > LobbyState.Length)
                Mirror(data);
        }

        void HostChanged(string host)
        {
            if (quitting || returningToMenu || session == null) return;
            migrating = true;
            BeginRecovery();
        }

        void MigrationFailed(SessionError error)
        {
            if (!returningToMenu && !quitting) _ = ReturnToMenuAsync(L10n.T("Oturum aktarılamadı. ") + error);
        }

        void Migrated()
        {
            if (returningToMenu || quitting || session == null) return;
            recoveryAttempt++;
            migrating = recovering = false;
            CurrentMode = session.IsHost ? Mode.Host : Mode.Client;
            UnhookNetwork();
            HookNetwork();
            if (session.IsHost)
            {
                keys[networkManager.LocalClientId] = Key(ticket);
                if (matchEnded)
                {
                    InLobby = false;
                    _ = ReturnToLobbyAsync();
                    return;
                }
                if (session.IsLocked)
                {
                    restoring = Decode(backup);
                    peersUntil = Time.realtimeSinceStartup + 12;
                    InLobby = false;
                    var status = networkManager.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
                    if (status != SceneEventProgressStatus.Started)
                        _ = ReturnToMenuAsync(L10n.T("Maç geri yüklenemedi. ") + status);
                }
                else
                {
                    ClearCheckpoint();
                    InLobby = true;
                    if (SceneManager.GetActiveScene().name != menuSceneName)
                        _ = LoadMenuAfterMigration();
                }
            }
            Changed?.Invoke();
        }

        async Task LoadMenuAfterMigration()
        {
            await Task.Yield();
            if (this && !returningToMenu && networkManager.IsServer &&
                networkManager.SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single) != SceneEventProgressStatus.Started)
                await ReturnToMenuAsync(L10n.T("Lobi geri yüklenemedi."));
        }

        void BeginRecovery()
        {
            if (recovering || returningToMenu || quitting) return;
            recovering = true;
            _ = RecoverAsync(++recoveryAttempt);
        }

        bool StillRecovering(int attempt) => this && !quitting && !returningToMenu && session != null &&
            recovering && recoveryAttempt == attempt;

        async Task RecoverAsync(int attempt)
        {
            float deadline = Time.realtimeSinceStartup + 60;
            while (StillRecovering(attempt) && Time.realtimeSinceStartup < deadline)
            {
                await Task.Delay(3000);
                if (!StillRecovering(attempt)) return;
                try
                {
                    await session.RefreshAsync();
                    if (!StillRecovering(attempt) || migrating || session.IsHost || networkManager.IsListening ||
                        networkManager.ShutdownInProgress || !session.Properties.TryGetValue(NetworkPropertyKey, out var property)) continue;
                    // When the host is unchanged, only this client's old Relay allocation was lost.
                    var metadata = JsonUtility.FromJson<RelayDetails>(property.Value);
                    if (metadata == null || string.IsNullOrEmpty(metadata.RelayJoinCode) || metadata.HostId != session.Host) continue;
                    var join = await RelayService.Instance.JoinAllocationAsync(metadata.RelayJoinCode);
                    if (!StillRecovering(attempt) || migrating || networkManager.IsListening) continue;
                    networkManager.GetComponent<UnityTransport>().SetRelayServerData(AllocationUtils.ToRelayServerData(join, "dtls"));
                    if (!networkManager.StartClient()) continue;
                    while (StillRecovering(attempt) && networkManager.IsListening && !networkManager.IsConnectedClient &&
                        Time.realtimeSinceStartup < deadline) await Task.Delay(150);
                    if (StillRecovering(attempt) && !migrating && networkManager.IsConnectedClient)
                    {
                        recovering = false;
                        return;
                    }
                }
                catch (Exception ex) { Debug.LogWarning("[Session] Recovery pending: " + ex.Message); }
            }
            if (StillRecovering(attempt)) await ReturnToMenuAsync(L10n.T("Bağlantı yeniden kurulamadı."));
        }

        [Serializable]
        sealed class RelayDetails
        {
            public string RelayJoinCode = "", HostId = "";
        }
    }
}
