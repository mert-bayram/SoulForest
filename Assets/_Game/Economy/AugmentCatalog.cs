namespace Walogamejam.Economy
{
    // Values are appended only: card effects are summed per stat (PlayerWallet.Bonus).
    public enum AugStat
    {
        Attack, Tempo, Range, Health, Mana, Close, Distant, Siphon, Regen, Desperate, Ward, EHaste, QHaste, Haste, Gold, XP, Damage, Boss, AirJump,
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
    // ArrowUser: Archers, and anyone holding Ok Fırtınası (its arrows use the arrow augments).
    public enum AugClass : byte { Any = 0, Knight = 1, Archer = 2, Mage = 4, ArrowUser = 8 }

    public readonly struct AugEffect
    {
        public readonly AugStat Stat;
        public readonly int Value;
        public readonly bool Negative; // drawn red; a cost is not always a minus sign (+%20 enemy health)

        public AugEffect(AugStat stat, int value, bool negative) { Stat = stat; Value = value; Negative = negative; }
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

        static AugEffect Plus(AugStat s, int v) => new(s, v, false);
        static AugEffect Minus(AugStat s, int v) => new(s, v, true);
        static Augment Card(string name, params AugEffect[] e) => new(name, AugClass.Any, false, e);
        static Augment Card(string name, AugClass c, params AugEffect[] e) => new(name, c, false, e);

        // One pool: the Şeytanın Gözü tab draws any card that fits the player's class (PlayerWallet.Gamble.cs). Card IDs are synced:
        // append new cards at the end. The comments keep the old groups only to find a card (CONTENT_CATALOG IDs).
        public static readonly Augment[] Cards =
        {
            // AUG-BASE-01..10
            new("Küt Çelik", AugStat.Attack, 12, AugStat.Mana, -8),
            new("Hafif Kabza", AugStat.Tempo, 12, AugStat.Attack, -5),
            new("Ufuk Çentiği", AugStat.Range, 15, AugStat.Health, -8),
            new("Ağır Yumruk", AugStat.Close, 16, AugStat.Tempo, -6),
            new("Kan Yudumu", AugStat.Siphon, 2, AugStat.Mana, -10),
            new("Yağmur Ruhu", AugStat.Regen, 1, AugStat.Attack, -5),
            new("Zihinden Bedene", AugStat.Health, 20, AugStat.Mana, -10),
            new("Son Çare", AugStat.Desperate, 20, AugStat.Range, -8),
            new("Gök Mührü", AugStat.Ward, 8, AugStat.Mana, -8),
            new("Son Dua", AugStat.EHaste, 15, AugStat.QHaste, -8),
            // AUG-BASE-11..20
            new("Yankı Halkası", AugStat.Haste, 22, AugStat.Mana, -15),
            new("Yıldız Nişancısı", AugStat.Distant, 32, AugStat.Close, -12),
            new("Geniş Kabza", AugStat.Range, 28, AugStat.Tempo, -10),
            new("Ay Bedeni", AugStat.Health, 45, AugStat.Attack, -12),
            new("Ruh Emici", AugStat.Siphon, 4, AugStat.Ward, -10),
            new("Taş Darbe", AugStat.Close, 30, AugStat.Range, -12),
            new("Bereket Kesesi", AugStat.Gold, 30, AugStat.XP, -12),
            new("İlk Büyü", AugStat.QHaste, 35, AugStat.EHaste, -15),
            new("Son Büyü", AugStat.EHaste, 35, AugStat.QHaste, -15),
            new("Taşan Pınar", AugStat.Mana, 50, AugStat.Health, -18),
            // AUG-BASE-21..31
            new("Orman Devi", AugStat.Health, 85, AugStat.Tempo, -18),
            new("Cam Yürek", AugStat.Damage, 45, AugStat.Ward, -28),
            new("İkiz Vuruş", AugStat.Tempo, 65, AugStat.Attack, -22),
            new("Dev Avcısı", AugStat.Boss, 85, AugStat.Health, -22),
            new("Göğün Gözü", AugStat.Range, 60, AugStat.Close, -25),
            new("Kadim Tekrar", AugStat.Haste, 55, AugStat.Attack, -18),
            new("Yalın Güç", AugStat.Attack, 65, AugStat.Haste, -30),
            new("Savaş Senfonisi", AugStat.Close, 65, AugStat.Distant, -25),
            new("Altın Yarığı", AugStat.Gold, 65, AugStat.Ward, -18),
            new("Büyük Atış", AugStat.Distant, 70, AugStat.Tempo, -20),
            new("Hava Adımı", AugClass.Any, true, Plus(AugStat.AirJump, 1), Minus(AugStat.Mana, -8)),

            // Yan Etki (ID 31-63, CONTENT_CATALOG AUG-SIDE-01..33).
            Card("Yaşlı Kök", Plus(AugStat.HealthPct, 15), Minus(AugStat.EnemyHealth, 20)),
            Card("Kabuk Zırh", Plus(AugStat.Armor, 20), Plus(AugStat.Health, 20), Minus(AugStat.MoveSpeed, -20)),
            Card("Ayı Pençesi", Plus(AugStat.Attack, 50), Minus(AugStat.ManaPct, -100)),
            Card("Kurt Çağrısı", Plus(AugStat.Damage, 8), Minus(AugStat.EliteExtra, 1)),
            Card("Diken Ucu", AugClass.Archer | AugClass.Mage, Plus(AugStat.Pierce, 1), Minus(AugStat.ProjectileSpeed, -20)),
            Card("Vampir Sarmaşığı", Plus(AugStat.Lifesteal, 10), Minus(AugStat.Armor, -10)),
            Card("Baykuş Bilgisi", Plus(AugStat.XP, 50), Minus(AugStat.Gold, -20)),
            Card("Saksağan Yuvası", Plus(AugStat.Gold, 50), Minus(AugStat.XP, -20)),
            Card("Unutuş Pınarı", Plus(AugStat.GoldNow, 500), Minus(AugStat.LevelNow, -1)),
            Card("Değişken Ay", Plus(AugStat.StatShuffle, 1), Minus(AugStat.StatShuffle, 0)),
            Card("Cadı Pazarlığı", Plus(AugStat.GoldNow, 1000), Minus(AugStat.NextWaveHealth, 100)),
            Card("Hızlı Çark", Plus(AugStat.TurretRate, 50), Minus(AugStat.TurretPrice, 20)),
            Card("Kara Barut", Plus(AugStat.TurretBlast, 1), Minus(AugStat.TurretRate, -20)),
            Card("Demirci Borcu", Plus(AugStat.TurretPrice, -50), Minus(AugStat.ItemPrice, 50)),
            Card("Yakıcı Çiy", Plus(AugStat.ManaRegen, 100), Minus(AugStat.ManaBurn, 2)),
            Card("Kuzgun Mührü", AugClass.Mage, Plus(AugStat.AbilityPower, 50), Minus(AugStat.ManaPct, -50)),
            Card("Kan Büyüsü", Plus(AugStat.BloodMagic, 1), Plus(AugStat.AbilityPower, 20), Minus(AugStat.BloodRisk, 1)),
            Card("Sinek Kanadı", Plus(AugStat.Tempo, 100), Minus(AugStat.Attack, -60)),
            Card("Dev Tokmak", Plus(AugStat.Attack, 100), Minus(AugStat.Tempo, -100)),
            Card("Zehirli Diken", Plus(AugStat.OnHit, 20), Minus(AugStat.HealthPct, -20)),
            Card("Yarasa Kanadı", Plus(AugStat.AirJump, 5), Minus(AugStat.DashCharges, -2)),
            Card("Gölge Adımı", Plus(AugStat.DashDistance, 100), Minus(AugStat.DashCooldown, 20)),
            Card("Yağmacı Sürüsü", Plus(AugStat.Gold, 20), Minus(AugStat.EnemyCount, 20)),
            Card("Av Mevsimi", Plus(AugStat.XP, 20), Minus(AugStat.EnemyCount, 20)),
            Card("Kadim Fısıltı", Plus(AugStat.LevelNow, 5), Minus(AugStat.GoldLoseAll, 100)),
            Card("Sabırsız Ruh", Plus(AugStat.Cooldown, -20), Minus(AugStat.Damage, -10)),
            new("Sessiz Yemin", AugClass.Any, true, Plus(AugStat.Attack, 200), Minus(AugStat.NoAbilities, 1)),
            Card("Dev Kesici", AugClass.Knight, Plus(AugStat.MeleeSize, 50), Minus(AugStat.Tempo, -20)),
            Card("Mezar Soyucu", Plus(AugStat.RareDrop, 50), Minus(AugStat.Gold, -10), Minus(AugStat.XP, -10)),
            Card("Lanetli Hazine", Plus(AugStat.GoldNow, 2000), Minus(AugStat.NextWaveCount, 100)),
            Card("Tavşan Ayağı", Plus(AugStat.DashCharges, 3), Minus(AugStat.Miss, 10)),
            Card("Sis Pelerini", Plus(AugStat.Evasion, 30), Minus(AugStat.Miss, 10)),
            Card("Ruh Değişimi", Plus(AugStat.TeamGold, 750), Minus(AugStat.Swap, 1)),

            // Auto abilities and arrow augments (ID 64-72, CONTENT_CATALOG AUG-AUTO-01..09). Tuning: AugmentFx asset.
            Card("Gök Öfkesi", Plus(AugStat.Lightning, 1), Minus(AugStat.LightningSelf, 15)),
            Card("Ateş Halesi", Plus(AugStat.Fireballs, 2), Minus(AugStat.ManaPct, -15)),
            Card("Ok Fırtınası", Plus(AugStat.ArrowNova, 1), Minus(AugStat.MoveSpeed, -10)),
            Card("Yıldız Lütfu", Plus(AugStat.StarCall, 1), Minus(AugStat.HealthPct, -10)),
            Card("Barut Ucu", AugClass.ArrowUser, Plus(AugStat.ArrowBlast, 1), Minus(AugStat.ProjectileSpeed, -15)),
            Card("Sekme Teli", AugClass.ArrowUser, Plus(AugStat.ArrowBounce, 1), Minus(AugStat.ArrowDamage, -15)),
            Card("Kemik Delgi", AugClass.ArrowUser, Plus(AugStat.Pierce, 1), Minus(AugStat.Tempo, -10)),
            Card("İkiz Tüy", AugClass.ArrowUser, Plus(AugStat.Multishot, 1), Minus(AugStat.ArrowDamage, -20)),
            Card("Rüzgâr Çemberi", Plus(AugStat.Tornado, 1), Minus(AugStat.Tempo, -10)),

            // Former shop items (ID 73-75, CONTENT_CATALOG AUG-ITEM-01..03), now in the same pool.
            Card("Kızıl Diken", Plus(AugStat.Attack, 15), Minus(AugStat.Mana, -5)),
            Card("Ay Taşı", Plus(AugStat.Mana, 20), Minus(AugStat.Health, -5)),
            Card("Kabuk Tılsımı", Plus(AugStat.Health, 20), Minus(AugStat.Attack, -5)),
        };

        public static bool IsInstant(AugStat s) => s is AugStat.GoldNow or AugStat.GoldLoseAll or AugStat.LevelNow
            or AugStat.TeamGold or AugStat.NextWaveHealth or AugStat.NextWaveCount;

        public static bool IsTeam(AugStat s) => s is AugStat.EnemyHealth or AugStat.EnemyCount or AugStat.EliteExtra
            or AugStat.NextWaveHealth or AugStat.NextWaveCount or AugStat.TeamGold or AugStat.Swap;

        public static string Describe(AugStat stat, int value)
        {
            string sign = value > 0 ? "+" : "−";
            int abs = System.Math.Abs(value);
            switch (stat)
            {
                case AugStat.AirJump: return value == 1 ? "Havada bir kez daha zıpla" : $"{sign}{abs} hava zıplaması";
                case AugStat.Pierce: return $"{sign}{abs} mermi delme";
                case AugStat.OnHit: return $"{sign}{abs} vuruş başı hasar";
                case AugStat.DashCharges: return $"{sign}{abs} dash hakkı" + (value < 0 ? " (en az 0)" : "");
                case AugStat.ManaBurn: return $"Mana doluyken {abs} can/sn kaybı";
                case AugStat.BloodMagic: return "Mana yetmezse Q/E bedeli candan";
                case AugStat.BloodRisk: return "Candan bedel canı 1'e düşürebilir";
                case AugStat.NoAbilities: return "Q ve E kullanılamaz";
                case AugStat.TurretBlast: return "Turret mermileri patlar";
                case AugStat.StatShuffle: return value > 0 ? "Her dalga rastgele stat +2 kademe" : "Başka rastgele stat −1 kademe";
                case AugStat.Swap: return "Arkadaşınla yer değiş (solo: −%15 altın)";
                case AugStat.EliteExtra: return $"Her dalgaya +{abs} elite";
                case AugStat.GoldNow: return $"{sign}{abs} altın (anlık)";
                case AugStat.GoldLoseAll: return "Bütün altının kaybolur";
                case AugStat.LevelNow: return value > 0 ? $"+{abs} level (anlık)" : $"{abs} level kaybı (en az 1)";
                case AugStat.TeamGold: return $"Takıma +{abs}'er altın";
                case AugStat.NextWaveHealth: return $"Sonraki dalga düşman canı +%{abs}";
                case AugStat.NextWaveCount: return value == 100 ? "Sonraki normal dalga düşman sayısı 2 katı" : $"Sonraki normal dalga düşman sayısı +%{abs}";
                case AugStat.Lightning: return "Yıldırımlar düşer (kopya: daha sık)";
                case AugStat.LightningSelf: return $"%{abs} ihtimalle sana düşer (öldürmez)";
                case AugStat.Fireballs: return $"+{abs} dönen ateş topu";
                case AugStat.ArrowNova: return "Aralıklarla 360° ok yağmuru";
                case AugStat.StarCall: return "Aralıklarla düşmana gökten yıldız";
                case AugStat.Tornado: return "Aralıklarla savuran kasırga";
                case AugStat.ArrowBlast: return "Oklar çarpınca patlar";
                case AugStat.ArrowBounce: return $"Ok {abs} kez yakın düşmana seker";
                case AugStat.Multishot: return $"Her atışta +{abs} ok";
                case AugStat.Tempo when value <= -100: return "Saldırı aralığı 2 katı (−%100 hız)";
            }
            string label = stat switch
            {
                AugStat.Attack => "normal saldırı hasarı",
                AugStat.Tempo => "normal saldırı hızı",
                AugStat.Range => "normal saldırı menzili",
                AugStat.Health => "azami can",
                AugStat.Mana => "azami mana",
                AugStat.Close => "yakın hasar (<1,5 m)",
                AugStat.Distant => "dış menzil hasarı (≥1,5 m)",
                AugStat.Siphon => "düşmana isabet başına can",
                AugStat.Regen => "can/sn",
                AugStat.Desperate => "can %40 altındayken hasar",
                AugStat.Ward => "hasar direnci",
                AugStat.EHaste => "E yetenek hızı",
                AugStat.QHaste => "Q yetenek hızı",
                AugStat.Haste => "Q ve E yetenek hızı",
                AugStat.Gold => "altın kazancı",
                AugStat.XP => "XP kazancı",
                AugStat.Damage => "verilen hasar",
                AugStat.Boss => "boss hasarı",
                AugStat.HealthPct => "azami can",
                AugStat.ManaPct => "azami mana",
                AugStat.Armor => "zırh",
                AugStat.MoveSpeed => "hareket hızı",
                AugStat.AbilityPower => "yetenek gücü",
                AugStat.Lifesteal => "can çalma",
                AugStat.Miss => "ıskalama şansı",
                AugStat.Evasion => "kaçınma şansı",
                AugStat.ProjectileSpeed => "mermi hızı",
                AugStat.ManaRegen => "mana yenilenmesi",
                AugStat.Cooldown => "bütün bekleme süreleri",
                AugStat.DashDistance => "dash mesafesi",
                AugStat.DashCooldown => "dash bekleme süresi",
                AugStat.MeleeSize => "yakın dövüş silah boyutu",
                AugStat.RareDrop => "nadir silah düşme şansı",
                AugStat.TurretRate => "turret saldırı hızı",
                AugStat.TurretPrice => "turret fiyatı",
                AugStat.ItemPrice => "silah fiyatları",
                AugStat.EnemyHealth => "düşman canı",
                AugStat.EnemyCount => "düşman sayısı",
                AugStat.ArrowDamage => "ok hasarı",
                _ => throw new System.ArgumentOutOfRangeException(nameof(stat))
            };
            bool flat = stat is AugStat.Health or AugStat.Mana or AugStat.Siphon or AugStat.Regen;
            return sign + (flat ? "" : "%") + abs + " " + label;
        }
    }
}
