using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.HoneydewDrops;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = HoldTheHill.EditorTools.AlphaRunFrameBuilder;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The siege (DESIGN 5): imports its art, makes the eight ant prefabs and their unit cards, adds
    /// the Moon Hill to the hill art, and puts the <see cref="SiegeDirector"/> in the shared battle
    /// scene. Its HUD pieces are made in <see cref="LayOutHud"/>, which <see cref="HudLayoutBuilder"/>
    /// calls (that builder is the only one that places HUD pieces).
    /// </summary>
    /// <remarks>
    /// Safe to run again. Runs in <see cref="BetaBuildAll"/> after <see cref="BetaArtBuilder"/> (the ant
    /// prefabs are copies of the dressed enemy prefabs; the Moon Hill is added to the hill art that
    /// builder rewrites) and before <see cref="HudLayoutBuilder"/>.
    /// Batch: <c>-executeMethod HoldTheHill.EditorTools.SiegeBuilder.BuildFromCommandLine</c>.
    /// </remarks>
    internal static class SiegeBuilder
    {
        private const string ArtFolder = "Assets/_Game/Features/Siege/Art";
        private const string PrefabFolder = "Assets/_Game/Features/Siege/Prefabs";
        private const string DataFolder = "Assets/_Game/Features/Siege/Data";
        internal const string RosterPath = DataFolder + "/SiegeRoster.asset";
        private const string EnemyPrefabFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";
        private const string FieldScenePath = "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity";
        private const string DirectorName = "Siege";
        private const string ThreadName = "Moon Thread";
        internal const string MoonId = "moon";

        /// <summary>An ant is drawn smaller than the tower it comes from: it walks a one-cell road.</summary>
        private const float AntScale = 0.7f;

        private sealed class UnitSpec
        {
            public string Key;          // art tag: worker, runner, ...
            public string Tower;        // TowerData asset name
            public string Source;       // enemy prefab the ant is a copy of
            public int Cost;
            public int Ants = 1;
            public double Health;
            public float Speed;
            public int Damage;
            public Action<GameObject> Extra;
        }

        // DESIGN 5.3. Card order is the number-key order.
        private static UnitSpec[] Units() => new[]
        {
            new UnitSpec { Key = "worker", Tower = "Ant", Source = "Enemy_Basic", Cost = 20, Health = 40, Speed = 1.6f, Damage = 3 },
            new UnitSpec { Key = "runner", Tower = "BulletAnt", Source = "Enemy_Basic", Cost = 25, Health = 22, Speed = 3.0f, Damage = 4 },
            new UnitSpec { Key = "crazy_swarm", Tower = "CrazyAnt", Source = "Enemy_Basic", Cost = 30, Ants = 4, Health = 10, Speed = 2.6f, Damage = 1 },
            new UnitSpec { Key = "fire_sapper", Tower = "FireAnt", Source = "Enemy_Basic", Cost = 60, Health = 30, Speed = 1.4f, Damage = 18 },
            new UnitSpec
            {
                Key = "sap_carrier", Tower = "SapAnt", Source = "Enemy_Basic", Cost = 45, Health = 35, Speed = 1.5f, Damage = 3,
                Extra = root => Set(Ensure<SiegeDeathSplat>(root), so =>
                {
                    so.FindProperty("_radius").floatValue = 1.5f;
                    so.FindProperty("_missSeconds").floatValue = 2.5f;
                }),
            },
            new UnitSpec
            {
                Key = "shield_bearer", Tower = "CarpenterAnt", Source = "Enemy_RhinoBeetle", Cost = 70, Health = 60, Speed = 1.1f, Damage = 6,
                Extra = root => Set(root.GetComponent<RhinoBeetleEnemy>(), so =>
                {
                    so.FindProperty("_shieldCapacity").floatValue = 60f;
                    so.FindProperty("_shieldRegrowDelay").floatValue = 3f;
                    so.FindProperty("_shieldRegrowPerSecond").floatValue = 20f;
                }),
            },
            new UnitSpec
            {
                Key = "jaw_roller", Tower = "TrapJawAnt", Source = "Enemy_RollyPolly", Cost = 50, Health = 45, Speed = 1.3f, Damage = 5,
                Extra = root => Set(root.GetComponent<RollyPollyEnemy>(), so =>
                {
                    so.FindProperty("_maxCurls").intValue = 3;
                    so.FindProperty("_rollDistance").floatValue = 3f;
                    so.FindProperty("_curledDamageShare").floatValue = 0.4f;
                    so.FindProperty("_curledSpeedMultiplier").floatValue = 2f;
                    // No drawn ball for this ant: it keeps the shrink and the grey tell while it rolls.
                    so.FindProperty("_curledScale").floatValue = 0.75f;
                    so.FindProperty("_curledTint").colorValue = new Color(0.55f, 0.55f, 0.65f);
                }),
            },
            new UnitSpec
            {
                Key = "field_medic", Tower = "MatabeleAnt", Source = "Enemy_MedicMite", Cost = 80, Health = 35, Speed = 1.4f, Damage = 2,
                Extra = root => Set(root.GetComponent<EnemyHealAura>(), so =>
                {
                    so.FindProperty("_radius").floatValue = 2f;
                    // Five a second in the unit table; the ants it heals carry ten times the table's health (SiegeTuning).
                    so.FindProperty("_healAmount").floatValue = 25f;
                    so.FindProperty("_interval").floatValue = 1f;
                }),
            },
        };

        [MenuItem("Tools/Hold the Hill/Beta/Build Siege")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(SiegeBuilder)))
            {
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(SiegeBuilder)))
            {
                return;
            }

            Build();
        }

        internal static void Build()
        {
            ImportArt();
            AddMoonHill();
            SiegeRoster roster = BuildUnits();
            // Counted now: opening the battle scene lets loose assets go.
            int cards = roster != null ? roster.Units.Count : 0;
            WireFieldScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"[SiegeBuilder] done: {cards} unit cards, Moon Hill in the hill art, director in {FieldScenePath}.");
        }

        // ---- Art ------------------------------------------------------------------------------

        private static void ImportArt()
        {
            AlphaCoreLoopBuilder.EnsureFolder(ArtFolder);
            foreach (string name in new[] { "muster_card", "muster_slot", "siege_class_glyph", "btn_charge" })
            {
                BetaArtBuilder.ImportExtra("content", ArtFolder, name, 100f);
            }

            // World art, drawn at the battle's 64 px per unit like every hill.
            BetaArtBuilder.ImportExtra("content", ArtFolder, "hill_moon_thread", 64f);
            // The Moon Colony hill in the kingdom-hill layout (build, idle, damaged, critical, ruined).
            BetaArtBuilder.ImportExtra("hills", BetaArtBuilder.HillArtFolder, "moon_hill", 64f);

            // The siege's own walking ants: each carries what it does, with a band in the kingdom's colour.
            foreach (UnitSpec spec in Units())
            {
                BetaArtBuilder.ImportExtra("fixes", ArtFolder, Walker(spec), 64f);
                BetaArtBuilder.ImportExtra("fixes", ArtFolder, Walker(spec) + "_Tint", 64f);
                // F5 (12-08): the 48 px walkers (1 px legs, the whole body in the band colour) and F7's
                // outlined copy of each; the 64 px set stays as the fallback.
                foreach (string size in new[] { "_48", "_Tint_48", "_48_Outline" })
                {
                    BetaArtBuilder.ImportExtra("fixes", ArtFolder, Walker(spec) + size, 64f);
                }
            }

            // F5 (12-08): one collar per kingdom hill, fitted to its silhouette (same tags as the Moon's).
            foreach (string kingdom in CollarKingdoms())
            {
                BetaArtBuilder.ImportExtra("hills", BetaArtBuilder.HillArtFolder, kingdom + "_hill_thread", 64f);
            }
        }

        private static IEnumerable<string> CollarKingdoms()
        {
            foreach (string kingdom in BetaArtBuilder.HillKingdoms)
            {
                yield return kingdom;
            }

            yield return MoonId;
        }

        // The walker sheet to draw: F7's outlined 48 px one, else the 48 px one, else the 64 px set.
        private static string WalkerSheet(UnitSpec spec, out string tintSheet)
        {
            string name = Walker(spec);
            foreach (string size in new[] { "_48_Outline", "_48" })
            {
                if (File.Exists(Art(name + size)))
                {
                    tintSheet = Art(name + "_Tint_48");
                    return Art(name + size);
                }
            }

            tintSheet = Art(name + "_Tint");
            return Art(name);
        }

        // "crazy_swarm" -> "SiegeWalker_CrazySwarm".
        private static string Walker(UnitSpec spec)
        {
            var name = new System.Text.StringBuilder("SiegeWalker_");
            foreach (string word in spec.Key.Split('_'))
            {
                name.Append(char.ToUpperInvariant(word[0])).Append(word.Substring(1));
            }

            return name.ToString();
        }

        private static Sprite[] Join(params Sprite[][] rows)
        {
            var all = new List<Sprite>();
            foreach (Sprite[] row in rows)
            {
                all.AddRange(row);
            }

            return all.ToArray();
        }

        private static string Art(string name) => $"{ArtFolder}/{name}.png";

        private static Sprite One(string path, string tag)
        {
            Sprite[] frames = BetaArtBuilder.Frames(path, tag);
            if (frames.Length == 0)
            {
                Debug.LogError($"[SiegeBuilder] {path} has no \"{tag}\" frame.");
                return null;
            }

            return frames[0];
        }

        // The art builder rewrites the hill list each run; the Moon Hill is put back after it.
        private static void AddMoonHill()
        {
            var art = AssetDatabase.LoadAssetAtPath<HillArt>(BetaArtBuilder.HillArtAssetPath);
            if (art == null)
            {
                Debug.LogError("[SiegeBuilder] no hill art asset; run the Beta art builder first.");
                return;
            }

            string sheet = $"{BetaArtBuilder.HillArtFolder}/moon_hill.png";
            art.Hills.RemoveAll(hill => hill != null && hill.KingdomId == MoonId);
            art.Hills.Add(BetaArtBuilder.HillFrom(sheet, MoonId));
            EditorUtility.SetDirty(art);
        }

        // ---- Units ----------------------------------------------------------------------------

        private static SiegeRoster BuildUnits()
        {
            AlphaCoreLoopBuilder.EnsureFolder(PrefabFolder);
            AlphaCoreLoopBuilder.EnsureFolder(DataFolder);
            var kingdoms = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (kingdoms == null)
            {
                Debug.LogError("[SiegeBuilder] no kingdom roster; the ants would have no art.");
            }

            var units = new List<SiegeUnitData>();
            UnitSpec[] specs = Units();
            for (int i = 0; i < specs.Length; i++)
            {
                UnitSpec spec = specs[i];
                var tower = AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/{spec.Tower}.asset");
                string prefabPath = $"{PrefabFolder}/Siege_{spec.Tower}.prefab";
                string source = $"{EnemyPrefabFolder}/{spec.Source}.prefab";
                if (tower == null || AssetDatabase.LoadAssetAtPath<GameObject>(source) == null)
                {
                    Debug.LogError($"[SiegeBuilder] {spec.Key}: {spec.Tower} or {source} is missing.");
                    continue;
                }

                // A copy, made once and edited in place after that, so its ids (and the roster's link) stay put.
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                {
                    AssetDatabase.CopyAsset(source, prefabPath);
                    AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
                }

                KingdomTowerArt.Entry plain = kingdoms != null ? PlainEntry(kingdoms, tower) : null;
                GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    WireAnt(contents, spec, tower, kingdoms, plain);
                    PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }

                string dataPath = $"{DataFolder}/SiegeUnit_{spec.Tower}.asset";
                var data = AssetDatabase.LoadAssetAtPath<SiegeUnitData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<SiegeUnitData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }

                data.DisplayName = SiegeStrings.UnitNames[i];
                data.Description = SiegeStrings.UnitDescriptions[i];
                data.Cost = spec.Cost;
                data.Ants = spec.Ants;
                data.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<BasicEnemy>();
                data.Class = tower;
                data.Card = One(Art("muster_card"), spec.Key);
                data.Glyph = One(Art("siege_class_glyph"), spec.Key);
                EditorUtility.SetDirty(data);
                units.Add(data);
            }

            var roster = AssetDatabase.LoadAssetAtPath<SiegeRoster>(RosterPath);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<SiegeRoster>();
                AssetDatabase.CreateAsset(roster, RosterPath);
            }

            roster.SetUnitsForBuilder(units);
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            return roster;
        }

        private static KingdomTowerArt.Entry PlainEntry(KingdomRoster kingdoms, TowerData tower)
        {
            return kingdoms.PlainTowerArt != null ? kingdoms.PlainTowerArt.Find(tower) : null;
        }

        private static void WireAnt(GameObject root, UnitSpec spec, TowerData tower, KingdomRoster kingdoms, KingdomTowerArt.Entry plain)
        {
            root.name = $"Siege_{spec.Tower}";
            Set(root.GetComponent<BasicEnemy>(), so =>
            {
                so.FindProperty("_maxHealth").doubleValue = spec.Health;
                so.FindProperty("_damage").intValue = spec.Damage;
                so.FindProperty("_moveSpeed").floatValue = spec.Speed;
            });

            // The player's own ants pay nothing for dying.
            foreach (Bounty bounty in root.GetComponents<Bounty>())
            {
                Object.DestroyImmediate(bounty);
            }

            Transform bodyTransform = root.transform.Find("Body");
            SpriteRenderer body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : null;
            SpriteFlipbook walk = bodyTransform != null ? bodyTransform.GetComponent<SpriteFlipbook>() : null;
            if (body == null || walk == null)
            {
                Debug.LogError($"[SiegeBuilder] {root.name}: the copied prefab has no dressed Body; run the Beta art builder first.");
                return;
            }

            // The siege walker of this unit: it carries what it does (a torch, a sap drop, a shield), which
            // a tower's idle loop walking down the road never showed. Without the art, the plain brown set.
            string walker = WalkerSheet(spec, out string tintSheet);
            Sprite[] walkerWalk = File.Exists(walker) ? BetaArtBuilder.Frames(walker, "Walk") : Array.Empty<Sprite>();
            bool drawn = walkerWalk.Length > 0;
            Sprite[] frames = drawn ? walkerWalk : plain != null && plain.Idle != null ? plain.Idle : Array.Empty<Sprite>();
            if (frames.Length > 0)
            {
                body.sprite = frames[0];
            }

            body.color = Color.white;
            float rootScale = Mathf.Max(0.0001f, Mathf.Abs(root.transform.lossyScale.x));
            bodyTransform.localScale = Vector3.one * (AntScale / rootScale);
            Set(walk, so =>
            {
                SetSprites(so.FindProperty("_frames"), frames);
                so.FindProperty("_frameSeconds").floatValue = drawn ? BetaArtBuilder.Seconds(walker, "Walk") : 0.1f;
            });

            // The walker's own hurt and death rows (the bug's are not this ant's; with no walker art it
            // flashes and fades by the fallback).
            Sprite[] hurtFrames = drawn ? BetaArtBuilder.Frames(walker, "Hurt") : Array.Empty<Sprite>();
            Sprite[] deathFrames = drawn ? BetaArtBuilder.Frames(walker, "Death") : Array.Empty<Sprite>();
            var hurt = root.GetComponent<EnemyHurtAndDeath>();
            if (hurt != null)
            {
                Set(hurt, so =>
                {
                    SetSprites(so.FindProperty("_hurtFrames"), hurtFrames);
                    SetSprites(so.FindProperty("_deathFrames"), deathFrames);
                    if (drawn)
                    {
                        so.FindProperty("_hurtFrameSeconds").floatValue = BetaArtBuilder.Seconds(walker, "Hurt");
                        so.FindProperty("_deathFrameSeconds").floatValue = BetaArtBuilder.Seconds(walker, "Death");
                    }
                });
            }

            // The band layer: the same frames with only the band drawn, in white, coloured at run time.
            Transform tintTransform = bodyTransform.Find("Kingdom Band");
            // Earlier runs looked for the band under the root and so added one more on every run: keep one.
            for (int i = bodyTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = bodyTransform.GetChild(i);
                if (child.name == "Kingdom Band" && child != tintTransform)
                {
                    Object.DestroyImmediate(child.gameObject, true);
                }
            }

            SpriteRenderer tint = null;
            if (drawn && File.Exists(tintSheet))
            {
                if (tintTransform == null)
                {
                    tintTransform = new GameObject("Kingdom Band").transform;
                    tintTransform.SetParent(bodyTransform, false);
                    tintTransform.gameObject.AddComponent<SpriteRenderer>();
                }

                tintTransform.SetParent(bodyTransform, false);
                tintTransform.localPosition = Vector3.zero;
                tintTransform.localRotation = Quaternion.identity;
                tintTransform.localScale = Vector3.one;
                tint = tintTransform.GetComponent<SpriteRenderer>();
                tint.sprite = BetaArtBuilder.Frames(tintSheet, "Walk")[0];
                tint.sharedMaterial = body.sharedMaterial;
                tint.sortingLayerID = body.sortingLayerID;
                tint.sortingOrder = body.sortingOrder + 1;
            }

            var states = root.GetComponent<EnemySpriteStates>();
            if (states != null)
            {
                Set(states, so =>
                {
                    SerializedProperty list = so.FindProperty("_states");
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        SetSprites(list.GetArrayElementAtIndex(i).FindPropertyRelative("Frames"), Array.Empty<Sprite>());
                    }
                });
            }

            // The kingdom tower sheets face east, like the creature sheets.
            Set(Ensure<FaceTravel>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = bodyTransform;
                so.FindProperty("_artFacingDegrees").floatValue = 0f;
            });

            Set(Ensure<SiegeAnt>(root), so =>
            {
                so.FindProperty("_roster").objectReferenceValue = kingdoms;
                so.FindProperty("_class").objectReferenceValue = tower;
                so.FindProperty("_walk").objectReferenceValue = walk;
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_tint").objectReferenceValue = tint;
                SetSprites(so.FindProperty("_walkerFrames"), drawn ? Join(walkerWalk, hurtFrames, deathFrames) : Array.Empty<Sprite>());
                SetSprites(so.FindProperty("_tintFrames"), tint != null
                    ? Join(BetaArtBuilder.Frames(tintSheet, "Walk"), BetaArtBuilder.Frames(tintSheet, "Hurt"), BetaArtBuilder.Frames(tintSheet, "Death"))
                    : Array.Empty<Sprite>());
            });

            spec.Extra?.Invoke(root);
        }

        // ---- The battle scene -----------------------------------------------------------------

        private static void WireFieldScene()
        {
            if (!File.Exists(FieldScenePath))
            {
                Debug.LogError($"[SiegeBuilder] {FieldScenePath} is missing; run the battlefield builder first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(FieldScenePath, OpenSceneMode.Single);
            // Loaded after the scene: opening a scene lets loose assets go.
            var roster = AssetDatabase.LoadAssetAtPath<SiegeRoster>(RosterPath);
            var kingdoms = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            var hillArt = AssetDatabase.LoadAssetAtPath<HillArt>(BetaArtBuilder.HillArtAssetPath);

            LevelRun run = B.FindInScene<LevelRun>(scene);
            Queen queen = B.FindInScene<Queen>(scene);
            EnemySpawner spawner = B.FindInScene<EnemySpawner>(scene);
            EnemyPath path = B.FindInScene<EnemyPath>(scene);
            TowerPlacer placer = B.FindInScene<TowerPlacer>(scene);
            HoneydewWallet wallet = B.FindInScene<HoneydewWallet>(scene);
            FriendlyHillView hillView = B.FindInScene<FriendlyHillView>(scene);
            EnemyHillView campView = B.FindInScene<EnemyHillView>(scene);
            if (run == null || queen == null || spawner == null || placer == null || wallet == null)
            {
                Debug.LogError($"[SiegeBuilder] {FieldScenePath} is missing its run, Queen, spawner, placer or wallet; scene left as it is.");
                return;
            }

            GameObject host = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == DirectorName)
                {
                    host = root;
                }
            }

            if (host == null)
            {
                host = new GameObject(DirectorName);
                SceneManager.MoveGameObjectToScene(host, scene);
            }

            Transform threadTransform = host.transform.Find(ThreadName);
            if (threadTransform == null)
            {
                threadTransform = new GameObject(ThreadName).transform;
                threadTransform.SetParent(host.transform, false);
            }

            string threadSheet = Art("hill_moon_thread");
            SpriteRenderer threadRenderer = Ensure<SpriteRenderer>(threadTransform.gameObject);
            threadRenderer.sprite = One(threadSheet, "intact");
            threadRenderer.sortingOrder = BetaArtBuilder.HillSortingOrder + 1;
            threadRenderer.enabled = false;
            var thread = Ensure<SiegeThreadView>(threadTransform.gameObject);
            Set(thread, so =>
            {
                so.FindProperty("_renderer").objectReferenceValue = threadRenderer;
                SetSprites(so.FindProperty("_intact"), BetaArtBuilder.Frames(threadSheet, "intact"));
                SetSprites(so.FindProperty("_fraying"), BetaArtBuilder.Frames(threadSheet, "fraying"));
                SetSprites(so.FindProperty("_cut"), BetaArtBuilder.Frames(threadSheet, "cut"));
                SerializedProperty collars = so.FindProperty("_collars");
                collars.arraySize = 0;
                foreach (string kingdom in CollarKingdoms())
                {
                    string sheet = $"{BetaArtBuilder.HillArtFolder}/{kingdom}_hill_thread.png";
                    Sprite[] intact = File.Exists(sheet) ? BetaArtBuilder.Frames(sheet, "intact") : Array.Empty<Sprite>();
                    if (intact.Length == 0)
                    {
                        continue;
                    }

                    collars.arraySize++;
                    SerializedProperty collar = collars.GetArrayElementAtIndex(collars.arraySize - 1);
                    collar.FindPropertyRelative("KingdomId").stringValue = kingdom;
                    SetSprites(collar.FindPropertyRelative("Intact"), intact);
                    SetSprites(collar.FindPropertyRelative("Fraying"), BetaArtBuilder.Frames(sheet, "fraying"));
                    SetSprites(collar.FindPropertyRelative("Cut"), BetaArtBuilder.Frames(sheet, "cut"));
                }
                so.FindProperty("_intactFrameSeconds").floatValue = BetaArtBuilder.Seconds(threadSheet, "intact");
                so.FindProperty("_frayingFrameSeconds").floatValue = BetaArtBuilder.Seconds(threadSheet, "fraying");
                so.FindProperty("_cutFrameSeconds").floatValue = BetaArtBuilder.Seconds(threadSheet, "cut");
            });

            var off = new List<Object>();
            AddIfFound(off, B.FindInScene<HazardScheduler>(scene));
            AddIfFound(off, B.FindInScene<LevelPowerUps>(scene));
            AddIfFound(off, B.FindInScene<LevelHoneydewDrops>(scene));

            Set(Ensure<SiegeDirector>(host), so =>
            {
                so.FindProperty("_run").objectReferenceValue = run;
                so.FindProperty("_hill").objectReferenceValue = queen;
                so.FindProperty("_spawner").objectReferenceValue = spawner;
                so.FindProperty("_path").objectReferenceValue = path;
                so.FindProperty("_placer").objectReferenceValue = placer;
                so.FindProperty("_wallet").objectReferenceValue = wallet;
                so.FindProperty("_hillView").objectReferenceValue = hillView;
                so.FindProperty("_campView").objectReferenceValue = campView;
                so.FindProperty("_camp").objectReferenceValue = campView != null ? campView.GetComponent<SpriteRenderer>() : null;
                so.FindProperty("_thread").objectReferenceValue = thread;
                so.FindProperty("_roster").objectReferenceValue = roster;
                // The scene keeps the numbers the code declares, so a balance change in SiegeTuning
                // reaches the game on the next build instead of an old copy staying in the scene.
                so.FindProperty("_tuning").boxedValue = new SiegeTuning();
                so.FindProperty("_kingdoms").objectReferenceValue = kingdoms;
                so.FindProperty("_hillArt").objectReferenceValue = hillArt;
                SerializedProperty list = so.FindProperty("_offInSiege");
                list.arraySize = off.Count;
                for (int i = 0; i < off.Count; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = off[i];
                }
            });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddIfFound(List<Object> list, Object found)
        {
            if (found != null)
            {
                list.Add(found);
            }
        }

        // ---- HUD (called by HudLayoutBuilder, which has the UI scene open) ---------------------

        private const string HudName = "Siege HUD";
        private const string MusterBarName = "Siege Muster Bar";
        private const string ChargeName = "Siege Charge Button";
        private const string BannerName = "Siege Banner";
        private const string TopTagName = "Siege Top Tag";
        private const string StatsBlockName = "Siege Stats";
        private const string QueueBlockName = "Siege Muster Queue";
        private const string HintBlockName = "Siege Hint";

        private const float CardWidth = 156f;
        private const float CardGap = 8f;
        private const float CardArtScale = 2f;
        private const int QueueSlots = 12;
        private const int QueueColumns = 3;

        /// <summary>
        /// Makes the siege's HUD pieces and puts them in the frame: the muster bar where the tower shop
        /// is, the stats, the muster queue and the hint in the left rail, Charge where Next Wave is,
        /// the "Siege" tag where the wave count is, and the banner at the top of the map window. All of
        /// them are off until a siege starts (<see cref="SiegeHud"/>).
        /// </summary>
        internal static void LayOutHud(Scene ui, Transform hud, int layer)
        {
            foreach (string name in new[] { HudName, MusterBarName, ChargeName, BannerName, TopTagName })
            {
                for (Transform old = hud.Find(name); old != null; old = hud.Find(name))
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            Transform leftRail = hud.Find(HudLayoutBuilder.LeftRailName);
            Transform rightRail = hud.Find(HudLayoutBuilder.RightRailName);
            if (leftRail == null || rightRail == null)
            {
                Debug.LogError("[SiegeBuilder] the HUD has no rails; the siege HUD was not made.");
                return;
            }

            // After the frame (bars, rails, edge), under everything that is drawn over the frame.
            int index = Mathf.Max(leftRail.GetSiblingIndex(), rightRail.GetSiblingIndex()) + 1;
            Transform edge = hud.Find(HudLayoutBuilder.InnerEdgeName);
            if (edge != null)
            {
                index = Mathf.Max(index, edge.GetSiblingIndex() + 1);
            }

            var roster = AssetDatabase.LoadAssetAtPath<SiegeRoster>(RosterPath);
            int unitCount = roster != null ? roster.Units.Count : 8;

            // -- Muster bar: the shop's own place in the bottom bar.
            var barObject = new GameObject(MusterBarName, typeof(RectTransform)) { layer = layer };
            barObject.transform.SetParent(hud, false);
            barObject.transform.SetSiblingIndex(index++);
            var bar = (RectTransform)barObject.transform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(HudLayoutBuilder.ShopLeft, HudLayoutBuilder.ShopInset);
            bar.offsetMax = new Vector2(-HudLayoutBuilder.ShopRight, HudLayoutBuilder.BottomBarHeight - HudLayoutBuilder.ShopInset);
            float cardHeight = HudLayoutBuilder.BottomBarHeight - 2f * HudLayoutBuilder.ShopInset;

            var cards = new Object[unitCount];
            for (int i = 0; i < unitCount; i++)
            {
                SiegeUnitData unit = roster != null ? roster.Units[i] : null;
                cards[i] = MakeCard(bar, i, unit, cardHeight, layer);
            }

            // -- Left rail: hill, time and brood; the muster queue; the hint.
            float top = HudLayoutBuilder.RailPad + 84f + 8f; // under the objective block
            Image stats = HudLayoutBuilder.Block(leftRail, StatsBlockName, top, StatsBlockHeight, layer);
            // I-D (12-08): the hill row names its frame. With no tag it took the sheet's "first" sprite, and the order
            // LoadAllAssetsAtPath gives is not fixed: one rerun gave it "boss", the same face as the towers row.
            TextMeshProUGUI hillText = StatRow(stats.transform, 0, "icon_objective", SiegeStrings.HillLabel, layer, "hold");
            TextMeshProUGUI timeText = StatRow(stats.transform, 1, "icon_hud_timer", SiegeStrings.TimeLabel, layer);
            TextMeshProUGUI broodText = StatRow(stats.transform, 2, "icon_hud_brood", SiegeStrings.BroodLabel, layer);

            top += StatsBlockHeight + 8f;
            const float slotWidth = 56f;
            const float slotHeight = 72f;
            const float slotGap = 4f;
            int rows = Mathf.CeilToInt(QueueSlots / (float)QueueColumns);
            float queueHeight = 38f + rows * (slotHeight + slotGap) + 2f;
            Image queue = HudLayoutBuilder.Block(leftRail, QueueBlockName, top, queueHeight, layer);
            TextMeshProUGUI queueTitle = HudLayoutBuilder.RailText(queue.transform, "Title",
                string.Format(SiegeStrings.QueueCountFormat, 0, QueueSlots), 22f, TextAlignmentOptions.Center, layer);
            B.Anchor(queueTitle.rectTransform, new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(HudLayoutBuilder.RailInner - 12f, 28f));
            queueTitle.textWrappingMode = TextWrappingModes.NoWrap;

            Sprite slotEmpty = One(Art("muster_slot"), "empty");
            var slots = new Object[QueueSlots];
            float gridLeft = (HudLayoutBuilder.RailInner - (QueueColumns * slotWidth + (QueueColumns - 1) * slotGap)) / 2f;
            for (int i = 0; i < QueueSlots; i++)
            {
                Image slot = B.MakeImage(queue.transform, $"Slot {i + 1}", Color.white, layer);
                slot.sprite = slotEmpty;
                slot.raycastTarget = true;
                B.Anchor(slot.rectTransform, new Vector2(0f, 1f),
                    new Vector2(gridLeft + (i % QueueColumns) * (slotWidth + slotGap), -(38f + (i / QueueColumns) * (slotHeight + slotGap))),
                    new Vector2(slotWidth, slotHeight));
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot;
                button.transition = Selectable.Transition.ColorTint;
                ColorBlock colours = button.colors;
                colours.disabledColor = Color.white; // an empty slot is not dimmed, it is just empty
                colours.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
                button.colors = colours;
                button.interactable = false;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                slots[i] = button;
            }

            top += queueHeight + 8f;
            float hintHeight = Mathf.Max(96f, 760f - top - HudLayoutBuilder.RailPad);
            Image hintBlock = HudLayoutBuilder.Block(leftRail, HintBlockName, top, hintHeight, layer);
            TextMeshProUGUI hint = HudLayoutBuilder.RailText(hintBlock.transform, "Line", SiegeStrings.QueueHint, HudLayoutBuilder.MinReadable, TextAlignmentOptions.TopLeft, layer);
            B.Stretch(hint.rectTransform, new Vector2(8f, 6f));
            hint.richText = true;
            hint.overflowMode = TextOverflowModes.Truncate;
            HudLayoutBuilder.Shrinks(hint, HudLayoutBuilder.MinReadable, HudLayoutBuilder.MinReadable);

            // -- Right rail (P1a-4): the Colony list is put away in a siege and its place stood empty. Your ants on
            // the road and their towers still standing, as two rows like the left rail's stats. The rails are made
            // anew before this runs, so there is no old block to take away.
            Image road = HudLayoutBuilder.Block(rightRail, RoadBlockName, HudLayoutBuilder.RailPad, RoadBlockHeight, layer);
            TextMeshProUGUI roadText = StatRow(road.transform, 0, "icon_hud_wave", SiegeStrings.RoadLabel, layer);
            TextMeshProUGUI towersText = StatRow(road.transform, 1, "icon_objective", SiegeStrings.TowersLabel, layer, "boss");

            // -- Charge: Next Wave's place at the right rail's foot, the button art at its own size.
            string chargeSheet = Art("btn_charge");
            Image chargeImage = B.MakeImage(hud, ChargeName, Color.white, layer);
            chargeImage.transform.SetSiblingIndex(index++);
            chargeImage.sprite = One(chargeSheet, "normal");
            B.Anchor(chargeImage.rectTransform, new Vector2(1f, 0f),
                new Vector2(-HudLayoutBuilder.RailPad, HudLayoutBuilder.BottomBarHeight + HudLayoutBuilder.RailPad),
                new Vector2(HudLayoutBuilder.RailInner, HudLayoutBuilder.NextWaveHeight));
            var charge = chargeImage.gameObject.AddComponent<Button>();
            charge.targetGraphic = chargeImage;
            charge.transition = Selectable.Transition.SpriteSwap;
            charge.spriteState = new SpriteState
            {
                highlightedSprite = One(chargeSheet, "hover"),
                selectedSprite = One(chargeSheet, "normal"),
                pressedSprite = One(chargeSheet, "pressed"),
                disabledSprite = One(chargeSheet, "disabled"),
            };
            var chargeNav = charge.navigation;
            chargeNav.mode = Navigation.Mode.None;
            charge.navigation = chargeNav;
            // F6 (12-08): the kit's own Charge looks; with no kit the button keeps btn_charge above.
            KitDressing.Button(charge, KitSlot.ChargeNormal, KitSlot.ChargeHover, KitSlot.ChargePressed, KitSlot.ChargeDisabled);
            // P1a-4: laid out as Next Wave's is, the word in the button and "Space" under it (it sat at the foot
            // beside "Space", under an empty face); the words take the disabled piece's grey while it can't charge.
            TextMeshProUGUI chargeLabel = B.MakeText(chargeImage.transform, "Label", SiegeStrings.Charge, 26, TextAlignmentOptions.Center, layer);
            chargeLabel.color = HudLayoutBuilder.PlateTextColor;
            KitDressing.Text(chargeLabel, KitText.Role.Small, KitSlot.ChargeNormal);
            // SM (12-09): the key tag inside the drawn piece, not in the empty strip under it.
            HudLayoutBuilder.KeyHint(charge, SiegeStrings.ChargeKey, layer, KitSlot.ChargeNormal, HudLayoutBuilder.KeyTagInsidePiece);
            HudLayoutBuilder.RailLabels(charge, KitSlot.ChargeNormal, KitSlot.ChargeDisabled);

            // -- Top bar: "Siege 2:41" where the wave count is.
            WaveLabel waveLabel = B.FindInScene<WaveLabel>(ui);
            TextMeshProUGUI topTag = B.MakeText(hud, TopTagName, SiegeStrings.TopBarTag, Mathf.RoundToInt(HudLayoutBuilder.TopTextSize), TextAlignmentOptions.MidlineLeft, layer);
            if (waveLabel != null)
            {
                topTag.transform.SetParent(waveLabel.transform.parent, false);
                var from = (RectTransform)waveLabel.transform;
                topTag.rectTransform.anchorMin = from.anchorMin;
                topTag.rectTransform.anchorMax = from.anchorMax;
                topTag.rectTransform.pivot = from.pivot;
                topTag.rectTransform.anchoredPosition = from.anchoredPosition;
                topTag.rectTransform.sizeDelta = from.sizeDelta;
                topTag.transform.SetSiblingIndex(from.GetSiblingIndex() + 1);
                if (waveLabel.TryGetComponent(out TMP_Text waveText))
                {
                    topTag.font = waveText.font;
                    topTag.fontSharedMaterial = waveText.fontSharedMaterial;
                    topTag.color = waveText.color;
                    topTag.fontSize = waveText.fontSize;
                }
            }
            else
            {
                topTag.transform.SetSiblingIndex(index++);
                B.Anchor(topTag.rectTransform, new Vector2(0f, 1f), new Vector2(884f, -(HudLayoutBuilder.TopBarHeight - 64f) / 2f), new Vector2(280f, 64f));
            }

            topTag.textWrappingMode = TextWrappingModes.NoWrap;

            // -- Banner: top of the map window. It says the one thing a siege must say.
            Image banner = B.MakeImage(hud, BannerName, new Color(0.06f, 0.08f, 0.07f, 0.92f), layer);
            banner.transform.SetSiblingIndex(index++);
            banner.raycastTarget = false;
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -(HudLayoutBuilder.TopBarHeight + 16f));
            banner.rectTransform.sizeDelta = new Vector2(980f, 116f);
            TextMeshProUGUI bannerTitle = B.MakeText(banner.transform, "Title", SiegeStrings.Banner, 52, TextAlignmentOptions.Center, layer);
            bannerTitle.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            bannerTitle.rectTransform.anchorMax = Vector2.one;
            bannerTitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            bannerTitle.rectTransform.offsetMax = new Vector2(-16f, -6f);
            bannerTitle.color = new Color(0.97f, 0.97f, 0.95f, 1f);
            bannerTitle.textWrappingMode = TextWrappingModes.NoWrap;
            HudLayoutBuilder.Shrinks(bannerTitle, 30f, 52f);
            KitDressing.Text(bannerTitle, KitText.Role.Small, KitSlot.Well);
            bannerTitle.color = new Color(0.97f, 0.97f, 0.95f, 1f);
            TextMeshProUGUI bannerSub = B.MakeText(banner.transform, "Sub", SiegeStrings.BannerSub, 28, TextAlignmentOptions.Center, layer);
            bannerSub.rectTransform.anchorMin = Vector2.zero;
            bannerSub.rectTransform.anchorMax = new Vector2(1f, 0.42f);
            bannerSub.rectTransform.offsetMin = new Vector2(16f, 6f);
            bannerSub.rectTransform.offsetMax = new Vector2(-16f, 0f);
            bannerSub.textWrappingMode = TextWrappingModes.NoWrap;
            HudLayoutBuilder.Shrinks(bannerSub, 18f, 28f);
            KitDressing.Text(bannerSub, KitText.Role.Small, KitSlot.Well);
            bannerSub.color = HudLayoutBuilder.PlateTextColor;

            // -- The component that swaps the frame's pieces when a siege starts.
            var hudObject = new GameObject(HudName, typeof(RectTransform)) { layer = layer };
            hudObject.transform.SetParent(hud, false);
            hudObject.transform.SetSiblingIndex(index);
            var siegeHud = hudObject.AddComponent<SiegeHud>();

            var hidden = new List<Object>();
            TowerShopManager shop = B.FindInScene<TowerShopManager>(ui);
            AddObject(hidden, shop != null ? shop.gameObject : null);
            AddObject(hidden, Child(leftRail, HudLayoutBuilder.TrackerBlockName));
            AddObject(hidden, Child(leftRail, HudLayoutBuilder.ForecastBlockName));
            AddObject(hidden, Child(leftRail, HudLayoutBuilder.TriangleBlockName));
            AddObject(hidden, Child(rightRail, HudLayoutBuilder.BuffsBlockName));
            AddObject(hidden, Child(rightRail, "Burrow All Button"));
            NextWaveButton next = B.FindInScene<NextWaveButton>(ui);
            AddObject(hidden, next != null ? next.gameObject : null);
            PowerUpSlotPanel slotPanel = B.FindInScene<PowerUpSlotPanel>(ui);
            AddObject(hidden, slotPanel != null ? slotPanel.gameObject : null);
            AddObject(hidden, waveLabel != null ? waveLabel.gameObject : null);

            QueenHealthBar health = B.FindInScene<QueenHealthBar>(ui);
            TMP_Text hillBarLabel = health != null && health.transform.Find("Label") is Transform label ? label.GetComponent<TMP_Text>() : null;

            var so = new SerializedObject(siegeHud);
            SetObjects(so.FindProperty("_hidden"), hidden.ToArray());
            SetObjects(so.FindProperty("_shown"), new Object[]
            {
                barObject, stats.gameObject, queue.gameObject, hintBlock.gameObject, road.gameObject, chargeImage.gameObject, topTag.gameObject,
            });
            so.FindProperty("_roadText").objectReferenceValue = roadText;
            so.FindProperty("_towersText").objectReferenceValue = towersText;
            so.FindProperty("_hillBarLabel").objectReferenceValue = hillBarLabel;
            so.FindProperty("_topTag").objectReferenceValue = topTag;
            SetObjects(so.FindProperty("_cards"), cards);
            so.FindProperty("_timeText").objectReferenceValue = timeText;
            so.FindProperty("_broodText").objectReferenceValue = broodText;
            so.FindProperty("_hillText").objectReferenceValue = hillText;
            so.FindProperty("_queueTitle").objectReferenceValue = queueTitle;
            SetObjects(so.FindProperty("_queueSlots"), slots);
            so.FindProperty("_slotEmpty").objectReferenceValue = slotEmpty;
            so.FindProperty("_hint").objectReferenceValue = hint;
            so.FindProperty("_charge").objectReferenceValue = charge;
            so.FindProperty("_banner").objectReferenceValue = banner.gameObject;
            so.FindProperty("_bannerTitle").objectReferenceValue = bannerTitle;
            so.FindProperty("_bannerSub").objectReferenceValue = bannerSub;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Off until a siege starts, so a defence fight never shows them for a frame.
            foreach (GameObject piece in new[] { barObject, stats.gameObject, queue.gameObject, hintBlock.gameObject, road.gameObject, chargeImage.gameObject, topTag.gameObject, banner.gameObject })
            {
                piece.SetActive(false);
            }
        }

        private static MusterCardUI MakeCard(RectTransform bar, int index, SiegeUnitData unit, float height, int layer)
        {
            Image plate = B.MakeImage(bar, $"Muster Card {index + 1}", HudLayoutBuilder.BlockColor, layer);
            B.Anchor(plate.rectTransform, new Vector2(0f, 0f), new Vector2(index * (CardWidth + CardGap), 0f), new Vector2(CardWidth, height));
            KitDressing.Image(plate, KitSlot.Well, animate: false);
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            ColorBlock colours = button.colors;
            colours.highlightedColor = new Color(1f, 0.95f, 0.75f, 1f);
            colours.pressedColor = new Color(0.8f, 0.8f, 0.7f, 1f);
            colours.disabledColor = Color.white; // the wash says "not now"; the plate stays readable
            button.colors = colours;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            // The card picture at twice its pixels: 112 x 144, its cost strip along the bottom.
            float artWidth = 56f * CardArtScale;
            float artHeight = 72f * CardArtScale;
            Image art = B.MakeImage(plate.transform, "Art", Color.white, layer);
            art.sprite = unit != null ? unit.Card : null;
            art.raycastTarget = false;
            B.Anchor(art.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(artWidth, artHeight));

            // The strip is 48 x 14 at (4, 54) of the 56 x 72 card.
            TextMeshProUGUI cost = B.MakeText(art.transform, "Cost", unit != null ? unit.Cost.ToString() : "0", 24, TextAlignmentOptions.Center, layer);
            B.Anchor(cost.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -54f * CardArtScale), new Vector2(48f * CardArtScale, 14f * CardArtScale));
            cost.color = new Color(0.97f, 0.97f, 0.95f, 1f);
            cost.textWrappingMode = TextWrappingModes.NoWrap;
            KitDressing.Text(cost, KitText.Role.Small, KitSlot.Well);
            cost.color = new Color(0.97f, 0.97f, 0.95f, 1f);

            TextMeshProUGUI key = B.MakeText(plate.transform, "Key", (index + 1).ToString(), (int)HudLayoutBuilder.MinReadable, TextAlignmentOptions.Center, layer);
            B.Anchor(key.rectTransform, new Vector2(0f, 1f), new Vector2(2f, -2f), new Vector2(20f, 22f));
            key.color = HudLayoutBuilder.PlateTextColor;
            KitDressing.Text(key, KitText.Role.Small, KitSlot.Well);

            TextMeshProUGUI name = B.MakeText(plate.transform, "Name", unit != null ? unit.DisplayName : string.Empty, 20, TextAlignmentOptions.Center, layer);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.pivot = new Vector2(0.5f, 0f);
            name.rectTransform.offsetMin = new Vector2(4f, 2f);
            name.rectTransform.offsetMax = new Vector2(-4f, height - 4f - artHeight - 2f);
            name.color = HudLayoutBuilder.PlateTextColor;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            HudLayoutBuilder.Shrinks(name, 14f, 22f);
            KitDressing.Text(name, KitText.Role.Small, KitSlot.Well);

            Image wash = B.MakeImage(plate.transform, "Wash", new Color(0f, 0f, 0f, 0.55f), layer);
            B.Stretch(wash.rectTransform, Vector2.zero);
            wash.raycastTarget = false;
            wash.enabled = false;

            var card = plate.gameObject.AddComponent<MusterCardUI>();
            var so = new SerializedObject(card);
            so.FindProperty("_art").objectReferenceValue = art;
            so.FindProperty("_cost").objectReferenceValue = cost;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_key").objectReferenceValue = key;
            so.FindProperty("_wash").objectReferenceValue = wash;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        // Each stat row is two lines (P1a-3, 12-08): the icon and word on top, the value under them across the row.
        // The old one-line row left the value 70 px, so "176 / 176" shrank to 14 px and still lost its end.
        // The word's line is 26: TMP's Truncate drops a 21 px line from a 22-unit box, which hid the words.
        private const float StatRowHeight = 54f;
        private const float StatWordHeight = 26f;
        private const float StatsBlockHeight = 8f + 3f * StatRowHeight + 2f;
        private const string RoadBlockName = "Siege Road";
        private const float RoadBlockHeight = 8f + 2f * StatRowHeight + 2f;

        // One row of the stats block: icon and word, then the value on the line under them, on the right. A tag
        // picks one frame of an icon sheet (icon_objective holds hold, boss and siege).
        private static TextMeshProUGUI StatRow(Transform block, int row, string iconSheet, string word, int layer, string tag = null)
        {
            float y = 8f + row * StatRowHeight;
            float valueWidth = HudLayoutBuilder.RailInner - 8f - 8f;
            Image icon = B.MakeImage(block, $"{word} Icon", Color.white, layer);
            string sheet = $"{BetaArtBuilder.FrameArt}/{iconSheet}.png";
            icon.sprite = (tag != null ? NamedSprite(sheet, $"{iconSheet} {tag} 0") : null) ?? FirstSprite(sheet);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = icon.sprite != null;
            B.Anchor(icon.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -y), new Vector2(StatWordHeight, StatWordHeight));

            TextMeshProUGUI label = HudLayoutBuilder.RailText(block, $"{word} Label", word, HudLayoutBuilder.MinReadable, TextAlignmentOptions.MidlineLeft, layer);
            B.Anchor(label.rectTransform, new Vector2(0f, 1f), new Vector2(8f + StatWordHeight + 6f, -y), new Vector2(valueWidth - StatWordHeight - 6f, StatWordHeight));
            label.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI value = HudLayoutBuilder.RailText(block, $"{word} Value", "0", 24f, TextAlignmentOptions.MidlineRight, layer);
            B.Anchor(value.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -(y + StatWordHeight)), new Vector2(valueWidth, StatRowHeight - StatWordHeight));
            value.textWrappingMode = TextWrappingModes.NoWrap;
            HudLayoutBuilder.Shrinks(value, HudLayoutBuilder.MinReadable, 24f);
            return value;
        }

        private static Sprite FirstSprite(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static Sprite NamedSprite(string path, string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite && sprite.name == name)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static GameObject Child(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            return found != null ? found.gameObject : null;
        }

        private static void AddObject(List<Object> list, GameObject found)
        {
            if (found != null)
            {
                list.Add(found);
            }
        }

        // ---- Helpers --------------------------------------------------------------------------

        private static void SetObjects(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetSprites(SerializedProperty list, Sprite[] sprites)
        {
            list.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static void Set(Object target, Action<SerializedObject> write)
        {
            if (target == null)
            {
                return;
            }

            var so = new SerializedObject(target);
            write(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
