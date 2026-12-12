using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Economy;
using Walogamejam.Network;

namespace Walogamejam.Audio
{
    /// <summary>
    /// Player sounds read from replicated state on every peer (Player.prefab): hurt, down, revive, Q and E use
    /// (their cooldown starting) and, for the owner, level up. Attack sounds are played by the KnightCombat RPCs.
    /// </summary>
    [RequireComponent(typeof(KnightCombat))]
    public sealed class PlayerAudio : MonoBehaviour
    {
        KnightCombat combat;
        PlayerProgression progression;
        bool ready, wasDown;
        float lastHealth, lastShieldWait, lastSlamWait;
        int lastLevel;

        void Awake()
        {
            combat = GetComponent<KnightCombat>();
            progression = GetComponent<PlayerProgression>();
        }

        void Update()
        {
            if (!combat.IsSpawned)
            {
                ready = false;
                return;
            }
            float health = combat.Health, shieldWait = combat.ShieldWait, slamWait = combat.SlamWait;
            bool down = combat.IsDown;
            int level = progression != null && combat.IsOwner ? progression.Level : 0;
            if (!ready)
            {
                // First frame after spawn: take the state as it is, no sounds for it.
                ready = true;
                Remember(health, shieldWait, slamWait, down, level);
                return;
            }

            Vector3 at = transform.position + Vector3.up;
            if (down && !wasDown) AudioManager.Play(SoundId.PlayerDown, at);
            else if (!down && wasDown) AudioManager.Play(SoundId.PlayerRevive, at);
            else if (!down && health < lastHealth - .01f) AudioManager.Play(SoundId.PlayerHurt, at);

            // A cooldown that jumps up means the ability was just used (host set a new ready time).
            if (shieldWait > lastShieldWait + .25f) AudioManager.Play(AbilityQ(), at);
            if (slamWait > lastSlamWait + .25f) AudioManager.Play(AbilityE(), at);

            if (level > lastLevel && lastLevel > 0) AudioManager.Play2D(SoundId.LevelUp);
            Remember(health, shieldWait, slamWait, down, level);
        }

        void Remember(float health, float shieldWait, float slamWait, bool down, int level)
        {
            lastHealth = health;
            lastShieldWait = shieldWait;
            lastSlamWait = slamWait;
            wasDown = down;
            lastLevel = level;
        }

        SoundId AbilityQ() => combat.Character switch
        {
            CharacterClass.Mage => SoundId.MageQ,
            CharacterClass.Archer => SoundId.ArcherQ,
            _ => SoundId.KnightQ,
        };

        SoundId AbilityE() => combat.Character switch
        {
            CharacterClass.Mage => SoundId.MageE,
            CharacterClass.Archer => SoundId.ArcherE,
            _ => SoundId.KnightE,
        };
    }
}
