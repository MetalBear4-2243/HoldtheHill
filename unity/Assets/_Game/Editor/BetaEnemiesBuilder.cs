using System;
using System.Text;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Hazards;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The Beta enemies and bosses (DESIGN 7.1 and 7.2): Tick, Wolf Spider and its Spiderlings, Pond
    /// Skater, Bombardier, Medic Mite, Moon Ant, and the bosses Stag Beetle, Marsh Toad, Antlion and
    /// Moon Queen. Also writes the Beta boss health onto the Centipede and the Queen Mantis and puts
    /// the Centipede on the boss bar.
    /// </summary>
    /// <remarks>
    /// Safe to run again. The balance numbers (health, damage, speed, honeydew and each mechanic's
    /// numbers) are written from the table here on every run, so the table is where they are tuned.
    /// The look is made once: a prefab that already has a Body keeps its Body, sprites, frames and
    /// scale, so the real art survives a rerun. Until then every enemy wears an Alpha enemy's sheet
    /// with a tint. A sprite state is added by name when it is missing and never rewritten.
    /// No scene is opened.
    /// </remarks>
    internal static class BetaEnemiesBuilder
    {
        private const string EnemyPrefabFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string HazardPrefabFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string RingPath = "Assets/_Game/Shared/Art/Placeholders/Ring.png";
        private const string SandPitPath = HazardPrefabFolder + "/Hazard_SandPit.prefab";
        private const string DiatomaceousEarthPath = HazardPrefabFolder + "/Hazard_DiatomaceousEarth.prefab";
        private const string BodyName = "Body";

        private const int WalkerOrder = 5;
        private const int BossOrder = 6;
        private const int TellOrder = 3;

        /// <summary>One special look of an enemy, by the name its code plays.</summary>
        private readonly struct StateSpec
        {
            public readonly string Name;
            public readonly bool Loop;
            public readonly float BareSeconds;
            public readonly Color Tint;

            public StateSpec(string name, bool loop, float bareSeconds, Color tint)
            {
                Name = name;
                Loop = loop;
                BareSeconds = bareSeconds;
                Tint = tint;
            }
        }

        /// <summary>One enemy: its fixed prefab name, its class, its numbers and its stand-in look.</summary>
        private sealed class Spec
        {
            public string Prefab;
            public Type Class;
            public double Health;
            public int Damage;
            public float Speed;
            public int Honeydew;
            public string Donor;
            public Color Tint;
            public float Scale;
            public bool Boss;
            public float ArtFacingDegrees;
            public StateSpec[] States = Array.Empty<StateSpec>();

            /// <summary>The mechanic's own numbers and children; runs on every build.</summary>
            public Action<GameObject, SpriteRenderer> Extra;
        }

        private static string PrefabPath(string prefab) => $"{EnemyPrefabFolder}/{prefab}.prefab";

        // Order matters: a prefab that names another (Wolf Spider its Spiderling, Moon Queen her Moon
        // Ant) comes after it.
        private static Spec[] Specs() => new[]
        {
            new Spec
            {
                Prefab = "Enemy_Tick", Class = typeof(TickEnemy),
                Health = 48, Damage = 10, Speed = 1.2f, Honeydew = 9,
                Donor = "Enemy_RollyPolly", Tint = new Color(0.62f, 0.64f, 0.7f), Scale = 0.7f,
                States = new[] { new StateSpec(TickEnemy.ClinkState, false, 0.12f, Color.white) },
                Extra = (root, body) => Set(root.GetComponent<TickEnemy>(), so => so.FindProperty("_hitCap").floatValue = 6f),
            },
            new Spec
            {
                Prefab = "Enemy_Spiderling", Class = typeof(CentipedeEnemy),
                Health = 8, Damage = 3, Speed = 2.6f, Honeydew = 1,
                Donor = "Enemy_Centipede", Tint = new Color(0.72f, 0.5f, 0.3f), Scale = 0.4f,
                Extra = (root, body) => Set(root.GetComponent<CentipedeEnemy>(), so =>
                {
                    so.FindProperty("_splitsRemaining").intValue = 0;
                    so.FindProperty("_splitPrefab").objectReferenceValue = null;
                }),
            },
            new Spec
            {
                Prefab = "Enemy_WolfSpider", Class = typeof(CentipedeEnemy),
                Health = 70, Damage = 15, Speed = 1.2f, Honeydew = 6,
                Donor = "Enemy_Centipede", Tint = new Color(0.55f, 0.36f, 0.2f), Scale = 1.0f,
                Extra = (root, body) => Set(root.GetComponent<CentipedeEnemy>(), so =>
                {
                    so.FindProperty("_splitsRemaining").intValue = 1;
                    so.FindProperty("_childrenPerSplit").intValue = 4;
                    so.FindProperty("_childrenKeepPrefabStats").boolValue = true;
                    so.FindProperty("_splitForwardDistance").floatValue = 0.9f;
                    so.FindProperty("_splitPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Enemy_Spiderling"));
                }),
            },
            new Spec
            {
                Prefab = "Enemy_PondSkater", Class = typeof(PondSkaterEnemy),
                Health = 26, Damage = 5, Speed = 2.5f, Honeydew = 5,
                Donor = "Enemy_Silverfish", Tint = new Color(0.45f, 0.9f, 1f), Scale = 0.55f,
                States = new[] { new StateSpec(PondSkaterEnemy.NoGripState, false, 0.2f, Color.white) },
            },
            new Spec
            {
                Prefab = "Enemy_Bombardier", Class = typeof(BombardierEnemy),
                Health = 55, Damage = 10, Speed = 1.3f, Honeydew = 10,
                Donor = "Enemy_RhinoBeetle", Tint = new Color(1f, 0.6f, 0.25f), Scale = 0.75f,
                States = new[]
                {
                    new StateSpec(BombardierEnemy.HotState, true, 0.25f, new Color(1f, 0.42f, 0.2f)),
                    new StateSpec(BombardierEnemy.SwellState, true, 0.25f, new Color(1f, 0.2f, 0.15f)),
                },
                Extra = BombardierExtra,
            },
            new Spec
            {
                Prefab = "Enemy_MedicMite", Class = typeof(BasicEnemy),
                Health = 35, Damage = 5, Speed = 1.5f, Honeydew = 12,
                Donor = "Enemy_MantisSpawn", Tint = new Color(0.55f, 1f, 0.6f), Scale = 0.6f,
                States = new[] { new StateSpec(EnemyHealAura.HealState, false, 0.3f, Color.white) },
                Extra = MedicMiteExtra,
            },
            new Spec
            {
                Prefab = "Enemy_MoonAnt", Class = typeof(BasicEnemy),
                Health = 40, Damage = 8, Speed = 1.8f, Honeydew = 3,
                Donor = "Enemy_Basic", Tint = new Color(0.8f, 0.85f, 1f), Scale = 0.6f,
            },
            new Spec
            {
                Prefab = "Enemy_StagBeetle", Class = typeof(StagBeetleBoss), Boss = true,
                Health = 700, Damage = 40, Speed = 0.9f, Honeydew = 60,
                Donor = "Enemy_RhinoBeetle", Tint = new Color(0.75f, 0.3f, 0.28f), Scale = 1.5f,
                States = new[]
                {
                    new StateSpec(StagBeetleBoss.WindUpState, true, 0.25f, new Color(1f, 0.85f, 0.3f)),
                    new StateSpec(StagBeetleBoss.ChargeState, true, 0.25f, new Color(1f, 0.35f, 0.3f)),
                    new StateSpec(StagBeetleBoss.WindedState, true, 0.25f, new Color(0.55f, 0.55f, 0.6f)),
                },
                Extra = StagBeetleExtra,
            },
            new Spec
            {
                Prefab = "Enemy_MarshToad", Class = typeof(MarshToadBoss), Boss = true,
                Health = 850, Damage = 40, Speed = 0.6f, Honeydew = 70,
                Donor = "Enemy_RollyPolly", Tint = new Color(0.45f, 0.7f, 0.35f), Scale = 1.7f,
                States = new[]
                {
                    new StateSpec(MarshToadBoss.TongueState, true, 0.25f, new Color(0.8f, 1f, 0.5f)),
                    new StateSpec(MarshToadBoss.SwallowState, false, 0.4f, new Color(1f, 0.6f, 0.7f)),
                },
                Extra = MarshToadExtra,
            },
            new Spec
            {
                Prefab = "Enemy_Antlion", Class = typeof(AntlionBoss), Boss = true,
                Health = 600, Damage = 40, Speed = 0.7f, Honeydew = 70,
                Donor = "Enemy_RhinoBeetle", Tint = new Color(0.9f, 0.78f, 0.5f), Scale = 1.4f,
                States = new[] { new StateSpec(AntlionBoss.DigState, true, 0.25f, new Color(0.6f, 0.5f, 0.35f)) },
                Extra = AntlionExtra,
            },
            new Spec
            {
                Prefab = "Enemy_MoonQueen", Class = typeof(MoonQueenBoss), Boss = true,
                Health = 1400, Damage = 100, Speed = 0.5f, Honeydew = 150,
                Donor = "Enemy_QueenMantis", Tint = new Color(0.75f, 0.85f, 1f), Scale = 1.3f, ArtFacingDegrees = 90f,
                States = new[]
                {
                    new StateSpec(MoonQueenBoss.FullMoonState, true, 0.25f, new Color(0.75f, 0.85f, 1f)),
                    new StateSpec(MoonQueenBoss.NewMoonState, true, 0.25f, new Color(0.4f, 0.35f, 0.65f)),
                },
                Extra = MoonQueenExtra,
            },
        };

        [MenuItem("Tools/Hold the Hill/Beta/Build Beta Enemies")]
        private static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(BetaEnemiesBuilder)))
            {
                return;
            }

            AlphaCoreLoopBuilder.EnsureFolder(EnemyPrefabFolder);
            AlphaCoreLoopBuilder.EnsureFolder(HazardPrefabFolder);

            EnsureSandPit();
            Spec[] specs = Specs();
            foreach (Spec spec in specs)
            {
                BuildEnemy(spec);
            }

            AlphaBossesBuilder.ApplyCentipedeHealth();
            QueenMantisBuilder.ApplyHealth();
            EnsureCentipedeBossBar();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ReportAfterReload(specs);
        }

        /// <summary>Batch entry: -executeMethod HoldTheHill.EditorTools.BetaEnemiesBuilder.BuildFromCommandLine.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaEnemiesBuilder)))
            {
                return;
            }

            Build();
        }

        // ---- One enemy --------------------------------------------------------------------------

        private static void BuildEnemy(Spec spec)
        {
            string path = PrefabPath(spec.Prefab);
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(spec.Prefab);
            try
            {
                var enemy = root.GetComponent<BasicEnemy>();
                if (enemy == null)
                {
                    enemy = (BasicEnemy)root.AddComponent(spec.Class);
                }
                else if (enemy.GetType() != spec.Class)
                {
                    Debug.LogError($"{spec.Prefab} carries {enemy.GetType().Name}, not {spec.Class.Name}; left as it is.");
                    return;
                }

                EnsureComponent<RegisteredEnemy>(root);
                var bounty = EnsureComponent<Bounty>(root);

                SpriteRenderer body = EnsureBody(root, spec, isNew: !exists);
                if (body == null)
                {
                    return;
                }

                Set(enemy, so =>
                {
                    so.FindProperty("_maxHealth").doubleValue = spec.Health;
                    so.FindProperty("_damage").intValue = spec.Damage;
                    so.FindProperty("_moveSpeed").floatValue = spec.Speed;
                    // The Body turns to face the road (FaceTravel), so the left-right flip is off.
                    so.FindProperty("_flipSpriteFacing").boolValue = false;
                });
                Set(bounty, so => so.FindProperty("_honeydew").intValue = spec.Honeydew);

                EnsureStates(root, body, spec);
                spec.Extra?.Invoke(root, body);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        // The Body is the one renderer the art is wired to. Made once from the donor enemy's Body
        // (sprite, walk loop, hurt and death frames) with this enemy's tint; kept as it is after that.
        private static SpriteRenderer EnsureBody(GameObject root, Spec spec, bool isNew)
        {
            Transform body = root.transform.Find(BodyName);
            if (body != null)
            {
                return body.GetComponent<SpriteRenderer>();
            }

            var donor = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec.Donor));
            Transform donorBody = donor != null ? donor.transform.Find(BodyName) : null;
            SpriteRenderer donorRenderer = donorBody != null ? donorBody.GetComponent<SpriteRenderer>() : null;
            if (donorRenderer == null)
            {
                Debug.LogError($"{spec.Prefab}: the stand-in {spec.Donor} has no Body; run Build Sprites first. Not built.");
                return null;
            }

            body = new GameObject(BodyName).transform;
            body.SetParent(root.transform, worldPositionStays: false);
            body.SetSiblingIndex(0);
            body.localScale = donorBody.localScale;

            var renderer = body.gameObject.AddComponent<SpriteRenderer>();
            EditorUtility.CopySerialized(donorRenderer, renderer);
            renderer.color = spec.Tint;
            renderer.sortingOrder = spec.Boss ? BossOrder : WalkerOrder;
            renderer.enabled = true;

            SpriteFlipbook walk = null;
            var donorWalk = donorBody.GetComponent<SpriteFlipbook>();
            if (donorWalk != null)
            {
                walk = body.gameObject.AddComponent<SpriteFlipbook>();
                EditorUtility.CopySerialized(donorWalk, walk);
                Set(walk, so => so.FindProperty("_renderer").objectReferenceValue = renderer);
            }

            var donorHurt = donor.GetComponent<EnemyHurtAndDeath>();
            if (donorHurt != null)
            {
                var hurt = EnsureComponent<EnemyHurtAndDeath>(root);
                EditorUtility.CopySerialized(donorHurt, hurt);
                Set(hurt, so =>
                {
                    so.FindProperty("_body").objectReferenceValue = renderer;
                    so.FindProperty("_walk").objectReferenceValue = walk;
                });
            }

            Set(EnsureComponent<FaceTravel>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_artFacingDegrees").floatValue = spec.ArtFacingDegrees;
            });

            if (isNew)
            {
                root.transform.localScale = Vector3.one * spec.Scale;
            }
            return renderer;
        }

        private static void EnsureStates(GameObject root, SpriteRenderer body, Spec spec)
        {
            if (spec.States.Length == 0 && root.GetComponent<EnemySpriteStates>() == null)
            {
                return;
            }

            Set(EnsureComponent<EnemySpriteStates>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_walk").objectReferenceValue = body.GetComponent<SpriteFlipbook>();

                SerializedProperty list = so.FindProperty("_states");
                foreach (StateSpec state in spec.States)
                {
                    if (HasState(list, state.Name))
                    {
                        continue;
                    }

                    list.arraySize++;
                    SerializedProperty made = list.GetArrayElementAtIndex(list.arraySize - 1);
                    made.FindPropertyRelative("Name").stringValue = state.Name;
                    made.FindPropertyRelative("Fallback").stringValue = string.Empty;
                    made.FindPropertyRelative("Frames").arraySize = 0;
                    made.FindPropertyRelative("FrameSeconds").floatValue = 0.1f;
                    made.FindPropertyRelative("Loop").boolValue = state.Loop;
                    made.FindPropertyRelative("BareSeconds").floatValue = state.BareSeconds;
                    made.FindPropertyRelative("UseTint").boolValue = true;
                    made.FindPropertyRelative("Tint").colorValue = state.Tint;
                }
            });
        }

        private static bool HasState(SerializedProperty list, string name)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Name").stringValue == name)
                {
                    return true;
                }
            }
            return false;
        }

        // ---- Each mechanic's own numbers and children -------------------------------------------

        private static void BombardierExtra(GameObject root, SpriteRenderer body)
        {
            SpriteRenderer ring = EnsureTell(root, "Blast Ring", Ring(), new Color(1f, 0.5f, 0.1f, 0.7f), body);
            Set(root.GetComponent<BombardierEnemy>(), so =>
            {
                so.FindProperty("_blastRadius").floatValue = 1.6f;
                so.FindProperty("_stunSeconds").floatValue = 2.5f;
                so.FindProperty("_hotShare").floatValue = 0.7f;
                so.FindProperty("_primedShare").floatValue = 0.4f;
                so.FindProperty("_blastRing").objectReferenceValue = ring;
            });
        }

        private static void MedicMiteExtra(GameObject root, SpriteRenderer body)
        {
            SpriteRenderer ring = EnsureTell(root, "Heal Pulse", Ring(), new Color(0.35f, 1f, 0.45f, 0f), body);
            QueenMantisPulse pulse = EnsureComponent<QueenMantisPulse>(ring.gameObject);
            Set(EnsureComponent<EnemyHealAura>(root), so =>
            {
                so.FindProperty("_radius").floatValue = 2f;
                so.FindProperty("_healAmount").floatValue = 5f;
                so.FindProperty("_interval").floatValue = 1f;
                so.FindProperty("_pulse").objectReferenceValue = pulse;
            });
        }

        private static void StagBeetleExtra(GameObject root, SpriteRenderer body)
        {
            const int Lines = 3;
            Sprite square = AlphaCoreLoopBuilder.EnsureSprite("Square", circle: false);
            var lines = new SpriteRenderer[Lines];
            for (int i = 0; i < Lines; i++)
            {
                lines[i] = EnsureTell(root, $"Charge Line {i}", square, new Color(1f, 0.3f, 0.2f, 0.55f), body);
            }

            Set(root.GetComponent<StagBeetleBoss>(), so =>
            {
                so.FindProperty("_walkSeconds").floatValue = 9f;
                so.FindProperty("_windUpSeconds").floatValue = 1.2f;
                so.FindProperty("_chargeDistance").floatValue = 4f;
                so.FindProperty("_chargeSpeedFactor").floatValue = 3f;
                so.FindProperty("_chargeDamageShare").floatValue = 0.4f;
                so.FindProperty("_windedSeconds").floatValue = 2.5f;
                SerializedProperty list = so.FindProperty("_chargeLine");
                list.arraySize = Lines;
                for (int i = 0; i < Lines; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = lines[i];
                }
            });
        }

        private static void MarshToadExtra(GameObject root, SpriteRenderer body)
        {
            Sprite square = AlphaCoreLoopBuilder.EnsureSprite("Square", circle: false);
            SpriteRenderer tongue = EnsureTell(root, "Tongue", square, new Color(1f, 0.45f, 0.6f, 0.9f), body);
            tongue.sortingOrder = BossOrder + 1;
            SpriteRenderer ring = EnsureTell(root, "Target Ring", Ring(), new Color(1f, 0.3f, 0.4f, 0.9f), body);
            ring.sortingOrder = BossOrder + 1;

            Set(root.GetComponent<MarshToadBoss>(), so =>
            {
                so.FindProperty("_tongueInterval").floatValue = 8f;
                so.FindProperty("_markSeconds").floatValue = 1.5f;
                so.FindProperty("_tongueReach").floatValue = 3f;
                so.FindProperty("_swallowStunSeconds").floatValue = 6f;
                so.FindProperty("_tongueLine").objectReferenceValue = tongue;
                so.FindProperty("_targetRing").objectReferenceValue = ring;
            });
        }

        private static void AntlionExtra(GameObject root, SpriteRenderer body)
        {
            SpriteRenderer shield = EnsureShield(root, body, new Color(0.95f, 0.85f, 0.5f, 0.55f));
            Set(root.GetComponent<AntlionBoss>(), so =>
            {
                so.FindProperty("_shieldCapacity").floatValue = 250f;
                so.FindProperty("_shieldRegrowDelay").floatValue = 3f;
                so.FindProperty("_shieldRegrowPerSecond").floatValue = 40f;
                so.FindProperty("_shieldVisual").objectReferenceValue = shield;
                so.FindProperty("_walkSeconds").floatValue = 10f;
                so.FindProperty("_digSeconds").floatValue = 2.5f;
                so.FindProperty("_sandPitPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SandPitPath);
            });
        }

        private static void MoonQueenExtra(GameObject root, SpriteRenderer body)
        {
            SpriteRenderer shield = EnsureShield(root, body, new Color(0.7f, 0.8f, 1f, 0.55f));
            Sprite square = AlphaCoreLoopBuilder.EnsureSprite("Square", circle: false);
            SpriteRenderer veil = EnsureTell(root, "Moon Veil", square, new Color(0.05f, 0.04f, 0.15f, 0.45f), body);
            // Over the ground and the road, under everything that walks or stands on them.
            veil.sortingOrder = 1;

            var moonAnt = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Enemy_MoonAnt"));
            Set(root.GetComponent<MoonQueenBoss>(), so =>
            {
                so.FindProperty("_shieldCapacity").floatValue = 300f;
                so.FindProperty("_shieldRegrowDelay").floatValue = 2f;
                so.FindProperty("_shieldRegrowPerSecond").floatValue = 50f;
                so.FindProperty("_shieldVisual").objectReferenceValue = shield;
                so.FindProperty("_fullMoonSeconds").floatValue = 12f;
                so.FindProperty("_newMoonSeconds").floatValue = 4f;
                so.FindProperty("_summonPrefab").objectReferenceValue = moonAnt != null ? moonAnt.GetComponent<BasicEnemy>() : null;
                so.FindProperty("_summonCount").intValue = 4;
                so.FindProperty("_hasteRadius").floatValue = 3f;
                so.FindProperty("_hasteFactor").floatValue = 1.3f;
                so.FindProperty("_veil").objectReferenceValue = veil;
            });
        }

        // A shield bubble like the Rhino Beetle's: a disc a little larger than the body.
        private static SpriteRenderer EnsureShield(GameObject root, SpriteRenderer body, Color color)
        {
            Transform found = root.transform.Find("Shield");
            if (found != null)
            {
                return found.GetComponent<SpriteRenderer>();
            }

            Sprite circle = AlphaCoreLoopBuilder.EnsureSprite("Circle", circle: true);
            SpriteRenderer shield = EnsureTell(root, "Shield", circle, color, body);
            shield.transform.localScale = Vector3.one * 1.35f;
            shield.sortingOrder = BossOrder + 1;
            shield.enabled = true;
            return shield;
        }

        // A child renderer a mechanic shows as its tell (ring, line, veil). Made once, hidden; the
        // enemy's code sizes it and switches it on. One that exists is kept as it is.
        private static SpriteRenderer EnsureTell(GameObject root, string name, Sprite sprite, Color color, SpriteRenderer like)
        {
            Transform found = root.transform.Find(name);
            if (found != null)
            {
                return found.GetComponent<SpriteRenderer>();
            }

            var go = new GameObject(name);
            go.transform.SetParent(root.transform, worldPositionStays: false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sharedMaterial = like.sharedMaterial;
            renderer.sortingLayerID = like.sortingLayerID;
            renderer.sortingOrder = TellOrder;
            renderer.enabled = false;
            return renderer;
        }

        private static Sprite Ring()
        {
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>(RingPath);
            if (ring == null)
            {
                Debug.LogWarning("Ring.png is missing (Build Queen Mantis makes it); a disc stands in for the rings.");
                ring = AlphaCoreLoopBuilder.EnsureSprite("Circle", circle: true);
            }
            return ring;
        }

        // ---- The Antlion's sand pit -------------------------------------------------------------

        // A variant of the Diatomaceous Earth patch that slows and does no damage. Made only while
        // it is missing, so a pit another builder made (or one tuned by hand) is kept.
        private static void EnsureSandPit()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SandPitPath) != null)
            {
                return;
            }

            var earth = AssetDatabase.LoadAssetAtPath<GameObject>(DiatomaceousEarthPath);
            if (earth == null)
            {
                Debug.LogWarning("Hazard_DiatomaceousEarth is missing; the Antlion has no sand pit until Build Hazards has run.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(earth);
            try
            {
                instance.name = "Hazard_SandPit";
                var patch = instance.GetComponent<DiatomaceousEarth>();
                if (patch != null)
                {
                    Set(patch, so =>
                    {
                        so.FindProperty("_radius").floatValue = 1.3f;
                        so.FindProperty("_settleSeconds").floatValue = 2.5f;
                        so.FindProperty("_duration").floatValue = 8f;
                        so.FindProperty("_damagePerTick").floatValue = 0f;
                    });
                }

                var renderer = instance.GetComponentInChildren<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.color = new Color(0.86f, 0.72f, 0.42f, 0.6f);
                }

                PrefabUtility.SaveAsPrefabAsset(instance, SandPitPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ---- The Centipede on the boss bar ------------------------------------------------------

        private static void EnsureCentipedeBossBar()
        {
            string path = PrefabPath("Enemy_Centipede");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || prefab.GetComponent<CentipedeEnemy>() == null)
            {
                Debug.LogWarning("Enemy_Centipede is missing; run Build Bosses first. It is not on the boss bar.");
                return;
            }

            if (prefab.GetComponent<CentipedeBossBar>() != null)
            {
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.AddComponent<CentipedeBossBar>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---- Helpers ----------------------------------------------------------------------------

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static void Set(Object target, Action<SerializedObject> write)
        {
            var so = new SerializedObject(target);
            write(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Loads everything again and says what it holds, so a batch log shows the truth.
        private static void ReportAfterReload(Spec[] specs)
        {
            var text = new StringBuilder("Beta enemies:");
            foreach (Spec spec in specs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec.Prefab));
                BasicEnemy enemy = prefab != null ? prefab.GetComponent<BasicEnemy>() : null;
                if (enemy == null)
                {
                    Debug.LogError($"{spec.Prefab} is missing after the build.");
                    continue;
                }

                var bounty = prefab.GetComponent<Bounty>();
                var states = prefab.GetComponent<EnemySpriteStates>();
                text.Append($"\n  {spec.Prefab}: {enemy.GetType().Name}, health {enemy.MaxHealth}, damage {enemy.Damage}, speed {enemy.MoveSpeed}, honeydew {(bounty != null ? new SerializedObject(bounty).FindProperty("_honeydew").intValue : -1)}");
                if (states != null && states.States.Count > 0)
                {
                    text.Append(", states");
                    foreach (EnemySpriteStates.State state in states.States)
                    {
                        text.Append(' ').Append(state.Name);
                    }
                }
            }
            Debug.Log(text.ToString());

            var pit = AssetDatabase.LoadAssetAtPath<GameObject>(SandPitPath);
            Debug.Log(pit != null ? "Hazard_SandPit: present." : "Hazard_SandPit: MISSING.");

            var centipede = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Enemy_Centipede"));
            if (centipede != null)
            {
                var enemy = centipede.GetComponent<CentipedeEnemy>();
                Debug.Log($"Enemy_Centipede: health {(enemy != null ? enemy.MaxHealth : -1)}, boss bar {(centipede.GetComponent<CentipedeBossBar>() != null ? "yes" : "NO")}.");
            }
        }
    }
}
