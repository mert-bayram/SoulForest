namespace SoulForest.Enemies
{
    /// <summary>One enemy type as the Kodeks shows it. FirstWave: the wave it first appears in (from WaveDirector's wave table).
    /// Tier: 0 normal, 1 elite, 2 boss (the Kodeks card paper: bronze, silver, gold).</summary>
    public readonly struct EnemyInfo
    {
        public readonly string Name, Behaviour, Appears;
        public readonly int FirstWave, Tier;
        public EnemyInfo(string name, int firstWave, string appears, string behaviour, int tier = 0)
        {
            Name = name; FirstWave = firstWave; Appears = appears; Behaviour = behaviour; Tier = tier;
        }
    }

    /// <summary>
    /// Enemy list for the main menu Kodeks. Add a new enemy type here (one entry) when its prefab joins the wave table;
    /// the first waves below must match WaveDirector's values in the ForestArena scene (rangedFromWave, flyingEyeFromWave,
    /// eliteFromWave, bossEvery; EnemyTests checks them).
    /// </summary>
    public static class EnemyCatalog
    {
        public const int FlyingEyeFromWave = 1, RangedFromWave = 2, EliteFromWave = 4, BossEvery = 5;

        public static readonly EnemyInfo[] Enemies =
        {
            new("Soul Stealer", 1, "Boss dalgaları dışında",
                "Sağ veya sol eliyle saldırır. Her isabet görüşün kenarlarını 5 saniye karartır. Her vuruşun etkisi ayrı sona erer."),
            new("Uçan Göz", FlyingEyeFromWave, "İlk dalgada 2, sonraki normal dalgalarda giderek daha kalabalık (tek oyuncu)",
                "3–4 m yüksekte hedefinin çevresinde süzülür. Titreyip kızarınca gözden kırmızı bir çizgi ve yerde kırmızı bir daire çıkar: oraya çok hızlı dalar, biraz ileri gidip yavaşlar. 2–3 dalıştan sonra dinlenir. Yalnız dalışta kılıç menziline iner."),
            new("Witch", RangedFromWave, "2. dalgadan itibaren normal dalgalarda",
                "Uzaktan mor ateş topları fırlatır. Yaklaştığında mor halka bir saniyede yere düşer. İçinde kalırsan hasar alır ve yavaşlarsın."),
            new("Wraith", EliteFromWave, "Elite: boss dalgaları dışında her dalgada 1 (oyuncu sayısıyla artar; Kurt Çağrısı ile 1. dalgadan)",
                "Yerden yarım metre yukarıda at gibi geniş yaylarla döner. Oyuncuya kilitlenince önünde kırmızı bir çizgi yanıp söner, kalınlaşıp beyaza döner; sonra çizgi boyunca hücum eder, yolundaki herkese vurup iter. Iskalasa da durmaz, geniş bir U dönüşüyle geri gelir. Ölünce rastgele bir sınıfın başlangıç silahını düşürür.", 1),
            new("Boss", BossEvery, $"Her {BossEvery}. dalgada tek başına",
                "Yerdeki kırmızı alandan çık. Menzilden uzaklaşırsan saldırı serisini kesip peşinden koşar. Üstünde can çubuğu görünür. Ölünce dalga hemen biter ve yerdeki bütün altın ve ruhlar toplanır.", 2),
        };
    }
}
