using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using SoulForest.Enemies;
using SoulForest.Economy;

namespace SoulForest.Combat
{
    public partial class KnightCombat
    {
        // Host owns all power windows, including one-shot charges. The HUD uses server time.
        readonly NetworkVariable<double> powerEnd = new();
        readonly NetworkVariable<bool> voidReady = new();
        double nextVolley, nextMeteor;
        public float PowerLeft => !IsSpawned || IsDown ? 0 : Mathf.Max(0,(float)(powerEnd.Value - Now));
        public bool ScytheActive => Weapon == WeaponKind.DeathScythe && PowerLeft > 0;
        public bool InfernalActive => Weapon == WeaponKind.InfernalBow && PowerLeft > 0;
        public bool BookFlying => Weapon == WeaponKind.MagicBook && PowerLeft > 0;
        public bool BarrageActive => Weapon == WeaponKind.BlazingWand && PowerLeft > 0;
        public bool VoidReady => Weapon == WeaponKind.VoidBow && voidReady.Value && !IsDown;

        bool BeginPower(float duration, float cooldown, float cost)
        {
            if (!IsServer || IsDown || Now < slamReady.Value || PowerLeft > 0 || !CanPay(cost)) return false;
            Pay(cost);
            powerEnd.Value = Now + duration;
            slamReady.Value = Now + Cooldown(cooldown, AugStat.EHaste);
            return true;
        }

        void CancelPower()
        {
            powerEnd.Value = 0;
            voidReady.Value = false;
            nextMeteor = Now + 4;
            starStep = 0;
            pendingScythe = false;
        }

        void ClearPowers()
        {
            if (IsServer && IsSpawned) CancelPower();
            wells.Clear();
            burns.Clear();
            impacts.Clear();
            stars.Clear();
        }

        struct Burn { public EnemyBase Target; public float Damage; public int Ticks; public double Next; }
        struct Well { public Vector3 Point; public bool Big; public double Until; }
        struct Impact { public Vector3 Point; public float Radius, Damage; public bool Ice; public double At; }
        readonly List<Burn> burns = new();
        readonly List<Well> wells = new();
        readonly List<Impact> impacts = new();
        const float RainRadius = 4.5f, MeteorRadius = 2.1f;

        void TickWeaponPowers()
        {
            if (IsDown)
            {
                if (powerEnd.Value > 0 || voidReady.Value) CancelPower();
            }
            else if (Weapon == WeaponKind.BlazingWand)
            {
                // +500% = six times the normal staff rate. One mana payment for the channel.
                if (BarrageActive)
                {
                    double step = AttackInterval * 1.3 / 6;
                    while (nextVolley <= Now)
                    {
                        LaunchSpell(false);
                        nextVolley += step;
                    }
                    swingReady = nextVolley;
                }
                if (Now >= nextMeteor && WaveActive)
                    CallMeteors();
            }

            for (int i = burns.Count - 1; i >= 0; --i)
            {
                var b = burns[i];
                if (!b.Target || !b.Target.IsSpawned) { burns.RemoveAt(i); continue; }
                while (Now >= b.Next && b.Ticks > 0 && b.Target && b.Target.IsSpawned)
                {
                    b.Next += .5;
                    b.Ticks--;
                    b.Target.ReceiveKnightHit(b.Damage, OwnerClientId);
                }
                if (b.Ticks == 0) burns.RemoveAt(i);
                else burns[i] = b;
            }
            for (int i = wells.Count - 1; i >= 0; --i)
            {
                var w = wells[i];
                if (Now >= w.Until) { wells.RemoveAt(i); continue; }
                LiveEnemiesNear(w.Point, w.Big ? 6f : 2.1f);
                foreach (var enemy in scratchEnemies)
                {
                    Vector3 offset = w.Point - enemy.transform.position;
                    offset.y = 0;
                    enemy.ServerShove(Vector3.ClampMagnitude(offset, (w.Big ? 6f : .95f) * Time.deltaTime));
                }
            }
            for (int i = impacts.Count - 1; i >= 0; --i)
            {
                var impact = impacts[i];
                if (Now < impact.At) continue;
                impacts.RemoveAt(i);
                LiveEnemiesNear(impact.Point, impact.Radius + 6);
                bool hit = false;
                foreach (var enemy in scratchEnemies)
                {
                    if (!enemy || !enemy.IsSpawned) continue;
                    Vector3 diff = enemy.transform.position - impact.Point;
                    if (impact.Ice && Mathf.Abs(diff.y) < 6) diff.y = 0;
                    if (diff.sqrMagnitude > impact.Radius * impact.Radius) continue;
                    if (!DealHit(enemy,impact.Damage,Vector3.Distance(transform.position, impact.Point))) continue;
                    if (impact.Ice && enemy) enemy.Chill();
                    hit = true;
                }
                if (hit) ConfirmHitRpc();
                if (!impact.Ice) FireBurstRpc(impact.Point);
            }
        }

