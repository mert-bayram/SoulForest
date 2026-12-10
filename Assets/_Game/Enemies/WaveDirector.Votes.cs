using Unity.Netcode;
using UnityEngine;
using Walogamejam.Network;

namespace Walogamejam.Enemies
{
    // Host-authoritative "ready" skip during preparation and the vote-kick. Clients only send requests.
    public sealed partial class WaveDirector
    {
        public const ulong NoVote = ulong.MaxValue;

        [Header("Vote kick")]
        [SerializeField, Min(5)] float kickVoteSeconds = 30f;

        readonly NetworkList<ulong> readyIds = new();
        readonly NetworkVariable<ulong> kickTarget = new(NoVote);
        readonly NetworkVariable<double> kickEnd = new();
        readonly NetworkList<ulong> kickYes = new();
        readonly NetworkList<ulong> kickNo = new();

        // ---------- Ready ----------

        public int ReadyCount => IsSpawned ? readyIds.Count : 0;
        public int ReadyTotal => IsSpawned ? CountPlayers() : 0;
        public bool IsReady(ulong clientId) => IsSpawned && readyIds.Contains(clientId);

        public void RequestToggleReady() => ToggleReadyRpc();

        [Rpc(SendTo.Server)]
        void ToggleReadyRpc(RpcParams rpc = default)
        {
            if (phase.Value != WavePhase.Preparation) return;
            ulong sender = rpc.Receive.SenderClientId;
            if (readyIds.Contains(sender)) readyIds.Remove(sender);
            else readyIds.Add(sender);
        }

        // Called from Update while preparing: everyone (standing or down) ready skips the remaining time.
        bool ServerAllReady()
        {
            int total = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                total++;
                if (!readyIds.Contains(client.ClientId)) return false;
            }
            return total > 0;
        }

        // ---------- Vote kick ----------

        public bool KickActive => IsSpawned && kickTarget.Value != NoVote;
        public ulong KickTarget => kickTarget.Value;
        public float KickRemaining => KickActive ? (float)System.Math.Max(0, kickEnd.Value - Now) : 0;
        public int KickYes => IsSpawned ? kickYes.Count : 0;
        public int KickNo => IsSpawned ? kickNo.Count : 0;
        public bool HasVoted(ulong clientId) => IsSpawned && (kickYes.Contains(clientId) || kickNo.Contains(clientId));

        public void RequestStartKick(ulong target) => StartKickRpc(target);
        public void RequestVote(bool yes) => KickVoteRpc(yes);

        [Rpc(SendTo.Server)]
        void StartKickRpc(ulong target, RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (KickActive || target == NetworkManager.ServerClientId || target == sender) return;
            if (!NetworkManager.ConnectedClients.ContainsKey(target)) return;
            kickYes.Clear();
            kickNo.Clear();
            kickTarget.Value = target;
            kickEnd.Value = Now + kickVoteSeconds;
            kickYes.Add(sender); // the starter votes yes
            ServerResolveKick();
        }

        [Rpc(SendTo.Server)]
        void KickVoteRpc(bool yes, RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!KickActive || sender == kickTarget.Value || HasVoted(sender)) return;
            (yes ? kickYes : kickNo).Add(sender);
            ServerResolveKick();
        }

        // Majority of connected players except the target. Ends early when decided either way.
        void ServerResolveKick()
        {
            if (!KickActive) return;
            ulong target = kickTarget.Value;
            if (!NetworkManager.ConnectedClients.ContainsKey(target))
            {
                ClearKick();
                return;
            }
            int voters = NetworkManager.ConnectedClientsList.Count - 1;
            int needed = voters / 2 + 1;
            if (kickYes.Count >= needed)
            {
                ClearKick();
                readyIds.Remove(target);
                NetworkManager.DisconnectClient(target, GameSession.VoteKickReason);
            }
            else if (voters - kickNo.Count < needed || Now >= kickEnd.Value)
            {
                ClearKick();
            }
        }

        void ClearKick()
        {
            kickTarget.Value = NoVote;
            kickYes.Clear();
            kickNo.Clear();
        }

        // Host tick for both features; drops votes/ready of clients that left.
        void TickVotes()
        {
            for (int i = readyIds.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClients.ContainsKey(readyIds[i])) readyIds.RemoveAt(i);
            for (int i = kickYes.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClients.ContainsKey(kickYes[i])) kickYes.RemoveAt(i);
            for (int i = kickNo.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClients.ContainsKey(kickNo[i])) kickNo.RemoveAt(i);
            ServerResolveKick();
        }
    }
}
