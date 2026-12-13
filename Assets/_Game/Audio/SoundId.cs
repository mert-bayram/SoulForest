namespace Walogamejam.Audio
{
    /// <summary>
    /// Every sound event the game can play. SoundLibrary keeps one slot per value; new values may only be appended
    /// at the end (the library matches slots by value, not by position, but appending keeps the Inspector order).
    /// </summary>
    public enum SoundId
    {
        // Weapon attacks
        DoubleswordAttack,
        KatanaAttack,
        ShortbowShot,
        StarwandBolt,
        GrimoireStarFall,
        GrimoireStarImpact,
        StaffBolt,

        // Q (character ability) and E (weapon ability), per class
        KnightQ,
        KnightE,
        MageQ,
        MageE,
        ArcherQ,
        ArcherE,

        // Enemies: Hit, Death, Warning per type in this order (EnemyBase picks the slot by offset; Elite = Süvari Hayalet)
        MeleeHit,
        MeleeDeath,
        MeleeWarning,
        RangedHit,
        RangedDeath,
        RangedWarning,
        EliteHit,
        EliteDeath,
        EliteWarning,
        BossHit,
        BossDeath,
        BossWarning,

        // Players
        PlayerHurt,
        PlayerDown,
        PlayerRevive,

        // Economy and progression
        GoldPickup,
        XpPickup,
        LevelUp,
        ShopBuy,

        // Waves
        WaveStart,
        WaveEnd,
        BossIntro,

        // Turrets
        TurretFire,
        TurretBreak,

        // Interface
        UiClick,

        // Augments (Yan Etki): empty slots until the team adds clips
        AugmentMiss,
        AugmentEvade,
        AugmentSwap,

        // Altın-tier auto abilities and arrow augments (empty slots)
        LightningFlash,
        Thunder,
        FireballHit,
        ArrowNova,
        StarCall,
        TornadoStart,
        ArrowBlast,
        ArrowBounce,

        // Shop Şeytanın Gözü (slot machine, PreparationShop): reel spin, a reel stops, a card is taken, a slot is rerolled (empty slots)
        SlotSpin,
        SlotStop,
        SlotTake,
        SlotReroll,

        // Enemies, more slots (empty): movement (repeats while moving) and attack (the moment the attack lands / fires /
        // the charge or rush starts) for the first four types, then all five for Uçan Göz. EnemyBase picks them by offset.
        MeleeMove,
        MeleeAttack,
        RangedMove,
        RangedAttack,
        EliteMove,
        EliteAttack,
        BossMove,
        BossAttack,
        FlyingEyeMove,
        FlyingEyeWarning,
        FlyingEyeAttack,
        FlyingEyeHit,
        FlyingEyeDeath,
    }

    public enum MusicId
    {
        None = -1,
        MainMenu,
        Match,
        BossWave,
        Defeat,
    }
}
