using System;
using System.Collections.Generic;
using SoulForest.Combat;
using SoulForest.Turrets;
using UnityEngine;

namespace SoulForest.Network
{
    // References to players must survive a change in NGO client IDs.
    [Serializable]
    internal sealed class RunCheckpoint
    {
        public int wave, bank, nextHealth, nextCount;
        public bool preparation;
        public float seconds;
        public List<RunPlayer> players = new();
        public List<RunTurret> turrets = new();
    }

    [Serializable]
    internal sealed class RunPlayer
    {
        public string key;
        public Vector3 position;
        public int gold, xp, points, awarded, owned, levels, dealState, dealWave;
        public int[] ranks, cards, deal;
        public float hp, mana, goldCarry, xpCarry, q, e;
        public CharacterClass character;
        public WeaponKind weapon;
        public float damage, friendly, standing;
        public long transferAt;

        public void Reserve(long now)
        {
            if (transferAt == 0) transferAt = now + 30000;
        }

        public int TransferDue(long now)
        {
            if (transferAt <= 0 || now < transferAt) return 0;
            transferAt = -1;
            int amount = gold;
            gold = 0;
            return amount;
        }
    }

    [Serializable]
    internal sealed class RunTurret
    {
        public Vector3 position;
        public float yaw, hp, repair;
        public string owner;
    }
}
