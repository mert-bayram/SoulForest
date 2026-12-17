using System.Linq;

namespace SoulForest.Economy
{
    // Values are appended only: card effects are summed per stat (PlayerWallet.Bonus).
    public enum AugStat
    {
        Attack, Tempo, Range, Health, Mana, Close, Distant, Siphon, Regen, Desperate, EHaste = 11, QHaste, Haste, Gold, XP, Damage, Boss, AirJump,
        // Yan Etki augments (CONTENT_CATALOG "Yan Etki eklentileri")
        HealthPct, ManaPct, Armor, MoveSpeed, AbilityPower, Lifesteal, OnHit, Miss, Evasion,
        Pierce, ProjectileSpeed, ManaRegen, ManaBurn, BloodMagic, BloodRisk, NoAbilities, Cooldown,
        DashCharges, DashDistance, DashCooldown, MeleeSize, RareDrop,
        TurretRate, TurretPrice, TurretBlast, ItemPrice, StatShuffle, Swap,
        // Team ([T], summed over every player by WaveDirector)
        EnemyHealth, EnemyCount, EliteExtra,
        // Applied once when picked (never reversed)
        GoldNow, GoldLoseAll, LevelNow, TeamGold, NextWaveHealth, NextWaveCount,
        // Auto abilities and arrow augments
        Lightning, LightningSelf, Fireballs, ArrowNova, StarCall, Tornado, ArrowBlast, ArrowBounce, Multishot, ArrowDamage,
    }

    [System.Flags]
    public enum AugClass : byte { Any = 0, Knight = 1, Archer = 2, Mage = 4, ArrowUser = 8 }

    public readonly struct AugEffect
    {
        public readonly AugStat Stat;
        public readonly int Value;
        public readonly bool Negative; // drawn red; a cost is not always a minus sign (+%20 enemy health)

        // Keep the original rate for combining copies without rounding each card.
        public readonly int ArmorRate;
        public AugEffect(AugStat stat, int value, bool negative, int armorRate = 0)
        {
            Stat = stat;
            Value = value;
            Negative = negative;
            ArmorRate = armorRate;
        }
        public bool Instant => AugmentCatalog.IsInstant(Stat);
        public bool Team => AugmentCatalog.IsTeam(Stat);
        public string Text => AugmentCatalog.Describe(Stat, Value);
    }

    public readonly struct Augment
    {
        public readonly string Name;
        public readonly AugClass Classes;
        public readonly bool Single;
        public readonly AugEffect[] Effects;

        // Original two-effect cards (benefit, then cost).
        public Augment(string name, AugStat benefit, int gain, AugStat cost, int loss)
            : this(name, AugClass.Any, false, new AugEffect(benefit, gain, false), new AugEffect(cost, loss, true)) { }

        public Augment(string name, AugClass classes, bool single, params AugEffect[] effects)
        {
            Name = name; Classes = classes; Single = single; Effects = effects;
        }

        public bool Team { get { foreach (var e in Effects) if (e.Team) return true; return false; } }
        // Only instant effects: nothing to remove by discarding.
        public bool OnlyInstant { get { foreach (var e in Effects) if (!e.Instant) return false; return true; } }
        public bool FitsClass(AugClass c) => Classes == AugClass.Any || (Classes & c) != 0;

        public string Effect
        {
            get
            {
                var parts = new string[Effects.Length];
                for (int i = 0; i < parts.Length; i++) parts[i] = Effects[i].Text;
                return string.Join("  ·  ", parts);
            }
        }
    }

    public static class AugmentCatalog
    {
        public const int AirJumpId = 30; // Appended to preserve existing card IDs.

        // (scale + baseArmor) / (scale + finalArmor) = 1 - rate/100.
        // The original reductions stacked additively up to 90%, including penalties.
        public static float ArmorBonus(int rate, float baseArmor = 0, float scale = 100)
        {
            rate = System.Math.Min(90, rate);
            return (scale + baseArmor) * rate / (100f - rate);
        }

