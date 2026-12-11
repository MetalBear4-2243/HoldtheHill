namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// Every moment the Beta sound pack has a sound for, one per row of <see cref="SfxCatalog"/>.
    /// The numbers are saved in the catalog asset: add new moments at the end, never renumber.
    /// Source and import table: <c>B:\Scratch\Inbox\hth-beta-build\reports\SFX.md</c>.
    /// </summary>
    public enum SfxEvent
    {
        // Enemies
        EnemyTickClink = 0,
        EnemyWolfSpiderBurst = 1,
        EnemySpiderlingPop = 2,
        EnemyPondSkaterSkid = 3,
        EnemyBombardierSwell = 4,
        EnemyBombardierBurst = 5,
        EnemyMedicMiteHeal = 6,
        EnemyMoonAntCrumble = 7,

        // Bosses
        BossArrive = 8,
        BossStagWindup = 9,
        BossStagCharge = 10,
        BossStagWinded = 11,
        BossToadMark = 12,
        BossToadSwallow = 13,
        BossToadMiss = 14,
        BossAntlionDig = 15,
        BossAntlionEmerge = 16,
        BossMoonQueenFullMoon = 17,
        BossMoonQueenNewMoon = 18,
        BossMoonQueenSummon = 19,

        // Hazards
        HazardWindGustWarn = 20,
        HazardWindGust = 21,
        HazardSapDripWarn = 22,
        HazardSapDrip = 23,
        HazardSunbeamWarn = 24,
        HazardSunbeam = 25,
        HazardEclipseWarn = 26,
        HazardEclipse = 27,
        HazardSandPit = 28,

        // Power-ups
        PowerUpDrop = 29,
        PowerUpCollect = 30,
        PowerUpUseSwarmFrenzy = 31,
        PowerUpUseRoyalGift = 32,
        PowerUpUseRoyalJelly = 33,
        PowerUpUseStickyFlood = 34,
        PowerUpUseAcidRain = 35,
        PowerUpUseHardShell = 36,

        // Siege
        SiegeMusterClick = 37,
        SiegeMusterUndo = 38,
        SiegeChargeHorn = 39,
        SiegeHillHit = 40,
        SiegeHillBreak = 41,
        SiegeThreadFray = 42,
        SiegeThreadSnap = 43,
        SiegeDigIn = 44,

        // Game feel
        FeelEnemyHit = 45,
        FeelDeathPuff = 46,
        FeelHoneydewCoin = 47,
        FeelQueenHit = 48,
        FeelWaveBanner = 49,

        // Refusal
        UiRefuse = 50,

        // World map
        MapHexSelect = 51,
        MapWedgeWon = 52,
        MapHexClaimed = 53,
        MapKingdomFreed = 54,
    }
}
