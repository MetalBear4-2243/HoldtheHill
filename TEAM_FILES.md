# Teammate files changed on nilly/skill-tree (need owner OK before PR)
- unity/Assets/_Game/Features/Towers/Scripts/Tower.cs: Range, Damage and ConeDegrees read through Stats; new TowerId; attack/targeting use them
- unity/Assets/_Game/Features/Towers/Scripts/TowerTempo.cs: FireRateFactor is backed by the frenzy source in Stats (same API)
- unity/Assets/_Game/Features/Towers/Scripts/SlowAura.cs, PoisonOnHits.cs, MineLayer.cs, Mine.cs: slow strength/duration, poison damage/duration, mine damage and blast radius read through Stats; Mine gets Arm(damage, towerId) and Detonate(delay)
