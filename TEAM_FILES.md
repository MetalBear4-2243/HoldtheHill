# Teammate files changed on nilly/skill-tree (need owner OK before PR)
- unity/Assets/_Game/Features/Towers/Scripts/Tower.cs: Range, Damage and ConeDegrees read through Stats; new TowerId; attack/targeting use them
- unity/Assets/_Game/Features/Towers/Scripts/TowerTempo.cs: FireRateFactor is backed by the frenzy source in Stats (same API)
- unity/Assets/_Game/Features/Towers/Scripts/SlowAura.cs, PoisonOnHits.cs, MineLayer.cs, Mine.cs: slow strength/duration, poison damage/duration, mine damage and blast radius read through Stats; Mine gets Arm(damage, towerId) and Detonate(delay)
- unity/Assets/_Game/Features/Towers/Scripts/TowerPlacer.cs: new BuildCost(TowerData) and RefundFraction used by the card, affordability, charge, spent record and sell value
- unity/Assets/_Game/Features/Towers/Scripts/Tower.cs: NextUpgradeCost reads through Stats
- unity/Assets/_Game/Features/UI/TowerCardScript/TowerCardUI.cs: cost label uses TowerPlacer.BuildCost
- unity/Assets/_Game/Features/Economy/Scripts/Bounty.cs, WaveReward.cs, HoneydewWallet.cs: bounty, wave reward and starting honeydew read through Stats
- unity/Assets/_Game/Features/GameFlow/Scripts/Queen.cs: max health reads through Stats in Awake