        void StartRain()
        {
            var wd = WaveDirector.Instance;
            var point = transform.position + transform.forward * 8;
            if (wd != null)
            {
                point = wd.ClampToArena(point, RainRadius);
                if (wd.TryGround(point, out var ground, .06f)) point = ground;
            }
            for (int i = 0; i < 3; i++)
                impacts.Add(new Impact { Ice = true, Point = point, Radius = RainRadius,
                    At = Now + .55 + i * .55, Damage = arrowDamage * SkillPower * WeaponAbilityFactor });
            RainRpc(point, Now);
        }

        void CallMeteors()
        {
            nextMeteor = Now + 4;
            LiveEnemiesNear(transform.position,25);
            for (int i=0; i<3 && scratchEnemies.Count>0; i++)
            {
                int index = Random.Range(0,scratchEnemies.Count);
                var point = scratchEnemies[index].transform.position;
                scratchEnemies.RemoveAt(index);
                // Deliberately snapshot the location. There is no target reference after launch.
                impacts.Add(new Impact { Point = point, Radius = MeteorRadius, At = Now + .85,
                    Damage = boltDamage * 1.65f * SkillPower * WeaponAttackFactor * (Empowered ? 1.5f : 1f) });
                MeteorRpc(point, Now);
            }
        }

        void BurnTarget(EnemyBase victim, float power)
        {
            if (!victim || !victim.IsSpawned) return;
            burns.Add(new Burn { Target = victim, Damage = 1.5f * power, Next = Now + .5, Ticks = 4 });
            victim.Ignite();
        }

        void ApplyPayload(ref Arrow a, Vector3 at, EnemyBase target)
        {
            switch (a.Effect)
            {
                case Payload.Frost:
                    if (target) target.Chill();
                    break;
                case Payload.Ember:
                    BurnTarget(target, a.AbilityScale);
                    break;
                case Payload.Fireball:
                    BurnTarget(target, a.AbilityScale);
                    LiveEnemiesNear(at, 2.6f);
                    foreach (var enemy in scratchEnemies)
                        if (enemy && enemy != target && enemy.IsSpawned &&
                            DealHit(enemy, a.Damage * .55f, Vector3.Distance(a.Origin,at)))
                            BurnTarget(enemy, a.AbilityScale);
                    FireBurstRpc(at);
                    break;
                case Payload.Vortex:
                case Payload.Void:
                    bool big = a.Effect == Payload.Vortex;
                    float seconds = big ? 2.2f : .55f;
                    wells.Add(new Well { Point = at, Big = big, Until = Now + seconds });
                    VortexRpc(at, big, Now + seconds);
                    a.Effect = Payload.Void; // only first impact is empowered, even with piercing
                    break;
                case Payload.Scythe:
                    if (a.Harvest && target is not null)
                    {
                        health.Value = Mathf.Min(MaxHealth,health.Value + 2);
                        a.Harvest = false;
                    }
                    break;
            }
        }

        void ThrowScythe(Vector3 forward, bool harvest)
        {
            var origin = aimCamera.transform.position;
            var a = new Arrow
            {
                Id = nextArrowId++, Effect = Payload.Scythe, Harvest = harvest,
                Origin = origin, Position = origin, Direction = forward, Radius = .38f * MeleeScale,
                Speed = 25 * wallet.Factor(AugStat.ProjectileSpeed), Remaining = 24, Pierce = 2,
                Damage = swingDamage * 1.4f * WeaponAbilityFactor * SkillPower * (ShieldActive ? .8f : 1)
            };
            flying.Add(a);
            ScytheRpc(a.Id, origin, forward, a.Speed, a.Remaining, Now);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void ScytheRpc(int id, Vector3 origin, Vector3 direction, float speed, float range, double started)
        {
            if (!scytheBlade) return;
            float travel = Mathf.Clamp((float)(Now-started)*speed,0,range);
            Vector3 position = origin + direction*travel;
            arrowViews[id] = new ArrowView { Effect = Payload.Scythe, Position = position, Direction = direction,
                Body = WeaponVfx.Scythe(scytheBlade, position, direction, MeleeScale),
                Speed = speed, Remaining = range - travel, TipOffset = direction * .85f };
        }

        bool scytheLit;
        GameObject scytheSparks;
        void UpdateScytheGlow()
        {
            if (!scytheBlade || scytheLit == ScytheActive) return;
            scytheLit = ScytheActive;
            if (scytheSparks) Destroy(scytheSparks);
            scytheSparks = WeaponVfx.Glow(scytheBlade, scytheLit);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void RainRpc(Vector3 center, double start) =>
            WeaponVfx.Rain(center, RainRadius, (float)(Now-start), arrowPrefab);

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void MeteorRpc(Vector3 point, double start) =>
            WeaponVfx.Meteor(point, (float)(Now-start));

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void VortexRpc(Vector3 point, bool big, double until) =>
            WeaponVfx.Vortex(point, big, (float)(until-Now));

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void FireBurstRpc(Vector3 at) => MageVfx.Burst(at,true);
    }
}
