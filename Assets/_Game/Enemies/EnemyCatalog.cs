namespace Walogamejam.Enemies
{
    /// <summary>One enemy type as the Kodeks shows it. FirstWave: the wave it first appears in (from WaveDirector's wave table).</summary>
    public readonly struct EnemyInfo
    {
        public readonly string Name, Behaviour, Appears;
        public readonly int FirstWave;
        public EnemyInfo(string name, int firstWave, string appears, string behaviour)
        {
            Name = name; FirstWave = firstWave; Appears = appears; Behaviour = behaviour;
        }
    }

    /// <summary>
    /// Enemy list for the main menu Kodeks. Add a new enemy type here (one entry) when its prefab joins the wave table;
    /// the first waves below must match WaveDirector's values in the ForestArena scene (rangedFromWave, eliteFromWave, bossEvery).
    /// </summary>
    public static class EnemyCatalog
    {
        public const int RangedFromWave = 2, EliteFromWave = 3, BossEvery = 5;

        public static readonly EnemyInfo[] Enemies =
        {
            new("Yakın dövüşçü", 1, "Her dalga",
                "En yakın ayaktaki oyuncuyu kovalar; turuncu uyarı renginden sonra yakından vurur."),
            new("Menzilli", RangedFromWave, "Normal grupların yaklaşık üçte biri",
                "8–13 m mesafede durur; uyarıdan sonra yavaş, görünür bir mermi atar. Dash ile mermiden kaçılır."),
            new("Elite", EliteFromWave, "Boss dalgaları dışında her dalgada 1 (oyuncu sayısıyla artar; Kurt Çağrısı ile 1. dalgadan)",
                "Hücum menziline yürür, yönünü kilitleyip düz çizgide hücum eder, çarptığı oyuncuya vurur. Ölünce rastgele bir sınıfın başlangıç silahını düşürür."),
            new("Boss", BossEvery, $"Her {BossEvery}. dalgada tek başına",
                "Büyük, dayanıklı, hızlı yakın dövüşçü; uzun uyarıyla ağır vurur. Üstünde can çubuğu görünür. Ölünce dalga hemen biter ve yerdeki bütün altın ve ruhlar toplanır."),
        };
    }
}
