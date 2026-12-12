namespace Walogamejam.Economy
{
    public enum AugStat { Attack, Tempo, Range, Health, Mana, Close, Distant, Siphon, Regen, Desperate, Ward, EHaste, QHaste, Haste, Gold, XP, Damage, Boss, AirJump }

    public readonly struct Augment
    {
        public readonly string Name;
        public readonly AugStat Benefit, Cost;
        public readonly int Gain, Loss;

        public Augment(string name, AugStat benefit, int gain, AugStat cost, int loss)
        {
            Name = name; Benefit = benefit; Gain = gain; Cost = cost; Loss = loss;
        }

        public string Effect => AugmentCatalog.Describe(Benefit, Gain) + "  ·  " + AugmentCatalog.Describe(Cost, Loss);
    }

    public static class AugmentCatalog
    {
        public const int AirJumpId = 30; // Appended to preserve existing card IDs.
        public static int TierOf(int id) => id == AirJumpId ? 0 : id / 10;
        public static readonly string[] Tiers = { "Gümüş", "Altın", "Prizmatik" };
        public static readonly int[] Prices = { 500, 1000, 2000 };
        public static readonly Augment[] Cards =
        {
            // Gümüş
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
            // Altın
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
            // Prizmatik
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
            new("Hava Adımı", AugStat.AirJump, 1, AugStat.Mana, -8),
        };

        public static string Describe(AugStat stat, int value)
        {
            if (stat == AugStat.AirJump) return "Havada bir kez daha zıpla";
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
                AugStat.Gold => "kişisel altın",
                AugStat.XP => "kişisel XP",
                AugStat.Damage => "verilen hasar",
                AugStat.Boss => "boss hasarı",
                _ => throw new System.ArgumentOutOfRangeException(nameof(stat))
            };
            bool flat = stat is AugStat.Health or AugStat.Mana or AugStat.Siphon or AugStat.Regen;
            return (value > 0 ? "+" : "−") + (flat ? "" : "%") + System.Math.Abs(value) + " " + label;
        }
    }
}
