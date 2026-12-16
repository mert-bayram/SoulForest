using System;
using System.Collections.Generic;
using SoulForest.Economy;
using SoulForest.Network;
using SoulForest.Turrets;
using Unity.Netcode;
using UnityEngine;

namespace SoulForest.Enemies
{
    public sealed partial class WaveDirector
    {
        readonly Dictionary<string, RunPlayer> away = new();
        readonly Dictionary<Turret, string> absentBuyers = new();
        float nextBackup;
        RunCheckpoint restart;

        internal void Reserve(RunPlayer player, ulong oldId)
        {
            player.Reserve(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            away[player.key] = player;
            foreach (var t in Turrets)
                if (t && t.Buyer == oldId) absentBuyers[t] = player.key;
        }

        void TransferExpired()
        {
            if (away.Count == 0) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var player in away.Values) ServerBankDeposit(player.TransferDue(now));
        }

        internal void Rejoin(PlayerWallet wallet, string key)
        {
            TransferExpired();
            if (!away.Remove(key, out var state)) return;
            wallet.Restore(state);
            if (state.dealWave > 0 && (state.dealWave <= Wave || Phase == WavePhase.Active))
                wallet.ServerClearGamble();
            foreach (var turret in Turrets)
                if (turret && absentBuyers.TryGetValue(turret, out var buyer) && buyer == key)
                {
                    turret.Reassign(wallet.OwnerClientId);
                    absentBuyers.Remove(turret);
                }
        }

        // In combat retain the wave-start economy. Replaying a wave cannot duplicate its drops.
        void Checkpoint(int number, bool shopping)
        {
            var game = GameSession.Instance;
            if (!game || game.CurrentMode != GameSession.Mode.Host || !IsServer || number < 1) return;
            var snapshot = new RunCheckpoint
            {
                wave = number, bank = Bank, preparation = shopping, seconds = PrepRemaining,
                nextHealth = nextWaveHealthPct, nextCount = nextWaveCountPct
            };
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (!client.PlayerObject || !client.PlayerObject.TryGetComponent<PlayerWallet>(out var w)) continue;
                var state = w.Capture(game.KeyFor(client.ClientId));
                if (w.TryGetComponent<TurretPlacer>(out var placer))
                    placer.IncludeUnplacedRefund(snapshot, state);
                snapshot.players.Add(state);
            }
            foreach (var player in away.Values) snapshot.players.Add(player);
            foreach (var turret in Turrets)
            {
                if (!turret || !turret.IsSpawned) continue;
                snapshot.turrets.Add(new RunTurret
                {
                    position = turret.transform.position, yaw = turret.transform.eulerAngles.y,
                    hp = turret.Health, repair = turret.RepairProgress,
                    owner = absentBuyers.TryGetValue(turret, out var key) ? key : game.KeyFor(turret.Buyer)
                });
            }
            game.SaveCheckpoint(snapshot);
            nextBackup = Time.unscaledTime + 2;
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        internal void MirrorCheckpointRpc(byte[] data)
        {
            if (GameSession.Instance) GameSession.Instance.Mirror(data);
        }

        internal void Recover(RunCheckpoint snapshot)
        {
            restart = snapshot;
            phase.Value = WavePhase.WaitingForPlayers;
            waitDeadline = 0;
        }

        void BeginRun()
        {
            if (restart == null) { StartWave(1); return; }
            var state = restart;
            restart = null;
            var game = GameSession.Instance;
            wave.Value = state.wave;
            bank.Value = state.bank;
            nextWaveHealthPct = state.nextHealth;
            nextWaveCountPct = state.nextCount;
            foreach (var player in state.players) Reserve(player, ulong.MaxValue);
            Turret prefab = null;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var obj = client.PlayerObject;
                if (!obj) continue;
                Rejoin(obj.GetComponent<PlayerWallet>(), game.KeyFor(client.ClientId));
                if (!prefab && obj.TryGetComponent<TurretPlacer>(out var placer)) prefab = placer.Prefab;
            }
            if (prefab)
                foreach (var item in state.turrets)
                {
                    ulong id = game.ClientFor(item.owner);
                    var turret = Instantiate(prefab, item.position, Quaternion.Euler(0, item.yaw, 0));
                    turret.SetBuyer(id);
                    turret.NetworkObject.Spawn(true);
                    turret.Restore(item);
                    if (id == ulong.MaxValue) absentBuyers[turret] = item.owner;
                }
            if (state.preparation)
            {
                phase.Value = WavePhase.Preparation;
                phaseEnd.Value = Now + Mathf.Max(5, state.seconds);
                Checkpoint(state.wave, true);
            }
            else StartWave(state.wave, true);
        }
    }
}
