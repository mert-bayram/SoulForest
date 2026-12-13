using System.Collections.Generic;
using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Economy;

namespace Walogamejam.Enemies
{
    // Team-wide augment effects ([T], CONTENT_CATALOG "Yan Etki eklentileri"). Host only. Every player's copies are summed,
    // so several players (or copies) stack. Wave start applies enemy health/count/elites; next-wave cards are one-shot.
    public sealed partial class WaveDirector
    {
        [Header("Augments (Ruh Değişimi swap interval, seconds)")]
        [SerializeField] Vector2 swapInterval = new(25, 40);

        int nextWaveHealthPct, nextWaveCountPct;
        readonly Dictionary<ulong, double> nextSwap = new();

        // Host (PlayerWallet, card picked): add to the next wave only.
        internal void ServerAddNextWave(AugStat stat, int value)
        {
            if (!IsServer) return;
            if (stat == AugStat.NextWaveHealth) nextWaveHealthPct += value;
            else if (stat == AugStat.NextWaveCount) nextWaveCountPct += value;
        }

        int TeamBonus(AugStat stat)
        {
            int sum = 0;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerWallet>(out var w)) sum += w.Bonus(stat);
            return sum;
        }

        // Host, StartWave after the base numbers: returns the extra elites; scales health and normal count in place.
        int ApplyTeamAugments(int number, ref float normals)
        {
            if (number == 1) nextWaveHealthPct = nextWaveCountPct = 0;
            float health = 1f + .01f * (TeamBonus(AugStat.EnemyHealth) + nextWaveHealthPct);
            float count = 1f + .01f * (TeamBonus(AugStat.EnemyCount) + nextWaveCountPct);
            waveHealthMul *= Mathf.Max(.1f, health);
            normals *= Mathf.Max(0f, count);
            nextWaveHealthPct = 0;
            // Boss-only waves have no ordinary enemies. Carry the penalty to the next regular wave.
            if (number % bossEvery != 0) nextWaveCountPct = 0;
            nextSwap.Clear();
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                if (client.PlayerObject.TryGetComponent<PlayerWallet>(out var w) && client.PlayerObject.TryGetComponent<PlayerProgression>(out var p))
                    p.ServerShuffleStats(w.Bonus(AugStat.StatShuffle));
            }
            return elitePrefab != null ? Mathf.Max(0, TeamBonus(AugStat.EliteExtra)) : 0;
        }

        // Host, active wave: Ruh Değişimi swaps the holder with a random standing team mate every 25-40 s (shorter with copies).
        void TickSwaps()
        {
            var clients = NetworkManager.ConnectedClientsList;
            if (clients.Count < 2) return;
            foreach (var client in clients)
            {
                var body = client.PlayerObject;
                if (body == null || !body.TryGetComponent<PlayerWallet>(out var w)) continue;
                int copies = w.Bonus(AugStat.Swap);
                if (copies <= 0) continue;
                if (!nextSwap.TryGetValue(client.ClientId, out var at))
                {
                    nextSwap[client.ClientId] = Now + Random.Range(swapInterval.x, swapInterval.y) / copies;
                    continue;
                }
                if (Now < at) continue;
                nextSwap[client.ClientId] = Now + Random.Range(swapInterval.x, swapInterval.y) / copies;
                var me = body.GetComponent<KnightCombat>();
                if (me == null || me.IsDown) continue;
                var mates = new List<KnightCombat>();
                foreach (var other in clients)
                {
                    var k = other.PlayerObject != null ? other.PlayerObject.GetComponent<KnightCombat>() : null;
                    if (k != null && k != me && !k.IsDown) mates.Add(k);
                }
                if (mates.Count == 0) continue;
                var mate = mates[Random.Range(0, mates.Count)];
                Vector3 a = me.transform.position, b = mate.transform.position;
                me.ServerTeleport(b);
                mate.ServerTeleport(a);
            }
        }

        // Host, enemy death: the killer's Mezar Soyucu roll (bosses excluded).
        void RollRareDrop(Vector3 at, bool boss, ulong killer)
        {
            if (boss || !NetworkManager.ConnectedClients.TryGetValue(killer, out var client) || client.PlayerObject == null) return;
            if (client.PlayerObject.TryGetComponent<KnightCombat>(out var knight)) knight.ServerRollRareDrop(at);
        }
    }
}
