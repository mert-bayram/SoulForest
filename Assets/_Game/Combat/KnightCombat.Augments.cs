using Unity.Netcode;
using UnityEngine;
using Walogamejam.Audio;
using Walogamejam.Economy;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    // Yan Etki augments that need synced state or effects on every peer (CONTENT_CATALOG "Yan Etki eklentileri").
    // Stat math lives where it is used (DealHit, TakeDamage, Pay, movement); augment copies are only readable on the
    // host and the owner, so whatever other peers must see is pushed here by the host.
    public partial class KnightCombat
    {
        // Dev Kesici: melee weapon size (visual on every peer + swing/spin reach on the host).
        readonly NetworkVariable<float> meleeScale = new(1f);
        Vector3 doubleswordBaseScale, katanaBaseScale;
        bool meleeScaleCached;
        float shownMeleeScale = -1;

        float MeleeScale => Mathf.Max(.1f, meleeScale.Value);

        // Host (PlayerProgression.ServerApply).
        public void ServerSetMeleeScale(float scale)
        {
            if (IsServer && IsSpawned && !Mathf.Approximately(meleeScale.Value, scale)) meleeScale.Value = scale;
        }

        // Every peer, from Update: resize the held melee visuals when the synced scale changes.
        void UpdateMeleeScale()
        {
            if (!meleeScaleCached)
            {
                meleeScaleCached = true;
                if (doubleswordVisual != null) doubleswordBaseScale = doubleswordVisual.transform.localScale;
                if (katanaVisual != null) katanaBaseScale = katanaVisual.transform.localScale;
            }
            float scale = MeleeScale;
            if (Mathf.Approximately(scale, shownMeleeScale)) return;
            shownMeleeScale = scale;
            if (doubleswordVisual != null) doubleswordVisual.transform.localScale = doubleswordBaseScale * scale;
            if (katanaVisual != null) katanaVisual.transform.localScale = katanaBaseScale * scale;
        }

        // Host: floating text ("ISKA", "KAÇINDI") at a point on every peer. self = the text is about this player.
        [Rpc(SendTo.ClientsAndHost)]
        void ShowTextRpc(string text, Vector3 at, bool self)
        {
            CombatText.Show(text, at, self ? new Color(.55f, .85f, 1f) : new Color(1f, .85f, .4f));
            AudioManager.Play(self ? SoundId.AugmentEvade : SoundId.AugmentMiss, at);
        }

        // Host: a message only the owner sees (e.g. Değişken Ay results), above the screen centre.
        public void ServerShowText(string text, bool ownerOnly)
        {
            if (IsServer && IsSpawned) OwnerTextRpc(text);
        }

        [Rpc(SendTo.Owner)]
        void OwnerTextRpc(string text) => CombatText.Banner(text);

        // Host (Ruh Değişimi): teleport this player; the owner moves its own body (owner-authoritative movement).
        public void ServerTeleport(Vector3 position)
        {
            if (IsServer && IsSpawned) TeleportRpc(position);
        }

        [Rpc(SendTo.Owner)]
        void TeleportRpc(Vector3 position)
        {
            movement.Teleport(position);
            AudioManager.Play2D(SoundId.AugmentSwap);
            CombatText.Banner("Ruh Değişimi: yer değiştirdin!");
        }

        // Host (WaveDirector loot, Mezar Soyucu): chance to drop a weapon of this player's class where its kill died.
        internal void ServerRollRareDrop(Vector3 at)
        {
            if (!IsServer || wallet == null) return;
            int bonus = wallet.Bonus(AugStat.RareDrop);
            if (bonus <= 0 || Random.value >= rareDropBaseChance * bonus * .01f) return;
            var kinds = Character switch
            {
                CharacterClass.Archer => new[] { WeaponKind.Shortbow },
                CharacterClass.Mage => new[] { WeaponKind.Wand, WeaponKind.Grimoire, WeaponKind.Staff },
                _ => new[] { WeaponKind.Broadsword, WeaponKind.Katana },
            };
            var toss = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
            WeaponPickup.ServerSpawn(weaponPickupPrefab, kinds[Random.Range(0, kinds.Length)], 0, at + Vector3.up * .5f,
                Quaternion.LookRotation(toss), toss * 1.5f + Vector3.up * 4f, Random.onUnitSphere * 4f);
        }
    }
}