        static AugEffect Armor(int rate) => new(AugStat.Armor, (int)System.Math.Round(ArmorBonus(rate)), rate < 0, rate);
        static AugEffect Plus(AugStat s, int v) => new(s, v, false);
        static AugEffect Minus(AugStat s, int v) => new(s, v, true);
        static Augment Card(string name, params AugEffect[] e) => new(name, AugClass.Any, false, e);
        static readonly Augment Retired = Card(string.Empty);

        // Network indices are stable. Keep retired slots and use ActiveIds for offers and UI.
        public static readonly Augment[] Cards =
        {
            // AUG-BASE-01..10
            new("Küt Çelik", AugStat.Attack, 12, AugStat.Mana, -8),
            Retired,
            new("Ufuk Çentiği", AugStat.MeleeSize, 15, AugStat.Health, -8),
            Retired,
            new("Kan Yudumu", AugStat.Siphon, 2, AugStat.Mana, -10),
            new("Yağmur Ruhu", AugStat.Regen, 1, AugStat.Attack, -5),
            new("Zihinden Bedene", AugStat.Health, 20, AugStat.Mana, -10),
            new("Son Çare", AugStat.Desperate, 20, AugStat.MeleeSize, -8),
            Card("Gök Mührü", Armor(8), Minus(AugStat.Mana, -8)),
            Retired,
            // AUG-BASE-11..20
            new("Yankı Halkası", AugStat.Haste, 22, AugStat.Mana, -15),
            Retired,
            new("Geniş Kabza", AugStat.MeleeSize, 28, AugStat.Tempo, -10),
            new("Ay Bedeni", AugStat.Health, 45, AugStat.Attack, -12),
            Card("Ruh Emici", Plus(AugStat.Siphon, 4), Armor(-10)),
            Retired,
            new("Bereket Kesesi", AugStat.Gold, 50, AugStat.XP, -20),
            new("İlk Büyü", AugStat.QHaste, 35, AugStat.EHaste, -15),
            new("Son Büyü", AugStat.EHaste, 35, AugStat.QHaste, -15),
            new("Taşan Pınar", AugStat.Mana, 50, AugStat.Health, -18),
            // AUG-BASE-21..31
            new("Orman Devi", AugStat.Health, 85, AugStat.Tempo, -18),
            Card("Camdan Top", Plus(AugStat.Damage, 45), Armor(-28)),
            new("İkiz Vuruş", AugStat.Tempo, 65, AugStat.Attack, -22),
            new("Dev Avcısı", AugStat.Boss, 85, AugStat.Health, -22),
            new("Göğün Gözü", AugStat.MeleeSize, 60, AugStat.Close, -25),
            new("Kadim Tekrar", AugStat.Haste, 55, AugStat.Attack, -18),
            Retired,
            Retired,
            Card("Altın Yarığı", Plus(AugStat.Gold, 65), Armor(-18)),
            Retired,
            new("Hava Adımı", AugStat.AirJump, 1, AugStat.Mana, -8),

            // Yan Etki (ID 31-63, CONTENT_CATALOG AUG-SIDE-01..33).
            Card("Yaşlı Kök", Plus(AugStat.HealthPct, 15), Minus(AugStat.EnemyHealth, 20)),
            Card("Kabuk Zırh", Armor(20), Plus(AugStat.Health, 20), Minus(AugStat.MoveSpeed, -20)),
            Card("Ayı Pençesi", Plus(AugStat.Attack, 50), Minus(AugStat.ManaPct, -100)),
            Card("Kurt Çağrısı", Plus(AugStat.Damage, 20), Minus(AugStat.EliteExtra, 1)),
            Card("Diken Ucu", Plus(AugStat.Pierce, 1), Minus(AugStat.ProjectileSpeed, -20)),
            Card("Vampir Sarmaşığı", Plus(AugStat.Lifesteal, 10), Armor(-10)),
            Card("Baykuş Bilgisi", Plus(AugStat.XP, 50), Minus(AugStat.Gold, -20)),
            Retired,
            Card("Unutuş Pınarı", Plus(AugStat.GoldNow, 500), Minus(AugStat.LevelNow, -1)),
            Card("Değişken Ay", Plus(AugStat.StatShuffle, 1), Minus(AugStat.StatShuffle, 0)),
            Card("Cadı Pazarlığı", Plus(AugStat.GoldNow, 1000), Minus(AugStat.NextWaveHealth, 100)),
            Card("Hızlı Çark", Plus(AugStat.TurretRate, 50), Minus(AugStat.TurretPrice, 20)),
            Card("Kara Barut", Plus(AugStat.TurretBlast, 1), Minus(AugStat.TurretRate, -20)),
            Card("Demirci Borcu", Plus(AugStat.TurretPrice, -50), Minus(AugStat.ItemPrice, 50)),
            Card("Yakıcı Çiy", Plus(AugStat.ManaRegen, 100), Minus(AugStat.ManaBurn, 2)),
            Card("Kuzgun Mührü", Plus(AugStat.AbilityPower, 50), Minus(AugStat.ManaPct, -50)),
            Card("Kan Büyüsü", Plus(AugStat.BloodMagic, 1), Plus(AugStat.AbilityPower, 20), Minus(AugStat.BloodRisk, 1)),
            Retired,
            Card("Dev Tokmak", Plus(AugStat.Attack, 100), Minus(AugStat.Tempo, -100)),
            Card("Zehirli Diken", Plus(AugStat.OnHit, 20), Minus(AugStat.HealthPct, -20)),
            Card("Yarasa Kanadı", Plus(AugStat.AirJump, 5), Minus(AugStat.DashCharges, -2)),
            Card("Gölge Adımı", Plus(AugStat.DashDistance, 100), Minus(AugStat.DashCooldown, 20)),
            Card("Yağmacı Sürüsü", Plus(AugStat.Gold, 20), Minus(AugStat.EnemyCount, 20)),
            Card("Av Mevsimi", Plus(AugStat.XP, 20), Minus(AugStat.EnemyCount, 20)),
            Card("Kadim Fısıltı", Plus(AugStat.LevelNow, 5), Minus(AugStat.GoldLoseAll, 100)),
            Card("Sabırsız Ruh", Plus(AugStat.Cooldown, -20), Minus(AugStat.Damage, -10)),
            Retired,
            Card("Dev Kesici", Plus(AugStat.MeleeSize, 50), Minus(AugStat.Tempo, -20)),
            Retired,
            Card("Lanetli Hazine", Plus(AugStat.GoldNow, 2000), Minus(AugStat.NextWaveCount, 100)),
            Card("Tavşan Ayağı", Plus(AugStat.DashCharges, 3), Minus(AugStat.Miss, 10)),
            Card("Sis Pelerini", Plus(AugStat.Evasion, 30), Minus(AugStat.Miss, 10)),
            Card("Ruh Değişimi", Plus(AugStat.TeamGold, 750), Minus(AugStat.Swap, 1)),

            // Auto abilities and arrow augments (ID 64-72, CONTENT_CATALOG AUG-AUTO-01..09). Tuning: AugmentFx asset.
            Card("Gök Öfkesi", Plus(AugStat.Lightning, 1), Minus(AugStat.LightningSelf, 15)),
            Card("Ateş Halesi", Plus(AugStat.Fireballs, 2), Minus(AugStat.ManaPct, -15)),
            Card("Ok Fırtınası", Plus(AugStat.ArrowNova, 1), Minus(AugStat.MoveSpeed, -10)),
            Card("Yıldız Lütfu", Plus(AugStat.StarCall, 1), Minus(AugStat.HealthPct, -10)),
            Card("Barut Ucu", Plus(AugStat.ArrowBlast, 1), Minus(AugStat.ProjectileSpeed, -15)),
            Card("Sekme Teli", Plus(AugStat.ArrowBounce, 1), Minus(AugStat.ArrowDamage, -15)),
            Card("Kemik Delgi", Plus(AugStat.Pierce, 1), Minus(AugStat.Tempo, -10)),
            Card("İkiz Tüy", Plus(AugStat.Multishot, 1), Minus(AugStat.ArrowDamage, -20)),
            Card("Rüzgâr Çemberi", Plus(AugStat.Tornado, 1), Minus(AugStat.Tempo, -10)),

            // Former shop items (ID 73-75, CONTENT_CATALOG AUG-ITEM-01..03), now in the same pool.
            Retired,
            Card("Ay Taşı", Plus(AugStat.Mana, 20), Minus(AugStat.Health, -5)),
            Card("Kabuk Tılsımı", Plus(AugStat.Health, 20), Minus(AugStat.Attack, -5)),
        };

