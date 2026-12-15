using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;
using SoulForest.Player;
using SoulForest.Turrets;
using Object = UnityEngine.Object;

namespace SoulForest.Tests
{
    // Reflection helpers: the game code lives in Assembly-CSharp; these editor-only tests reach its private host methods.
    internal static class R
    {
        const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        static MemberInfo Find(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                var f = t.GetField(name, F | BindingFlags.DeclaredOnly);
                if (f != null) return f;
                var p = t.GetProperty(name, F | BindingFlags.DeclaredOnly);
                if (p != null) return p;
            }
            throw new MissingMemberException(name);
        }

        public static object Get(object o, string name) => Find(o.GetType(), name) switch
        {
            FieldInfo f => f.GetValue(o),
            PropertyInfo p => p.GetValue(o),
            _ => null,
        };

        public static T Get<T>(object o, string name) => (T)Get(o, name);
        public static void Set(object o, string name, object value) => ((FieldInfo)Find(o.GetType(), name)).SetValue(o, value);
        public static NetworkVariable<T> NV<T>(object o, string name) => (NetworkVariable<T>)Get(o, name);

        public static object Call(object o, string name, params object[] args)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType)
                foreach (var m in t.GetMethods(F | BindingFlags.DeclaredOnly))
                    if (m.Name == name && m.GetParameters().Length == args.Length) return m.Invoke(o, args);
            throw new MissingMethodException(name);
        }
    }

    // Solo host in ForestArena (ForestPlayTest starts it), plus the host-side controls the augment tests need.
    internal static class Arena
    {
        const string ScenePath = "Assets/_Game/Scenes/ForestArena.unity";

        public static PlayerWallet W => PlayerWallet.Local;
        public static KnightCombat K => W.GetComponent<KnightCombat>();
        public static PlayerMovement Mv => W.GetComponent<PlayerMovement>();
        public static PlayerProgression Pr => W.GetComponent<PlayerProgression>();
        public static WaveDirector WD => WaveDirector.Instance;
        public static double Now => NetworkManager.Singleton.ServerTime.Time;

        public const string Scene = ScenePath;

        // After the fixture entered Play Mode in ForestArena (EnterPlayMode must be yielded by the fixture itself).
        public static IEnumerator Open()
        {
            float until = Time.realtimeSinceStartup + 30;
            while ((W == null || WD == null || !WD.IsSpawned || WD.Phase == WavePhase.WaitingForPlayers) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsNotNull(W, "Solo oturum açılmadı (PlayerWallet.Local yok).");
            Assert.AreNotEqual(WavePhase.WaitingForPlayers, WD.Phase, "İlk dalga başlamadı.");
            if (W.GetComponent<Keeper>() == null) W.gameObject.AddComponent<Keeper>();
            Calm();
        }

        public static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        static void ZeroQueue()
        {
            R.Set(WD, "toSpawn", 0);
            R.Set(WD, "eliteToSpawn", 0);
            R.Set(WD, "rangedToSpawn", 0);
            R.Set(WD, "eyeToSpawn", 0);
            R.Set(WD, "bossPending", false);
        }

        // No enemies, preparation phase that never ends on its own.
        public static void Calm()
        {
            ZeroQueue();
            var live = new List<EnemyBase>(WD.LiveEnemies);
            foreach (var e in live) if (e != null && e.IsSpawned) e.NetworkObject.Despawn();
            // Tests end a wave without ticking the director, so prune despawned objects here too.
            R.Get<List<EnemyBase>>(WD, "live").RemoveAll(e => !e || !e.IsSpawned);
            if (WD.Phase == WavePhase.Active) R.Call(WD, "EndWave");
            R.NV<double>(WD, "phaseEnd").Value = Now + 100000;
            R.Get<IList>(K, "flying").Clear();
            R.Get<IList>(K, "strikes").Clear();
        }

        // Active wave with `count` enemies (5000 hp) around the player and nothing else queued.
        public static void Fight(int count = 2)
        {
            if (WD.Phase != WavePhase.Active) R.Call(WD, "StartWave", 2);
            ZeroQueue();
            int guard = 0;
            while (WD.LiveEnemies.Count < count && guard++ < 20) R.Call(WD, "SpawnOne", false);
            var p = W.transform.position;
            for (int i = 0; i < WD.LiveEnemies.Count; i++)
            {
                var e = WD.LiveEnemies[i];
                if (e == null || !e.IsSpawned) continue;
                e.transform.position = p + new Vector3(3 + i, 0, i * 1.2f);
                Hp(e).Value = 5000;
            }
        }

        public static NetworkVariable<float> Hp(EnemyBase e) => R.NV<float>(e, "hp");
        public static NetworkVariable<float> Health => R.NV<float>(K, "health");
        public static NetworkVariable<float> Mana => R.NV<float>(K, "mana");
        public static EnemyBase Enemy(int i) => WD.LiveEnemies[i];

        public static void Give(int id, int copies = 1)
        {
            for (int i = 0; i < copies; i++) R.Call(W, "ChangeCopies", id, 1);
        }

        // Fresh player: no augments, no gold/XP/ranks, full health and mana, no turrets, no queued next-wave cards.
        public static void ResetPlayer()
        {
            Calm();
            R.Call(W, "ResetAugments");
            R.NV<int>(W, "gold").Value = 0;
            R.Call(W, "ServerSetXp", 0);
            R.Call(Pr, "ServerReset");
            R.NV<WeaponKind>(K, "weapon").Value = Weapons.StarterOf(K.Character);
            K.ServerResetWeaponShop(); // starter (and lobby pick) owned at Sv.1
            R.Call(WD, "ServerClearTurrets");
            R.Set(WD, "nextWaveHealthPct", 0);
            R.Set(WD, "nextWaveCountPct", 0);
            foreach (var f in new[] { "nextLightning", "nextNova", "nextStarCall", "nextTornado", "tornadoEnd" }) R.Set(K, f, 0d);
            Health.Value = K.MaxHealth;
            Mana.Value = K.MaxMana;
        }

        // Every auto ability fires on the next host tick.
        public static void ForceAutoAbilities()
        {
            foreach (var f in new[] { "nextLightning", "nextNova", "nextStarCall", "nextTornado" }) R.Set(K, f, 0.001d);
        }

        // Short wave: enemies around the player, every auto ability fired, then cleared. Any error log fails the test.
        public static IEnumerator SimulateWave(float seconds = 1.5f)
        {
            Fight(3);
            ForceAutoAbilities();
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                Assert.AreNotEqual(WavePhase.Defeat, WD.Phase, "Oyuncu dalga simülasyonunda öldü.");
                foreach (var e in WD.LiveEnemies) if (e != null && e.IsSpawned && Hp(e).Value < 1000) Hp(e).Value = 5000;
                yield return null;
            }
            Calm();
        }
    }

    // Keeps the test player standing between measurements (a down player ends the wave in Defeat).
    internal sealed class Keeper : MonoBehaviour
    {
        void LateUpdate()
        {
            var k = GetComponent<KnightCombat>();
            if (k == null || !k.IsSpawned || !k.IsServer) return;
            var health = R.NV<float>(k, "health");
            if (health.Value < 20) health.Value = k.MaxHealth;
        }
    }
}
