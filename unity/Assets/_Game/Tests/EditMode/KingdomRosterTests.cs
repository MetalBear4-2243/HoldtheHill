using System.Collections.Generic;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdom rosters (12-09, "none of them should share towers"): the roster rule on the real data
    /// (no tower in two kingdoms, every roster reaches flyers, every row has art for base, A1 and A2,
    /// names unique), the art rule (a tower wears its owner kingdom's art, whoever leads), and the
    /// rule for which runs sell a roster.
    /// </summary>
    public class KingdomRosterTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";

        private readonly List<Object> _made = new List<Object>();
        private Sprite _frame;

        [SetUp]
        public void SetUp()
        {
            var texture = new Texture2D(4, 4);
            _made.Add(texture);
            _frame = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            _made.Add(_frame);
            KingdomTowerLook.DefenderOverrideId = "";
        }

        [TearDown]
        public void TearDown()
        {
            KingdomTowerLook.DefenderOverrideId = "";
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        // ---- The roster rule, on the real data ----------------------------------------------------

        [Test]
        public void NoTower_IsInTwoKingdoms_OrTwiceInOne()
        {
            var seen = new Dictionary<TowerData, string>();
            foreach (KingdomData kingdom in Real().Kingdoms)
            {
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    Assert.That(row.Data, Is.Not.Null, $"{kingdom.Id} has a roster row with no tower data.");
                    Assert.That(row.Prefab, Is.Not.Null, $"{kingdom.Id}: {row.Data.name} has no prefab.");
                    Assert.That(seen.ContainsKey(row.Data), Is.False,
                        $"{row.Data.name} is in {kingdom.Id} and in {(seen.TryGetValue(row.Data, out string first) ? first : "")}: no kingdom shares a tower.");
                    seen[row.Data] = kingdom.Id;
                }
            }
        }

        [Test]
        public void EveryRoster_HasATowerThatReachesFlyers()
        {
            foreach (KingdomData kingdom in WithRosters())
            {
                bool reaches = false;
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    reaches |= row.Prefab != null && row.Prefab.ReachesFlying;
                }

                Assert.That(reaches, Is.True, $"{kingdom.Id} has no tower that reaches a flyer: a wasp wave could not be stopped.");
            }
        }

        [Test]
        public void EveryRow_HasItsKingdomsArt_ForBaseA1AndA2_AndTheArtsName()
        {
            foreach (KingdomData kingdom in WithRosters())
            {
                Assert.That(kingdom.TowerArt, Is.Not.Null, $"{kingdom.Id} has a roster but no tower art.");
                var classes = new HashSet<string>();
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    string what = $"{kingdom.Id} {row.Data.name} ({row.ArtClass})";
                    Assert.That(classes.Add(row.ArtClass), Is.True, $"{what}: two towers of one kingdom wear the same art class.");
                    KingdomTowerArt.Entry entry = kingdom.TowerArt.FindClass(row.ArtClass);
                    Assert.That(entry, Is.Not.Null, $"{what}: the kingdom has no art of that class.");
                    Assert.That(entry.Idle, Is.Not.Empty, $"{what}: no base idle frames.");
                    Assert.That(entry.Attack, Is.Not.Empty, $"{what}: no base attack frames.");
                    Assert.That(entry.Card, Is.Not.Null, $"{what}: no card picture.");
                    Assert.That(entry.Upgrades.Length, Is.GreaterThanOrEqualTo(2), $"{what}: needs A1 and A2.");
                    for (int u = 0; u < 2; u++)
                    {
                        Assert.That(entry.Upgrades[u].Idle, Is.Not.Empty, $"{what}: upgrade A{u + 1} has no idle frames.");
                        Assert.That(entry.Upgrades[u].Attack, Is.Not.Empty, $"{what}: upgrade A{u + 1} has no attack frames.");
                    }

                    Assert.That(row.DisplayName, Is.EqualTo(entry.DisplayName), $"{what}: the roster's name and the art's name differ.");
                    Assert.That(KingdomTowerLook.ForOwner(Real(), row.Data), Is.SameAs(entry), $"{what}: the art rule finds another entry.");
                }
            }
        }

        [Test]
        public void DisplayNames_AreUnique_AcrossEveryRoster()
        {
            var seen = new HashSet<string>();
            foreach (KingdomData kingdom in WithRosters())
            {
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    Assert.That(row.DisplayName, Is.Not.Empty, $"{kingdom.Id} {row.Data.name} has no name.");
                    Assert.That(seen.Add(row.DisplayName), Is.True, $"Two towers are called {row.DisplayName}.");
                }
            }
        }

        [Test]
        public void RosterOffers_AreTheRows_InKeyOrder()
        {
            foreach (KingdomData kingdom in WithRosters())
            {
                List<TowerPlacer.Offer> offers = kingdom.RosterOffers();
                Assert.That(offers.Count, Is.EqualTo(kingdom.TowerRoster.Count));
                Assert.That(offers.Count, Is.LessThanOrEqualTo(ShopPlacerBinding.NumberKeys), $"{kingdom.Id}: more towers than number keys.");
                for (int i = 0; i < offers.Count; i++)
                {
                    Assert.That(offers[i].Data, Is.SameAs(kingdom.TowerRoster[i].Data));
                    Assert.That(offers[i].Prefab, Is.SameAs(kingdom.TowerRoster[i].Prefab));
                    Assert.That(ShopPlacerBinding.KeyFor(offers, offers[i].Data), Is.EqualTo(i + 1), "The number keys follow the roster.");
                }
            }
        }

        // The full table of the three-kingdoms design (TD, 12-09; six each since 12-10), in number-key
        // order: the starter, the tower that reaches flyers, then by cost.
        private static readonly (string Kingdom, string Data, string ArtClass, string Name)[] Lean =
        {
            ("fire", "EmberGuard", "tank", "Ember Guard"),
            ("fire", "FlareStinger", "sniper", "Flare Stinger"),
            ("fire", "AshRaider", "assassin", "Ash Raider"),
            ("fire", "FireAnt", "alchemist", "Kiln Brewer"),
            ("fire", "HearthDrummer", "cleric", "Hearth Drummer"),
            ("fire", "MagmaMajor", "knight", "Magma Major"),
            ("carpenter", "TrapJawAnt", "monk", "Chisel Bite"),
            ("carpenter", "NailLancer", "sniper", "Nail Lancer"),
            ("carpenter", "OakDoorkeeper", "tank", "Oak Doorkeeper"),
            ("carpenter", "SapAnt", "artificer", "Gallery Wright"),
            ("carpenter", "MalletDrummer", "cleric", "Mallet Drummer"),
            ("carpenter", "CarpenterAnt", "knight", "Timber Major"),
            ("army", "Ant", "tank", "Bivouac"),
            ("army", "BulletAnt", "sniper", "Column Rifle"),
            ("army", "CrazyAnt", "assassin", "Swarm Raider"),
            ("army", "SabreSoldier", "knight", "Sabre Soldier"),
            ("army", "GasSapper", "alchemist", "Gas Sapper"),
            ("army", "MatabeleAnt", "cleric", "Raid Bugler"),
        };

        [Test]
        public void FireCarpenterAndArmy_FieldTheLeanTable_InOrder([Values("fire", "carpenter", "army")] string kingdomId)
        {
            KingdomData kingdom = Real().Find(kingdomId);
            Assert.That(kingdom, Is.Not.Null);
            var expected = new List<(string Kingdom, string Data, string ArtClass, string Name)>();
            foreach (var row in Lean)
            {
                if (row.Kingdom == kingdomId)
                {
                    expected.Add(row);
                }
            }

            Assert.That(expected.Count, Is.EqualTo(6));
            Assert.That(kingdom.TowerRoster.Count, Is.EqualTo(6), $"{kingdomId} fields six towers: the bottom bar shows six cards.");
            Assert.That(kingdom.TowerRoster[1].Prefab.ReachesFlying, Is.True, $"{kingdomId} key 2 is the tower that reaches flyers.");
            for (int i = 3; i < 6; i++)
            {
                Assert.That(kingdom.TowerRoster[i].Data.honeydewCost, Is.GreaterThanOrEqualTo(kingdom.TowerRoster[i - 1].Data.honeydewCost),
                    $"{kingdomId} keys 3 to 6 run by cost.");
            }

            for (int i = 0; i < expected.Count; i++)
            {
                KingdomData.TowerRow row = kingdom.TowerRoster[i];
                Assert.That(row.Data != null ? row.Data.name : null, Is.EqualTo(expected[i].Data), $"{kingdomId} key {i + 1}");
                Assert.That(row.ArtClass, Is.EqualTo(expected[i].ArtClass), $"{kingdomId} key {i + 1}");
                Assert.That(row.DisplayName, Is.EqualTo(expected[i].Name), $"{kingdomId} key {i + 1}");
            }
        }

        [Test]
        public void TheEightOldTowers_KeepTheirIdsAndPrefabs_OneKingdomEach()
        {
            var owners = new Dictionary<string, string>
            {
                ["FireAnt"] = "fire",
                ["TrapJawAnt"] = "carpenter", ["CarpenterAnt"] = "carpenter", ["SapAnt"] = "carpenter",
                ["Ant"] = "army", ["BulletAnt"] = "army", ["CrazyAnt"] = "army", ["MatabeleAnt"] = "army",
            };
            foreach (KeyValuePair<string, string> pair in owners)
            {
                var data = AssetDatabase.LoadAssetAtPath<TowerData>($"Assets/_Game/Features/Towers/Data/{pair.Key}.asset");
                var prefab = AssetDatabase.LoadAssetAtPath<Tower>($"Assets/_Game/Features/Towers/Prefabs/Tower_{pair.Key}.prefab");
                Assert.That(data, Is.Not.Null, pair.Key);
                KingdomData owner = KingdomTowerLook.OwnerOf(Real(), data);
                Assert.That(owner != null ? owner.Id : null, Is.EqualTo(pair.Value), $"{pair.Key}'s kingdom");
                Assert.That(owner.TryFindRow(data, out KingdomData.TowerRow row), Is.True);
                Assert.That(row.Prefab, Is.SameAs(prefab), $"{pair.Key} builds another prefab");
            }
        }

        // ---- The art rule, on made-up kingdoms ----------------------------------------------------

        [Test]
        public void ATower_WearsItsOwnerKingdomsArt_WhoeverLeads()
        {
            TowerData ember = Data("EmberGuard");
            TowerData bivouac = Data("Ant");
            KingdomData fire = Kingdom("fire", ("tank", "Ember Guard"), ember);
            KingdomData army = Kingdom("army", ("tank", "Bivouac"), bivouac);
            KingdomRoster roster = Roster(null, fire, army);

            Assert.That(KingdomTowerLook.OwnerOf(roster, ember), Is.SameAs(fire));
            Assert.That(KingdomTowerLook.OwnerOf(roster, bivouac), Is.SameAs(army));
            Assert.That(KingdomTowerLook.OwnerOf(roster, Data("Nobody")), Is.Null);

            // A siege of the Fire hill by an Army player: the defenders are Fire's, in Fire's art.
            KingdomTowerLook.DefenderOverrideId = "fire";
            Assert.That(KingdomTowerLook.ForChosen(roster, ember).DisplayName, Is.EqualTo("Ember Guard"));
            // And a tower of the other kingdom on the same map still wears its own (a teaser, a mixed map).
            Assert.That(KingdomTowerLook.ForChosen(roster, bivouac).DisplayName, Is.EqualTo("Bivouac"));

            KingdomTowerLook.DefenderOverrideId = "army";
            Assert.That(KingdomTowerLook.ForChosen(roster, ember).DisplayName, Is.EqualTo("Ember Guard"));
            Assert.That(KingdomTowerLook.ForChosen(roster, bivouac).DisplayName, Is.EqualTo("Bivouac"));
        }

        [Test]
        public void TheArt_IsFoundByClass_NotByTheTowerTheArtAssetLists()
        {
            // The art assets list the old eight towers; a new tower is found by its roster row's class.
            TowerData oldTank = Data("Ant");
            TowerData ember = Data("EmberGuard");
            KingdomData fire = Kingdom("fire", ("tank", "Ember Guard"), ember);
            fire.TowerArt.Towers[0].Tower = oldTank;
            KingdomRoster roster = Roster(null, fire);

            Assert.That(KingdomTowerLook.ForOwner(roster, ember), Is.SameAs(fire.TowerArt.Towers[0]));
            Assert.That(KingdomTowerLook.ForOwner(roster, oldTank), Is.Null, "The old tank is not on Fire's roster.");
        }

        [Test]
        public void ATowerNoKingdomFields_WearsTheLeadingKingdomsArtForIt()
        {
            TowerData stray = Data("Stray");
            KingdomData winter = Kingdom("winter", ("tank", "Frost Wall"));
            winter.TowerArt.Towers[0].Tower = stray;
            KingdomRoster roster = Roster(null, winter);

            KingdomTowerLook.DefenderOverrideId = "winter";
            Assert.That(KingdomTowerLook.ForChosen(roster, stray).DisplayName, Is.EqualTo("Frost Wall"));
        }

        [Test]
        public void WithNoKingdomLeading_EveryTowerWearsThePlainSet_NewTowersByClass()
        {
            TowerData ember = Data("EmberGuard");
            TowerData oldTank = Data("Ant");
            KingdomData fire = Kingdom("fire", ("tank", "Ember Guard"), ember);
            KingdomTowerArt plain = Art("plain", ("tank", ""));
            plain.Towers[0].Tower = oldTank;
            KingdomRoster roster = Roster(plain, fire);

            // The Moon's siege: an override that names no kingdom.
            KingdomTowerLook.DefenderOverrideId = "moon";
            Assert.That(KingdomTowerLook.ForChosen(roster, oldTank), Is.SameAs(plain.Towers[0]));
            Assert.That(KingdomTowerLook.ForChosen(roster, ember), Is.SameAs(plain.Towers[0]), "A new tower wears the plain art of its class.");
            Assert.That(KingdomTowerLook.NameFor(KingdomTowerLook.ForChosen(roster, ember), ember), Is.EqualTo(ember.towerName));
        }

        // ---- Which runs sell a roster --------------------------------------------------------------

        [Test]
        public void ARun_SellsTheRoster_OnlyWhenAKingdomWithOneLeads_OutsideBootCampAndSieges()
        {
            Assert.That(KingdomOffers.UsesRoster(siege: false, bootCamp: false, kingdomLeads: true, rosterCount: 4), Is.True);
            Assert.That(KingdomOffers.UsesRoster(siege: false, bootCamp: false, kingdomLeads: false, rosterCount: 0), Is.False, "No kingdom chosen: the scene's list.");
            Assert.That(KingdomOffers.UsesRoster(siege: false, bootCamp: false, kingdomLeads: true, rosterCount: 0), Is.False, "A kingdom with no roster: the scene's list.");
            Assert.That(KingdomOffers.UsesRoster(siege: false, bootCamp: true, kingdomLeads: true, rosterCount: 4), Is.False, "Boot Camp keeps its hand-set list.");
            Assert.That(KingdomOffers.UsesRoster(siege: true, bootCamp: false, kingdomLeads: true, rosterCount: 4), Is.False, "A siege's defenders are the rival's.");
        }

        [Test]
        public void BootCampScenes_AreKnownByName()
        {
            Assert.That(KingdomOffers.IsBootCamp("L00_TutorialHill_Gameplay"), Is.True);
            Assert.That(KingdomOffers.IsBootCamp("B2_KnowYourAnts_Gameplay"), Is.True);
            Assert.That(KingdomOffers.IsBootCamp("B4_RoyalDecree_Gameplay"), Is.True);
            Assert.That(KingdomOffers.IsBootCamp("L10_Field_Gameplay"), Is.False);
            Assert.That(KingdomOffers.IsBootCamp("L01_Meadow_Gameplay"), Is.False);
            Assert.That(KingdomOffers.IsBootCamp("Hill01_Gameplay"), Is.False);
            Assert.That(KingdomOffers.IsBootCamp(null), Is.False);
        }

        [Test]
        public void SetOffers_ReplacesTheList_PutsTheGhostAway_AndTellsTheShop()
        {
            var holder = new GameObject("Placer Test");
            _made.Add(holder);
            holder.SetActive(false);
            var placer = holder.AddComponent<TowerPlacer>();
            TowerData first = Data("First");
            TowerData second = Data("Second");
            int told = 0;
            placer.OffersChanged += () => told++;

            placer.SetOffers(new List<TowerPlacer.Offer> { new TowerPlacer.Offer { Data = first }, new TowerPlacer.Offer { Data = second } });

            Assert.That(told, Is.EqualTo(1));
            Assert.That(placer.OfferList.Count, Is.EqualTo(2));
            Assert.That(placer.Offers(first), Is.True);
            Assert.That(placer.Selected.HasValue, Is.False);
            Assert.That(ShopPlacerBinding.KeyFor(placer.OfferList, second), Is.EqualTo(2));

            placer.SetOffers(new List<TowerPlacer.Offer> { new TowerPlacer.Offer { Data = second } });
            Assert.That(placer.Offers(first), Is.False, "The old list is gone.");
            Assert.That(ShopPlacerBinding.KeyFor(placer.OfferList, second), Is.EqualTo(1));
        }

        // ---- Helpers --------------------------------------------------------------------------------

        private static KingdomRoster Real()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.That(roster, Is.Not.Null);
            return roster;
        }

        // Kingdoms with a roster of their own. Winter and Sugar have none on this branch (they leave the
        // game, 12-09) and sell the level's list, so the roster rule does not apply to them.
        // ---- Shared lists ---------------------------------------------------------------------

        [Test]
        public void TheShopInTheUiScene_HasACard_ForEveryRosterTower()
        {
            // The shop makes one card per tower in its list; a roster tower with no card could not be bought.
            // The list is an override on Adam's TowerList prefab in UI.unity (the prefab keeps its eight).
            string scene = System.IO.File.ReadAllText("Assets/_Game/Scenes/UI.unity");
            foreach (KingdomData kingdom in WithRosters())
            {
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(row.Data));
                    bool inPrefab = false;
                    var prefabShop = AssetDatabase.LoadAssetAtPath<TowerShopManager>("Assets/_Game/Features/UI/TowerListPrefab/TowerList.prefab");
                    foreach (TowerData listed in prefabShop.availableTowers)
                    {
                        inPrefab |= listed == row.Data;
                    }

                    Assert.That(inPrefab || scene.Contains("objectReference: {fileID: 11400000, guid: " + guid + ", type: 2}"), Is.True,
                        $"{kingdom.Id}: {row.Data.name} has no shop card in UI.unity.");
                }
            }
        }

        [Test]
        public void TheAlmanac_HasAnEntry_ForEveryRosterTower_AndNamesTheKingdomOfTheNewOnes()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<HoldTheHill.Features.Almanac.AlmanacCatalogue>(
                "Assets/_Game/Features/Almanac/Data/AlmanacCatalogue.asset");
            Assert.That(catalogue, Is.Not.Null);
            foreach (KingdomData kingdom in WithRosters())
            {
                foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    var entry = AssetDatabase.LoadAssetAtPath<HoldTheHill.Features.Almanac.AlmanacEntry>(
                        "Assets/_Game/Features/Almanac/Data/Entries/Tower_" + row.Data.name + ".asset");
                    Assert.That(entry, Is.Not.Null, $"{row.Data.name} has no Almanac entry.");
                    CollectionAssert.Contains(catalogue.Entries, entry, $"{row.Data.name}'s entry is not in the catalogue.");
                    Assert.That(entry.Icon, Is.Not.Null, row.Data.name);
                    // The 18 pages are hand-written since FX4 (12-10): short plain sentences, no longer the card's
                    // line with more behind it. Every page names its kingdom and uses no old plain tower name.
                    Assert.That(entry.Description, Is.Not.Empty, row.Data.name);
                    Assert.That(entry.Description, Does.EndWith(char.ToUpperInvariant(kingdom.Id[0]) + kingdom.Id.Substring(1) + " kingdom only."),
                        $"{row.Data.name}'s entry should say whose tower it is.");
                    Assert.That(entry.Description, Does.Not.Contain("("), $"{row.Data.name}'s entry carries a bracketed name.");
                    Assert.That(entry.Description.Split(new[] { ". " }, System.StringSplitOptions.RemoveEmptyEntries).Length, Is.LessThanOrEqualTo(5),
                        $"{row.Data.name}'s entry is long.");
                }
            }
        }

        private static List<KingdomData> WithRosters()
        {
            var kingdoms = new List<KingdomData>();
            foreach (KingdomData kingdom in Real().Kingdoms)
            {
                if (kingdom != null && kingdom.TowerRoster.Count > 0)
                {
                    kingdoms.Add(kingdom);
                }
            }

            return kingdoms;
        }

        private TowerData Data(string id)
        {
            var data = ScriptableObject.CreateInstance<TowerData>();
            data.name = id;
            data.towerName = id + " (own name)";
            _made.Add(data);
            return data;
        }

        private KingdomTowerArt Art(string id, params (string ArtClass, string Name)[] classes)
        {
            var art = ScriptableObject.CreateInstance<KingdomTowerArt>();
            _made.Add(art);
            var entries = new List<KingdomTowerArt.Entry>();
            foreach ((string artClass, string name) in classes)
            {
                entries.Add(new KingdomTowerArt.Entry { ArtClass = artClass, DisplayName = name, Idle = new[] { _frame }, Attack = new[] { _frame } });
            }

            art.SetForBuilder(id, entries);
            return art;
        }

        // A kingdom with one art class and, when given, one roster row of that class.
        private KingdomData Kingdom(string id, (string ArtClass, string Name) art, TowerData fielded = null)
        {
            var kingdom = ScriptableObject.CreateInstance<KingdomData>();
            _made.Add(kingdom);
            kingdom.SetIdForBuilder(id);
            kingdom.SetTowerArtForBuilder(Art(id, art));
            if (fielded != null)
            {
                kingdom.SetTowerRosterForBuilder(new List<KingdomData.TowerRow>
                {
                    new KingdomData.TowerRow { Data = fielded, ArtClass = art.ArtClass, DisplayName = art.Name },
                });
            }

            return kingdom;
        }

        private KingdomRoster Roster(KingdomTowerArt plain, params KingdomData[] kingdoms)
        {
            var roster = ScriptableObject.CreateInstance<KingdomRoster>();
            _made.Add(roster);
            roster.SetKingdomsForBuilder(new List<KingdomData>(kingdoms));
            roster.SetPlainTowerArtForBuilder(plain);
            return roster;
        }
    }
}