        public static bool IsActive(int id) => (uint)id < Cards.Length && Cards[id].Effects.Length > 0;

        public static System.Collections.Generic.IReadOnlyList<int> ActiveIds { get; } =
            System.Array.AsReadOnly(Enumerable.Range(0, Cards.Length).Where(IsActive).ToArray());

        // Sum haste before converting to duration. The card shows the standalone change.
        public static float CooldownFactor(int haste) => 1f / System.Math.Max(.1f, 1f + .01f * haste);

        static string CooldownText(string key, int haste)
        {
            float delta = (CooldownFactor(haste) - 1f) * 100f;
            string percent = System.Math.Abs(delta).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            return (delta < 0 ? "−" : "+") + L10n.F("%{0}", percent) + " " + key + L10n.T(" bekleme süresi");
        }

        public static bool IsInstant(AugStat s) => s is AugStat.GoldNow or AugStat.GoldLoseAll or AugStat.LevelNow
            or AugStat.TeamGold or AugStat.NextWaveHealth or AugStat.NextWaveCount;

        public static bool IsTeam(AugStat s) => s is AugStat.EnemyHealth or AugStat.EnemyCount or AugStat.EliteExtra
            or AugStat.NextWaveHealth or AugStat.NextWaveCount or AugStat.TeamGold or AugStat.Swap;

