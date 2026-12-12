using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Network;

namespace Walogamejam.Combat
{
    // Knight Katana (WeaponKind.Katana), sold in the shop's Silahlar tab (KnightCombat.WeaponShop.cs: price, Sv.1→5 upgrades).
    // E ability: hold E to lay the blade right and charge (or quick-tap), release for a sudden lower-left diagonal
    // strike that sends a wide slash wave along the terrain. Host authoritative; every peer draws the wave locally.
    // Upgrades: the shared attack/E factors, plus wave range and half-width per level (Inspector, WeaponShop header).
    public partial class KnightCombat
    {
        [Header("Katana charged strike (E)")]
        [Tooltip("Additive URP Unlit material of the slash wave (Assets/_Game/Weapons/Effects/KatanaSlashWave.mat).")]
        [SerializeField] Material slashWaveMaterial;
        [Tooltip("Seconds of holding E for a full charge.")]
        [SerializeField, Min(.1f)] float katanaFullCharge = 1f;
        [Tooltip("Holding longer than this releases the strike on its own.")]
        [SerializeField, Min(.5f)] float katanaMaxHold = 2.5f;
        [Tooltip("Close strike damage = slam damage × this, from no charge (x) to full charge (y).")]
        [SerializeField] Vector2 katanaStrikeScale = new(.6f, 1.3f);
        [SerializeField, Min(0)] float waveDamage = 75;
        [Tooltip("Wave damage multiplier from no charge (x) to full charge (y).")]
        [SerializeField] Vector2 waveChargeScale = new(.55f, 1f);
        [Tooltip("Base range (metres) and speed (metres per second) of the Lv.1 katana wave.")]
        [SerializeField, Min(1)] float waveRange = 7.5f, waveSpeed = 15;
        [SerializeField, Min(.1f)] float waveHalfWidth = 3.2f, waveHalfHeight = 1.25f;
        [Tooltip("Height of the wave centre above the ground.")]
        [SerializeField, Min(0)] float waveHeight = 1.0f;

        readonly NetworkVariable<double> chargeStarted = new(-1);
        float strikeCharge;  // host: charge of the pending strike
        bool localCharging;  // owner: E is held and a charge request was sent

        struct SlashWave
        {
            public Vector3 Origin, Direction;
            public double Started;
            public float Range, Damage, HalfWidth, Reached, CurrentY;
            public HashSet<Component> Struck;
        }
        readonly List<SlashWave> slashWaves = new();

        bool UsesKatana => Character == CharacterClass.Knight && HasWeapon && weapon.Value == WeaponKind.Katana;
        public bool HoldingKatana => IsSpawned && UsesKatana;
        int KatanaSteps => Mathf.Max(0, WeaponLevel(WeaponKind.Katana) - 1);
        public float KatanaWaveRange => (waveRange + KatanaSteps * katanaRangePerLevel) * AugScale(AugStat.Range);
        public float KatanaWaveHalfWidth => waveHalfWidth + KatanaSteps * katanaWidthPerLevel;

        public bool KatanaCharging => IsSpawned && chargeStarted.Value >= 0;
        public float KatanaCharge => KatanaCharging ? Mathf.Clamp01((float)(Now - chargeStarted.Value) / katanaFullCharge) : 0;
        float KatanaStrikeScale => Mathf.Lerp(katanaStrikeScale.x, katanaStrikeScale.y, strikeCharge);

        // Host only: called on match reset (PlayerWallet.ServerReset): weapons owned again from the start, no charge.
        public void ServerResetWeaponShop()
        {
            if (!IsServer) return;
            ServerResetWeapons();
            chargeStarted.Value = -1;
        }

        // Owner, every frame with the cursor locked while holding Katana. Quick tap and hold-and-release both fire.
        void UpdateKatanaInput()
        {
            if (!localCharging && slam.WasPressedThisFrame())
            {
                localCharging = true;
                ChargeKatanaRpc();
                if (!slam.IsPressed())
                {
                    localCharging = false;
                    ReleaseKatanaRpc(true);
                }
            }
            else if (localCharging && !slam.IsPressed())
            {
                localCharging = false;
                ReleaseKatanaRpc(true);
            }
        }

        // Owner: a menu, turret placement or weapon swap interrupted a charge; drop without striking.
        void CancelLocalKatanaCharge()
        {
            if (!localCharging) return;
            localCharging = false;
            ReleaseKatanaRpc(false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ChargeKatanaRpc()
        {
            if (!UsesKatana || KatanaCharging || health.Value <= 0 || SlamLocked || pendingImpact || Now < swingReady) return;
            if (Now < slamReady.Value || !CanPay(slamCost)) return;
            chargeStarted.Value = Now;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ReleaseKatanaRpc(bool strike)
        {
            if (!KatanaCharging) return;
            if (strike) ServerReleaseKatana();
            else chargeStarted.Value = -1;
        }

        void ServerReleaseKatana()
        {
            float held = Mathf.Max(0f, (float)(Now - chargeStarted.Value));
            float charge = KatanaCharge;
            chargeStarted.Value = -1;
            if (!UsesKatana || health.Value <= 0 || !CanPay(slamCost)) return;
            Pay(slamCost);
            slamReady.Value = Now + Cooldown(5, AugStat.EHaste);
            // Continue smoothly from however far back the blade was already cocked during the charge.
            float raisedAlready = Mathf.Min(held, BroadswordMotion.KatanaWindup);
            float downswing = BroadswordMotion.KatanaImpact - raisedAlready;
            lockEnd.Value = Now + downswing + .45f;
            swingReady = Now + downswing + AttackInterval;
            strikeCharge = charge;
            pendingSlam = true;
            pendingImpact = true;
            impactAt = Now + downswing;
            PlayAttackRpc(SwordStrike.KatanaSlash, Now - raisedAlready);
        }

        // Host, every frame: cancel or auto-release the charge and move the waves.
        void TickKatana()
        {
            if (KatanaCharging)
            {
                if (!UsesKatana || health.Value <= 0) chargeStarted.Value = -1;
                else if (Now - chargeStarted.Value >= katanaMaxHold) ServerReleaseKatana();
            }
            for (int i = slashWaves.Count - 1; i >= 0; i--)
            {
                var wave = slashWaves[i];
                if (AdvanceWave(ref wave)) slashWaves[i] = wave;
                else slashWaves.RemoveAt(i);
            }
        }

        // Host, at the katana strike's impact (after the close hit in ApplyHit).
        // alreadyStruck avoids double-hitting enemies already damaged by the close strike.
        void LaunchSlashWave(HashSet<Component> alreadyStruck)
        {
            var forward = Vector3.ProjectOnPlane(aimCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < .01f) forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            forward.Normalize();
            var origin = transform.position + Vector3.up * waveHeight;
            if (KatanaSlashWave.TrySampleGround(origin, out float startGround))
                origin.y = startGround + waveHeight;
            float maxRange = KatanaWaveRange;
            float range = MeasureWaveRange(origin, forward, maxRange);
            float halfWidth = KatanaWaveHalfWidth;
            float damage = waveDamage * abilityMultiplier * WeaponAbilityFactor *
                           Mathf.Lerp(waveChargeScale.x, waveChargeScale.y, strikeCharge) * (ShieldActive ? .8f : 1f);
            slashWaves.Add(new SlashWave
            {
                Origin = origin, Direction = forward, Started = Now, Range = range, Damage = damage,
                HalfWidth = halfWidth, CurrentY = origin.y,
                Struck = alreadyStruck != null ? new HashSet<Component>(alreadyStruck) : new HashSet<Component>()
            });
            SlashWaveRpc(origin, forward, range, halfWidth, waveHeight, strikeCharge, Now);
        }

        // Follow terrain height in short segments so hills don't cut the wave short, while trees and walls do.
        float MeasureWaveRange(Vector3 origin, Vector3 forward, float maxRange)
        {
            const float step = 1.5f;
            var prev = origin;
            float travelled = 0f;
            while (travelled < maxRange)
            {
                float nextDist = Mathf.Min(maxRange, travelled + step);
                var next = origin + forward * nextDist;
                next.y = prev.y;
                if (KatanaSlashWave.TrySampleGround(next, out float groundY))
                    next.y = groundY + waveHeight;
                var seg = next - prev;
                float len = seg.magnitude;
                if (len > .01f)
                {
                    float best = float.PositiveInfinity;
                    foreach (var hit in Physics.RaycastAll(prev, seg / len, len,
                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.distance < best && BlocksWave(hit)) best = hit.distance;
                    }
                    if (best < float.PositiveInfinity)
                        return Mathf.Max(.2f, travelled + best * ((nextDist - travelled) / len));
                }
                prev = next;
                travelled = nextDist;
            }
            return maxRange;
        }

        // Steep solid environment only: walkable ground, enemies, players, pickups, turrets and loot let the wave through.
        bool BlocksWave(RaycastHit hit) =>
            hit.normal.y < .65f &&
            !hit.collider.transform.IsChildOf(transform) &&
            hit.collider.GetComponentInParent<IKnightDamageTarget>() == null &&
            hit.collider.GetComponentInParent<NetworkObject>() == null;

        // Sweeps the part of the path covered since the last frame; false once the wave reached its range.
        bool AdvanceWave(ref SlashWave wave)
        {
            float reach = Mathf.Min(wave.Range, (float)(Now - wave.Started) * waveSpeed);
            if (reach > wave.Reached)
            {
                float from = Mathf.Max(0, wave.Reached - .35f), to = reach;
                var center = wave.Origin + wave.Direction * ((from + to) * .5f);
                center.y = wave.CurrentY;
                if (KatanaSlashWave.TrySampleGround(center, out float groundY))
                    wave.CurrentY = center.y = groundY + waveHeight;
                var half = new Vector3(wave.HalfWidth, waveHalfHeight, (to - from) * .5f + .35f);
                bool connected = false;
                foreach (var hit in Physics.OverlapBox(center, half, Quaternion.LookRotation(wave.Direction),
                             Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var target = hit.GetComponentInParent<IKnightDamageTarget>();
                    var receiver = target as Component;
                    if (receiver == null || receiver == this || wave.Struck.Contains(receiver)) continue;
                    var point = hit.ClosestPoint(center);
                    float along = Mathf.Clamp(Vector3.Dot(point - wave.Origin, wave.Direction), 0, wave.Range);
                    var path = wave.Origin + wave.Direction * along;
                    path.y = center.y;
                    if ((point - path).sqrMagnitude > .01f && Obstructed(path, point, receiver)) continue;
                    wave.Struck.Add(receiver);
                    var ally = hit.GetComponentInParent<KnightCombat>();
                    if (ally != null && !CanHitAlly(ally)) continue;
                    DealHit(target, wave.Damage, Vector3.Distance(transform.position, point));
                    connected = true;
                }
                if (connected) ConfirmHitRpc();
                wave.Reached = reach;
            }
            return reach < wave.Range;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void SlashWaveRpc(Vector3 origin, Vector3 direction, float range, float halfWidth, float height, float charge, double started) =>
            KatanaSlashWave.Spawn(slashWaveMaterial, origin, direction, range, waveSpeed, halfWidth, height, charge, started);
    }
}