        public static string Describe(AugStat stat, int value)
        {
            string sign = value >= 0 ? "+" : "−";
            int abs = System.Math.Abs(value);
            switch (stat)
            {
                case AugStat.EHaste: return CooldownText("E", value);
                case AugStat.QHaste: return CooldownText("Q", value);
                case AugStat.Haste: return CooldownText(L10n.T("Q ve E"), value);
                case AugStat.AirJump: return value == 1 ? L10n.T("Havada bir kez daha zıpla") : L10n.F("{0}{1} hava zıplaması", sign, abs);
                case AugStat.Pierce: return L10n.F("{0}{1} mermi delme", sign, abs);
                case AugStat.OnHit: return L10n.F("{0}{1} vuruş başı hasar", sign, abs);
                case AugStat.DashCharges: return L10n.F("{0}{1} dash hakkı", sign, abs) + (value < 0 ? L10n.T(" (en az 0)") : "");
                case AugStat.ManaBurn: return L10n.F("Mana doluyken {0} can/sn kaybı", abs);
                case AugStat.BloodMagic: return L10n.T("Mana yetmezse Q/E bedeli candan");
                case AugStat.BloodRisk: return L10n.T("Candan bedel canı 1'e düşürebilir");
                case AugStat.NoAbilities: return L10n.T("Q ve E kullanılamaz");
                case AugStat.TurretBlast: return L10n.T("Turret mermileri patlar");
                case AugStat.StatShuffle: return value > 0 ? L10n.T("Her dalga rastgele stat +2 kademe") : L10n.T("Başka rastgele stat −1 kademe");
                case AugStat.Swap: return L10n.T("Belirli aralıklarla arkadaşınla yer değiş (solo: −%15 altın)");
                case AugStat.EliteExtra: return L10n.F("Her normal dalgaya +{0} elit düşman", abs);
                case AugStat.GoldNow: return L10n.F("{0}{1} altın (anlık)", sign, abs);
                case AugStat.GoldLoseAll: return L10n.T("Bütün altının kaybolur");
                case AugStat.LevelNow: return value > 0 ? L10n.F("+{0} level (anlık)", abs) : L10n.F("{0} level kaybı (en az 1)", abs);
                case AugStat.TeamGold: return L10n.F("Takıma +{0}'er altın", abs);
                case AugStat.NextWaveHealth: return L10n.F("Sonraki dalga düşman canı +%{0}", abs);
                case AugStat.NextWaveCount: return value == 100 ? L10n.T("Sonraki normal dalga düşman sayısı 2 katı") : L10n.F("Sonraki normal dalga düşman sayısı +%{0}", abs);
                case AugStat.Lightning: return L10n.T("Yıldırımlar düşer (kopya: daha sık)");
                case AugStat.LightningSelf: return L10n.F("%{0} ihtimalle sana düşer (öldürmez)", abs);
                case AugStat.Fireballs: return L10n.F("+{0} dönen ateş topu", abs);
                case AugStat.ArrowNova: return L10n.T("Aralıklarla 360° ok yağmuru");
                case AugStat.StarCall: return L10n.T("Aralıklarla düşmana gökten yıldız");
                case AugStat.Tornado: return L10n.T("Aralıklarla savuran kasırga");
                case AugStat.ArrowBlast: return L10n.T("Oklar çarpınca patlar");
                case AugStat.ArrowBounce: return L10n.F("Ok {0} kez yakın düşmana seker", abs);
                case AugStat.Multishot: return L10n.F("Her atışta +{0} ok", abs);
                case AugStat.Tempo when value <= -100: return L10n.T("Saldırı aralığı 2 katı (−%100 hız)");
            }
            string label = stat switch
            {
                AugStat.Attack => L10n.T("saldırı gücü"),
                AugStat.Tempo => L10n.T("normal saldırı hızı"),
                AugStat.Range => L10n.T("normal saldırı menzili"),
                AugStat.Health => L10n.T("azami can"),
                AugStat.Mana => L10n.T("azami mana"),
                AugStat.Close => L10n.T("yakın hasar (<1,5 m)"),
                AugStat.Distant => L10n.T("dış menzil hasarı (≥1,5 m)"),
                AugStat.Siphon => L10n.T("düşmana isabet başına can"),
                AugStat.Regen => L10n.T("can/sn"),
                AugStat.Desperate => L10n.T("can %40 altındayken hasar"),
                AugStat.Gold => L10n.T("altın kazancı"),
                AugStat.XP => L10n.T("XP kazancı"),
                AugStat.Damage => L10n.T("verilen hasar"),
                AugStat.Boss => L10n.T("boss hasarı"),
                AugStat.HealthPct => L10n.T("azami can"),
                AugStat.ManaPct => L10n.T("azami mana"),
                AugStat.Armor => L10n.T("zırh"),
                AugStat.MoveSpeed => L10n.T("hareket hızı"),
                AugStat.AbilityPower => L10n.T("yetenek gücü"),
                AugStat.Lifesteal => L10n.T("can çalma"),
                AugStat.Miss => L10n.T("ıskalama şansı"),
                AugStat.Evasion => L10n.T("kaçınma şansı"),
                AugStat.ProjectileSpeed => L10n.T("mermi hızı"),
                AugStat.ManaRegen => L10n.T("mana yenilenmesi"),
                AugStat.Cooldown => L10n.T("bütün bekleme süreleri"),
                AugStat.DashDistance => L10n.T("dash mesafesi"),
                AugStat.DashCooldown => L10n.T("dash bekleme süresi"),
                AugStat.MeleeSize => L10n.T("yakın silah ve mermi boyutu"),
                AugStat.RareDrop => L10n.T("nadir silah düşme şansı"),
                AugStat.TurretRate => L10n.T("turret saldırı hızı"),
                AugStat.TurretPrice => L10n.T("turret fiyatı"),
                AugStat.ItemPrice => L10n.T("silah fiyatları"),
                AugStat.EnemyHealth => L10n.T("düşman canı"),
                AugStat.EnemyCount => L10n.T("düşman sayısı"),
                AugStat.ArrowDamage => L10n.T("ok hasarı"),
                _ => throw new System.ArgumentOutOfRangeException(nameof(stat))
            };
            bool flat = stat is AugStat.Armor or AugStat.Health or AugStat.Mana or AugStat.Siphon or AugStat.Regen;
            return sign + (flat ? abs.ToString() : L10n.F("%{0}", abs)) + " " + label;
        }
    }
}
