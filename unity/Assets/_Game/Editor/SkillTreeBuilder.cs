using System.Collections.Generic;
using HoldTheHill.Core.Audio;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = HoldTheHill.EditorTools.AlphaRunFrameBuilder;
using K = HoldTheHill.EditorTools.KingdomSelectBuilder;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Amber Sky, the skill tree page on the home screen: the night sky, every node of the trunk and
    /// of each crown at its <see cref="SkillNodeData.SkyPosition"/>, the lines between them, the top
    /// bar and the side card. Also the Amber Sky button and amber counter on the title page, and in
    /// the UI scene the <see cref="RunPerks"/> object and the result panel's two amber lines.
    /// </summary>
    /// <remarks>
    /// Builder-owned, in the style of <see cref="KingdomSelectBuilder"/>: each run deletes the objects
    /// it made last time ("Skill Tree Page", "Amber Sky", "Amber Counter", "Amber Earned",
    /// "Amber Breakdown") and makes them again; RunPerks is found before it is made. Change this file,
    /// not the scenes. Rerun it after Build Tree Data, Build Kingdom Select, the Alpha home builder
    /// or the Alpha run frame builder. The sky, nodes, icons and lines are the approved Amber Sky art
    /// (<see cref="SkillTreeArt"/>), drawn at 2x: 48 px drops at 96, the root gem at 192, 4 px line
    /// tiles at 8. Every sprite comes through <see cref="LoadArt"/>, which falls back to a generated
    /// placeholder when a file is missing. Layout is for the 1920x1080 reference canvas; sky positions
    /// are measured from the top left and are even, so every art pixel is a whole 2x2 block.
    /// </remarks>
    internal static class SkillTreeBuilder
    {
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        internal const string CataloguePath = "Assets/_Game/Features/SkillTree/Data/SkillTreeCatalogue.asset";
        private const string ArtFolder = "Assets/_Game/Features/SkillTree/Art";
        private const string UnlockSoundPath = "Assets/_Game/Shared/Audio/SFX/wave_complete.asset";

        internal const string PageName = "Skill Tree Page";
        private const string TitleButtonName = "Amber Sky";
        private const string TitleCounterName = "Amber Counter";
        private const string RunPerksName = "Run Perks";
        private const string AmberLineName = "Amber Earned";
        private const string BreakdownLineName = "Amber Breakdown";
        private const string TrunkId = "trunk";
        internal const string ContentName = "Content";

        // How far the edge fills reach past the box, in its units: enough for a 32:9 screen at the sides
        // and a portrait one below.
        private const float EdgeFillReach = 1920f;

        // The sky art is 1280x540 and shows at 2x: 2560x1080, centred on the 1920x1080 box. Its middle 960
        // columns are the box (the nodes' sky), and the 320 units each side are more painted sky, off
        // screen at 16:9 and filling the sides at 21:9.
        internal static readonly Vector2 SkySize = new Vector2(2560f, 1080f);

        private static readonly Color Amber = new Color(0.91f, 0.64f, 0.24f, 1f);
        private static readonly Color Cream = new Color(1f, 0.93f, 0.78f, 1f);
        private static readonly Color BodyText = new Color(0.88f, 0.89f, 0.94f, 1f);
        private static readonly Color DimText = new Color(0.58f, 0.64f, 0.78f, 0.8f);
        private static readonly Color BarColor = new Color(0.02f, 0.03f, 0.09f, 0.82f);
        private static readonly Color CardColor = new Color(0.04f, 0.06f, 0.14f, 0.95f);
        // The mock's dark buttons: near-black fill, amber outline, cream text. Hover warms the fill,
        // pressing turns it brown, disabled fades it (and the page fades the label).
        private static readonly Color ButtonFill = new Color(0.07f, 0.07f, 0.09f, 1f);
        private static readonly Color ButtonFillHover = new Color(0.18f, 0.13f, 0.08f, 1f);
        private static readonly Color ButtonFillPressed = new Color(0.32f, 0.2f, 0.07f, 1f);
        // Opaque and darker than normal, so the amber outline under it never shows through; the page fades
        // the outline and the label instead (SkillTreePage.ShowButtonState).
        private static readonly Color ButtonFillDisabled = new Color(0.035f, 0.035f, 0.045f, 1f);
        private const float ButtonOutline = 2f;
        private static readonly Color DarkButtonText = new Color(0.12f, 0.08f, 0.04f, 1f);

        private static readonly Vector2 ReferenceCentre = new Vector2(960f, 540f);
        private const float NodeSize = 96f;
        private const float RootSize = 192f;
        private const float HitPadding = 14f;

        // The icon's top-left sits at (12, 17) in the 48 px frame, so at 2x its centre is 10 px below the
        // frame's centre.
        private static readonly Vector2 IconOffset = new Vector2(0f, -10f);
        private const float IconSize = 48f;

        // Line ends stop at the drop's edge: 22 art pixels from a node's centre, 44 from the root's.
        private const float NodeLineInset = 44f;
        private const float RootLineInset = 88f;
        private const float LineThickness = 6f;
        private const string EconomyCapstoneId = "economy.8";
        private const float BarHeight = 84f;
        private static readonly Vector2 CardPosition = new Vector2(760f, -40f);
        private static readonly Vector2 CardSize = new Vector2(360f, SkillNodeCard.CardHeight);

        // The card's drop: its top edge this far below the card's top.
        private const float CardDropTop = 74f;

        // The sprites the page uses, loaded through LoadArt after the scene opens.
        private class Art
        {
            public Sprite Sky, Line, AmberDrop, Panel, Focus, LineLit, LineUnlit;
            public NodeFrameSet Root, Trunk, Cap;
            public readonly Dictionary<string, NodeFrameSet> CrownTrunk = new Dictionary<string, NodeFrameSet>();
            public readonly Dictionary<string, NodeFrameSet> CrownCap = new Dictionary<string, NodeFrameSet>();
            public readonly Dictionary<string, Sprite> CrownLine = new Dictionary<string, Sprite>();

            // Canvas units per sprite unit over two: the Tiled lines and Sliced focus ring at 2x.
            public float ReferencePixelsPerUnit = 100f;
        }

        [MenuItem("Tools/Hold the Hill/Skill Tree/Build Amber Sky Page")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(SkillTreeBuilder)))
            {
                return;
            }

            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.SkillTreeBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(SkillTreeBuilder)))
            {
                return;
            }

            Build();
        }

        internal static void Build()
        {
            SkillTreePlaceholderArt.EnsureAll();
            if (!WireHome())
            {
                return;
            }

            WireUiScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Amber Sky built: Home has the skill tree page (opened from the Queen's Chamber table), UI has RunPerks and the result amber lines.");
        }

        /// <summary>
        /// The one art lookup: <c>Features/SkillTree/Art/&lt;relative&gt;.png</c> when it exists (the
        /// approved art, imported as pixel art by <see cref="SkillTreeArt"/>), otherwise the generated
        /// placeholder <paramref name="placeholder"/> (null for none), with a warning.
        /// </summary>
        internal static Sprite LoadArt(string relative, string placeholder)
        {
            Sprite real = relative != null ? SkillTreeArt.LoadSprite(relative) : null;
            if (real != null)
            {
                return real;
            }

            if (relative != null)
            {
                Debug.LogWarning($"No Amber Sky art at {ArtFolder}/{relative}.png; using the placeholder.");
            }

            return placeholder != null ? AssetDatabase.LoadAssetAtPath<Sprite>(SkillTreePlaceholderArt.PathOf(placeholder)) : null;
        }

        private static Art LoadAllArt(float referencePixelsPerUnit, SkillTreeCatalogue catalogue)
        {
            var art = new Art
            {
                Sky = LoadArt("Sky/sky_full", SkillTreePlaceholderArt.Sky),
                Line = LoadArt(null, SkillTreePlaceholderArt.Line),
                AmberDrop = LoadArt(null, SkillTreePlaceholderArt.AmberDrop),
                Panel = LoadArt(null, SkillTreePlaceholderArt.Panel),
                Focus = LoadArt("Nodes/node_focus", SkillTreePlaceholderArt.NodeRing),
                LineLit = LoadArt("Lines/line_lit", SkillTreePlaceholderArt.Line),
                LineUnlit = LoadArt("Lines/line_unlit", SkillTreePlaceholderArt.Line),
                Root = LoadRootFrames(),
                Trunk = LoadFrames("trunk", "trunk"),
                Cap = LoadFrames("cap", "cap"),
                ReferencePixelsPerUnit = referencePixelsPerUnit,
            };

            foreach (SkillTreeData crown in catalogue.Crowns)
            {
                if (crown == null)
                {
                    continue;
                }

                art.CrownTrunk[crown.Id] = LoadFrames("trunk_" + crown.Id, "trunk");
                art.CrownCap[crown.Id] = LoadFrames("cap_" + crown.Id, "cap");
                art.CrownLine[crown.Id] = LoadArt("Lines/line_lit_" + crown.Id, SkillTreePlaceholderArt.Line);
            }

            return art;
        }

        // A drop's frames: Nodes/node_<set>_<state>. Crown sets have no locked frame of their own; they
        // use the trunk or capstone one (<paramref name="lockedSet"/>).
        private static NodeFrameSet LoadFrames(string set, string lockedSet)
        {
            string fallback = SkillTreePlaceholderArt.NodeFill;
            var frames = new NodeFrameSet
            {
                Locked = LoadArt($"Nodes/node_{lockedSet}_locked", fallback),
                Available = LoadArt($"Nodes/node_{set}_available", fallback),
                Owned = LoadArt($"Nodes/node_{set}_owned", fallback),
                Pulse = new Sprite[4],
                Fill = new Sprite[6],
            };

            for (int i = 0; i < frames.Pulse.Length; i++)
            {
                frames.Pulse[i] = LoadArt($"Nodes/node_{set}_available_pulse{i}", fallback);
            }

            for (int i = 0; i < frames.Fill.Length; i++)
            {
                frames.Fill[i] = LoadArt($"Nodes/node_{set}_fill{i}", fallback);
            }

            return frames;
        }

        // The Queen root gem: owned, available and its pulse. It has no requirement, so it is never locked
        // (Locked repeats Available), and a buy goes straight to Owned (no fill frames).
        private static NodeFrameSet LoadRootFrames()
        {
            string fallback = SkillTreePlaceholderArt.RootFill;
            Sprite available = LoadArt("Root/root_available", fallback);
            var frames = new NodeFrameSet
            {
                Locked = available,
                Available = available,
                Owned = LoadArt("Root/root_owned", fallback),
                Pulse = new Sprite[4],
                Fill = new Sprite[0],
            };

            for (int i = 0; i < frames.Pulse.Length; i++)
            {
                frames.Pulse[i] = LoadArt($"Root/root_available_pulse{i}", fallback);
            }

            return frames;
        }

        /// <summary>
        /// The capstone look (gold rim, cap and sparkles): every perk node, and Royal Guard, the end of the
        /// Economy chain, which the art also draws as a capstone.
        /// </summary>
        internal static bool IsCapstone(SkillNodeData node)
        {
            return node.Perk != RunPerk.None || node.Id == EconomyCapstoneId;
        }

        // ---- Home -----------------------------------------------------------------------------

        /// <summary>Opens the Home scene, rebuilds the page and the title pieces, wires the HomeScreen, saves.</summary>
        internal static bool WireHome()
        {
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);

            // Loaded after the scene opened: opening a scene unloads loose assets.
            var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            var unlockSound = AssetDatabase.LoadAssetAtPath<SoundEffectSO>(UnlockSoundPath);
            if (catalogue == null || catalogue.Trunk == null)
            {
                Debug.LogError($"No skill tree catalogue at {CataloguePath}; run Tools/Hold the Hill/Skill Tree/Build Tree Data first.");
                return false;
            }

            if (unlockSound == null)
            {
                Debug.LogWarning($"No unlock sound at {UnlockSoundPath}; buying will be silent.");
            }

            HomeScreen screen = B.FindInScene<HomeScreen>(scene);
            if (screen == null)
            {
                Debug.LogError("The Home scene has no HomeScreen; run Build Nest Home first.");
                return false;
            }

            int layer = LayerMask.NameToLayer("UI");
            CanvasScaler scaler = screen.GetComponentInParent<CanvasScaler>(true);
            Art art = LoadAllArt(scaler != null ? scaler.referencePixelsPerUnit : 100f, catalogue);
            var screenSo = new SerializedObject(screen);
            Transform root = screen.transform;
            bool screenWasActive = screen.gameObject.activeSelf;
            screen.gameObject.SetActive(true);

            // The page opens over the nest from the Queen's Chamber table; the old title page's Amber Sky
            // button and amber counter went with the title page (the kingdom page keeps its amber counter).
            K.DestroyChild(root, PageName);

            SkillTreePage page = BuildPage(root, catalogue, roster, unlockSound, art, layer);

            screenSo.FindProperty("_skillTreePage").objectReferenceValue = page;
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            page.gameObject.SetActive(false);
            screen.gameObject.SetActive(screenWasActive);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Home: Amber Sky page with {page.GetComponentsInChildren<SkillNodeView>(true).Length} nodes, wired to the pages over the nest.");
            return true;
        }

        private static SkillTreePage BuildPage(Transform root, SkillTreeCatalogue catalogue, KingdomRoster roster, SoundEffectSO unlockSound, Art art, int layer)
        {
            RectTransform pageRoot = B.EnsureStretchedChild(root, PageName, layer);

            // One 1920x1080 box holds the sky, the nodes, the card and the top bar, so the sky art and the
            // nodes always scale together. The box is pinned to the top of the screen and shrinks evenly to
            // fit (UiFitBox, never grows): at 1920x1080 it shows exactly the sky's middle 960x540 at 2x. The
            // sky is wider than the box (SkySize, 2560): at 21:9 its painted sides fill the spare width. At
            // 4:3 the spare height below the ground is the sky's bottom row stretched down; anything wider
            // than the sky (past 21.3:9) gets solid side bands of its flat colours (BuildEdgeFills).
            RectTransform content = K.NewRect(pageRoot, ContentName, layer, Vector2.zero, B.ReferenceResolution);
            B.Anchor(content, new Vector2(0.5f, 1f), Vector2.zero, B.ReferenceResolution);
            content.gameObject.AddComponent<UiFitBox>();

            BuildEdgeFills(content, art.Sky, layer);

            Image sky = K.Picture(content, "Sky", art.Sky, Vector2.zero, SkySize, layer);
            sky.preserveAspect = false;

            // ---- Constellations ----
            var nodes = new List<SkillNodeView>();
            RectTransform sky2 = Layer(content, "Constellations", layer);

            RectTransform trunk = Layer(sky2, "Trunk", layer);
            BuildTree(trunk, catalogue.Trunk.Nodes, null, art, layer, nodes);

            var crownGroups = new List<GameObject>();
            var crownIds = new List<string>();
            SkillTreeData pattern = null;
            foreach (SkillTreeData crown in catalogue.Crowns)
            {
                if (crown == null)
                {
                    continue;
                }

                if (pattern == null)
                {
                    pattern = crown;
                }

                RectTransform group = Layer(sky2, "Crown " + crown.Id, layer);
                BuildTree(group, crown.Nodes, crown.Id, art, layer, nodes);
                crownGroups.Add(group.gameObject);
                crownIds.Add(crown.Id);
            }

            // Rounded to even units, so the 2x crest's pixels stay whole 2x2 blocks.
            Vector2 crownCentre = Even(pattern != null ? Centre(pattern.Nodes) : SkyToLocal(new Vector2(300f, 260f)));
            float crownBottom = pattern != null ? Bottom(pattern.Nodes) : crownCentre.y - 110f;
            GameObject uncharted = BuildUncharted(sky2, pattern, crownCentre, art, layer);

            // The 32 px crest at 2x in the middle of the crown; its name clear of the lowest drops.
            Image crownCrest = K.Picture(sky2, "Crown Crest", null, crownCentre, new Vector2(64f, 64f), layer);
            TextMeshProUGUI crownName = K.Text(sky2, "Crown Name", "", 30, TextAlignmentOptions.Center,
                new Vector2(crownCentre.x, crownBottom - 80f), new Vector2(360f, 44f), layer);
            crownName.fontStyle = FontStyles.Bold;

            // ---- Top bar ----
            Image bar = B.MakeImage(content, "Top Bar", BarColor, layer);
            // Pinned to the box's top edge, which is the screen's. The strip runs far past the box's sides so it
            // spans the whole screen at 21:9; its buttons and counter keep their 1920 positions.
            float barWidth = B.ReferenceResolution.x + 2f * EdgeFillReach;
            B.Anchor(bar.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(barWidth, BarHeight));
            Image barEdge = K.Picture(bar.transform, "Edge", art.Line, new Vector2(0f, -BarHeight / 2f), new Vector2(barWidth, 3f), layer);
            barEdge.preserveAspect = false;
            barEdge.color = new Color(Amber.r, Amber.g, Amber.b, 0.45f);

            RectTransform amberCounter = K.NewRect(bar.transform, "Amber", layer, new Vector2(-770f, 0f), new Vector2(320f, 64f));
            Image barDrop = K.Picture(amberCounter, "Drop", art.AmberDrop, new Vector2(-138f, 0f), new Vector2(40f, 40f), layer);
            barDrop.color = Amber;
            TextMeshProUGUI amberCount = K.Text(amberCounter, "Count", "", 40, TextAlignmentOptions.MidlineLeft, new Vector2(24f, 0f), new Vector2(260f, 64f), layer);
            amberCount.color = Amber;
            amberCount.fontStyle = FontStyles.Bold;

            Image kingdomCrest = K.Picture(bar.transform, "Kingdom Crest", null, new Vector2(-544f, 0f), new Vector2(64f, 64f), layer);

            TextMeshProUGUI title = K.Text(bar.transform, "Title", UiStrings.AmberSky, 48, TextAlignmentOptions.Center, Vector2.zero, new Vector2(640f, 72f), layer);
            title.color = Cream;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 6f;

            Button refundAll = MakeOutlinedButton(bar.transform, "Refund All", UiStrings.RefundAll, new Vector2(560f, 0f), new Vector2(260f, 60f), layer);
            Button back = MakeOutlinedButton(bar.transform, "Back", UiStrings.Back, new Vector2(830f, 0f), new Vector2(200f, 60f), layer);

            // ---- Card ----
            SkillNodeCard card = BuildCard(content, art, layer);

            // ---- Page component ----
            SkillTreePage component = pageRoot.gameObject.AddComponent<SkillTreePage>();
            var so = new SerializedObject(component);
            so.FindProperty("_catalogue").objectReferenceValue = catalogue;
            so.FindProperty("_roster").objectReferenceValue = roster;
            SetList(so.FindProperty("_nodes"), nodes);
            SetList(so.FindProperty("_crownGroups"), crownGroups);
            SerializedProperty ids = so.FindProperty("_crownIds");
            ids.arraySize = crownIds.Count;
            for (int i = 0; i < crownIds.Count; i++)
            {
                ids.GetArrayElementAtIndex(i).stringValue = crownIds[i];
            }

            so.FindProperty("_uncharted").objectReferenceValue = uncharted;
            so.FindProperty("_crownCrest").objectReferenceValue = crownCrest;
            so.FindProperty("_crownName").objectReferenceValue = crownName;
            so.FindProperty("_amberCount").objectReferenceValue = amberCount;
            so.FindProperty("_amberCounter").objectReferenceValue = amberCounter;
            so.FindProperty("_kingdomCrest").objectReferenceValue = kingdomCrest;
            so.FindProperty("_refundAll").objectReferenceValue = refundAll;
            so.FindProperty("_back").objectReferenceValue = back;
            so.FindProperty("_card").objectReferenceValue = card;
            so.FindProperty("_unlockSound").objectReferenceValue = unlockSound;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Shown by the page for the chosen kingdom only.
            foreach (GameObject group in crownGroups)
            {
                group.SetActive(false);
            }

            crownCrest.gameObject.SetActive(false);
            crownName.gameObject.SetActive(false);
            kingdomCrest.gameObject.SetActive(false);
            return component;
        }

        // One tree's lines (under its nodes) and nodes. The first node of the trunk is the root gem.
        // <paramref name="crownId"/> is null for the trunk.
        private static void BuildTree(RectTransform group, List<SkillNodeData> treeNodes, string crownId, Art art, int layer, List<SkillNodeView> views)
        {
            RectTransform lines = Layer(group, "Lines", layer);
            foreach (SkillNodeData node in treeNodes)
            {
                if (node == null)
                {
                    continue;
                }

                bool isRoot = IsRoot(node);
                var nodeLines = new List<Image>();
                if (node.Requires != null)
                {
                    foreach (SkillNodeData requirement in node.Requires)
                    {
                        nodeLines.Add(requirement != null ? MakeLine(lines, node, requirement, art.LineUnlit, art, layer) : null);
                    }
                }

                NodeFrameSet frames = isRoot ? art.Root
                    : crownId == null ? (IsCapstone(node) ? art.Cap : art.Trunk)
                    : IsCapstone(node) ? art.CrownCap[crownId] : art.CrownTrunk[crownId];
                Sprite lineLit = crownId == null ? art.LineLit : art.CrownLine[crownId];
                views.Add(MakeNode(group, node, isRoot, frames, lineLit, nodeLines, art, layer));
            }
        }

        private static SkillNodeView MakeNode(Transform parent, SkillNodeData node, bool isRoot, NodeFrameSet frames, Sprite lineLit, List<Image> lines, Art art, int layer)
        {
            float size = isRoot ? RootSize : NodeSize;
            RectTransform rect = K.NewRect(parent, "Node " + node.Id, layer, SkyToLocal(node.SkyPosition), new Vector2(size + HitPadding, size + HitPadding));

            // A clear graphic so the node takes pointer events over its whole hit square.
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var selectable = rect.gameObject.AddComponent<Selectable>();
            selectable.transition = Selectable.Transition.None;
            selectable.targetGraphic = hit;
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };

            Image frame = K.Picture(rect, "Frame", frames.Available, Vector2.zero, new Vector2(size, size), layer);
            frame.preserveAspect = false;

            Image icon = K.Picture(rect, "Icon", null, isRoot ? Vector2.zero : IconOffset, Vector2.one * IconSize, layer);
            icon.preserveAspect = false;
            icon.enabled = false;
            if (isRoot)
            {
                // The Queen is painted into the gem's frames.
                icon.gameObject.SetActive(false);
            }

            // The cost number, a fallback for a drop whose icon is missing. The root gem gets none: the Queen
            // is its art, and the card shows its cost.
            TextMeshProUGUI cost = null;
            if (!isRoot)
            {
                cost = K.Text(rect, "Cost", node.Cost.ToString(), 26, TextAlignmentOptions.Center, IconOffset, new Vector2(size, size), layer);
                cost.fontStyle = FontStyles.Bold;
                cost.gameObject.SetActive(false);
            }

            // The focus brackets: 8 px corners kept at 2x by slicing, so they fit the drop and the gem alike.
            Image focus = K.Picture(rect, "Focus", art.Focus, Vector2.zero, new Vector2(size, size), layer);
            focus.preserveAspect = false;
            focus.type = Image.Type.Sliced;
            focus.fillCenter = false;
            focus.pixelsPerUnitMultiplier = SkillTreeArt.TwoXMultiplier(art.Focus, art.ReferencePixelsPerUnit);
            focus.enabled = false;

            var view = rect.gameObject.AddComponent<SkillNodeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_node").objectReferenceValue = node;
            so.FindProperty("_selectable").objectReferenceValue = selectable;
            so.FindProperty("_frame").objectReferenceValue = frame;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_focus").objectReferenceValue = focus;
            so.FindProperty("_cost").objectReferenceValue = cost;
            SetFrames(so.FindProperty("_frames"), frames);
            so.FindProperty("_iconAvailable").objectReferenceValue = isRoot ? null : LoadArt(SkillTreeArt.AvailableIconPath(node.Id), null);
            so.FindProperty("_iconLocked").objectReferenceValue = isRoot ? null : LoadArt(SkillTreeArt.LockedIconPath(node.Id), null);
            so.FindProperty("_lineLit").objectReferenceValue = lineLit;
            so.FindProperty("_lineUnlit").objectReferenceValue = art.LineUnlit;
            SetList(so.FindProperty("_lines"), lines);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void SetFrames(SerializedProperty property, NodeFrameSet frames)
        {
            property.FindPropertyRelative(nameof(NodeFrameSet.Locked)).objectReferenceValue = frames.Locked;
            property.FindPropertyRelative(nameof(NodeFrameSet.Available)).objectReferenceValue = frames.Available;
            property.FindPropertyRelative(nameof(NodeFrameSet.Owned)).objectReferenceValue = frames.Owned;
            SetList(property.FindPropertyRelative(nameof(NodeFrameSet.Pulse)), new List<Sprite>(frames.Pulse));
            SetList(property.FindPropertyRelative(nameof(NodeFrameSet.Fill)), new List<Sprite>(frames.Fill));
        }

        // A tiled strip from a node's edge to its requirement's edge.
        private static Image MakeLine(Transform parent, SkillNodeData from, SkillNodeData to, Sprite sprite, Art art, int layer)
        {
            return MakeLine(parent, $"Line {from.Id} to {to.Id}", from.SkyPosition, LineInset(from), to.SkyPosition, LineInset(to), sprite, art, layer);
        }

        // The texture repeats along the strip every 4 art pixels (8 canvas units at 2x) and fills its
        // 6-unit height once. The length is even and the centre whole, so a straight line's ends land on
        // whole units and its pixels stay 2x2.
        private static Image MakeLine(Transform parent, string name, Vector2 skyFrom, float insetFrom, Vector2 skyTo, float insetTo, Sprite sprite, Art art, int layer)
        {
            Vector2 a = SkyToLocal(skyFrom);
            Vector2 b = SkyToLocal(skyTo);
            Vector2 offset = b - a;
            float length = offset.magnitude;
            Vector2 direction = length > 0.001f ? offset / length : Vector2.right;
            float shown = Mathf.Round(Mathf.Max(0f, length - insetFrom - insetTo) / 2f) * 2f;
            Vector2 centre = a + direction * (insetFrom + shown / 2f);

            Image line = B.MakeImage(parent, name, Color.white, layer);
            line.sprite = sprite;
            line.raycastTarget = false;
            line.type = Image.Type.Tiled;
            line.pixelsPerUnitMultiplier = SkillTreeArt.TwoXMultiplier(sprite, art.ReferencePixelsPerUnit);
            B.Anchor(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(centre.x), Mathf.Round(centre.y)), new Vector2(shown, LineThickness));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            return line;
        }

        // The dim stand-in for a crown: the crown shape as locked drops and dark lines, and "Uncharted".
        private static GameObject BuildUncharted(RectTransform parent, SkillTreeData pattern, Vector2 centre, Art art, int layer)
        {
            RectTransform group = Layer(parent, "Uncharted", layer);
            if (pattern != null)
            {
                RectTransform lines = Layer(group, "Lines", layer);
                foreach (SkillNodeData node in pattern.Nodes)
                {
                    if (node == null || node.Requires == null)
                    {
                        continue;
                    }

                    foreach (SkillNodeData requirement in node.Requires)
                    {
                        if (requirement != null)
                        {
                            MakeLine(lines, node, requirement, art.LineUnlit, art, layer);
                        }
                    }
                }

                foreach (SkillNodeData node in pattern.Nodes)
                {
                    if (node == null)
                    {
                        continue;
                    }

                    NodeFrameSet frames = IsCapstone(node) ? art.Cap : art.Trunk;
                    Image star = K.Picture(group, "Star " + node.Id, frames.Locked, SkyToLocal(node.SkyPosition), new Vector2(NodeSize, NodeSize), layer);
                    star.preserveAspect = false;
                }
            }

            TextMeshProUGUI label = K.Text(group, "Label", UiStrings.UnchartedCrown, 30, TextAlignmentOptions.Center, centre, new Vector2(200f, 44f), layer);
            label.color = DimText;
            label.fontStyle = FontStyles.Italic;
            return group.gameObject;
        }

        private static SkillNodeCard BuildCard(Transform content, Art art, int layer)
        {
            Image frame = B.MakeImage(content, "Card", new Color(Amber.r, Amber.g, Amber.b, 0.75f), layer);
            frame.sprite = art.Panel;
            frame.type = Image.Type.Sliced;
            // Pivot on the top edge, at the old 640-unit card's top. The card keeps that one height; the
            // button is pinned to its bottom (SkillNodeCard).
            B.Anchor(frame.rectTransform, new Vector2(0.5f, 0.5f), CardPosition, CardSize);
            frame.rectTransform.pivot = new Vector2(0.5f, 1f);
            frame.rectTransform.anchoredPosition = CardPosition + new Vector2(0f, CardSize.y / 2f);

            Image body = B.MakeImage(frame.transform, "Body", CardColor, layer);
            body.sprite = art.Panel;
            body.type = Image.Type.Sliced;
            B.Stretch(body.rectTransform, Vector2.one * SkillNodeCard.BodyInset);
            Transform c = body.transform;

            // Everything but the button is pinned to the top of the card. The top half is fixed; the effect
            // line, cost and status stack under the text (SkillNodeCard). The button sits on the bottom.
            Image accent = K.Picture(c, "Accent", art.Line, Vector2.zero, new Vector2(CardSize.x - 60f, 4f), layer);
            accent.preserveAspect = false;
            PinTop(accent.rectTransform, 22f);

            // Top to bottom as in the mock: tree, the node's drop with its creature (2x), name, divider,
            // effect line, cost, status, button. Positions are even, so the 2x pixels stay whole blocks.
            TextMeshProUGUI tree = K.Text(c, "Tree", "", 22, TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 30f), layer);
            tree.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tree.characterSpacing = 8f;
            PinTop(tree.rectTransform, 50f);

            float dropCentre = CardDropTop + NodeSize / 2f;
            Image nodeFrame = K.Picture(c, "Node Frame", null, Vector2.zero, new Vector2(NodeSize, NodeSize), layer);
            nodeFrame.preserveAspect = true;
            PinTop(nodeFrame.rectTransform, dropCentre);
            Image nodeIcon = K.Picture(c, "Node Icon", null, IconOffset, Vector2.one * IconSize, layer);
            nodeIcon.preserveAspect = false;
            PinTop(nodeIcon.rectTransform, dropCentre - IconOffset.y);

            TextMeshProUGUI name = K.Text(c, "Name", "", 36, TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 52f), layer);
            name.fontStyle = FontStyles.Bold;
            name.color = Cream;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 24;
            name.fontSizeMax = 36;
            PinTop(name.rectTransform, 196f);

            Image divider = K.Picture(c, "Divider", art.Line, Vector2.zero, new Vector2(260f, 3f), layer);
            divider.preserveAspect = false;
            divider.color = new Color(Amber.r, Amber.g, Amber.b, 0.35f);
            PinTop(divider.rectTransform, 232f);

            // Up to 152 units tall: the longest effect lines (the capstone perks) shrink to fit, down to 21.
            // The box is built at the tallest; the card sets it from the text.
            TextMeshProUGUI description = K.Text(c, "Description", "", 27, TextAlignmentOptions.Top, Vector2.zero,
                new Vector2(316f, SkillNodeCard.MaxDescriptionHeight), layer);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.color = BodyText;
            description.lineSpacing = 6f;
            description.enableAutoSizing = true;
            description.fontSizeMin = 21;   // 21 px at 1080p, the floor for any text (AX 5)
            description.fontSizeMax = 27;
            float y = PinTopEdge(description.rectTransform, SkillNodeCard.DescriptionTop) + SkillNodeCard.CostGap;

            RectTransform costRow = K.NewRect(c, "Cost", layer, Vector2.zero, new Vector2(300f, 48f));
            y = PinTopEdge(costRow, y);
            Image costDrop = K.Picture(costRow, "Drop", art.AmberDrop, new Vector2(-72f, 0f), new Vector2(34f, 34f), layer);
            costDrop.color = Amber;
            TextMeshProUGUI cost = K.Text(costRow, "Text", "", 32, TextAlignmentOptions.MidlineLeft, new Vector2(40f, 0f), new Vector2(190f, 48f), layer);
            cost.color = Amber;
            cost.fontStyle = FontStyles.Bold;

            TextMeshProUGUI status = K.Text(c, "Status", "", 24, TextAlignmentOptions.Center, Vector2.zero, new Vector2(316f, 56f), layer);
            status.textWrappingMode = TextWrappingModes.Normal;
            PinTopEdge(status.rectTransform, y);

            Button action = MakeButton(c, "Action", UiStrings.Buy, Vector2.zero, new Vector2(300f, 76f), Amber, layer);
            var actionRect = (RectTransform)action.transform;
            actionRect.anchorMin = new Vector2(0.5f, 0f);
            actionRect.anchorMax = new Vector2(0.5f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0f);
            actionRect.anchoredPosition = new Vector2(0f, SkillNodeCard.ButtonBottomInset);

            SkillNodeCard card = frame.gameObject.AddComponent<SkillNodeCard>();
            var so = new SerializedObject(card);
            so.FindProperty("_accent").objectReferenceValue = accent;
            so.FindProperty("_tree").objectReferenceValue = tree;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_nodeFrame").objectReferenceValue = nodeFrame;
            so.FindProperty("_nodeIcon").objectReferenceValue = nodeIcon;
            so.FindProperty("_description").objectReferenceValue = description;
            so.FindProperty("_cost").objectReferenceValue = cost;
            so.FindProperty("_costRow").objectReferenceValue = costRow;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_action").objectReferenceValue = action;
            so.FindProperty("_actionLabel").objectReferenceValue = action.GetComponentInChildren<TMP_Text>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        // Pins a card body child by its centre, this far below the card's top edge (the body starts
        // BodyInset lower), so the card's height can change without moving it.
        private static void PinTop(RectTransform rect, float centreFromCardTop)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -(centreFromCardTop - SkillNodeCard.BodyInset));
        }

        // Pins a card body child by its top edge, this far below the body's top; returns its bottom.
        private static float PinTopEdge(RectTransform rect, float topFromBodyTop)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -topFromBodyTop);
            return topFromBodyTop + rect.sizeDelta.y;
        }

        // ---- UI scene -------------------------------------------------------------------------

        /// <summary>Adds RunPerks (once) and the result panel's amber lines to the UI scene, and saves it.</summary>
        internal static void WireUiScene()
        {
            Scene scene = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            int layer = LayerMask.NameToLayer("UI");

            Canvas canvas = B.FindInScene<Canvas>(scene);
            ResultPanel result = B.FindInScene<ResultPanel>(scene);
            if (canvas == null || result == null)
            {
                Debug.LogError("The UI scene has no canvas or result panel; run the Alpha run frame builder first.");
                return;
            }

            // RunPerks: a level-run listener beside the HUD pieces in the persistent UI scene.
            RunPerks perks = B.FindInScene<RunPerks>(scene);
            if (perks == null)
            {
                var go = new GameObject(RunPerksName, typeof(RectTransform)) { layer = layer };
                go.transform.SetParent(canvas.transform, false);
                perks = go.AddComponent<RunPerks>();
            }

            // Result panel: the amber this run paid and where it came from, under the Home button.
            var resultSo = new SerializedObject(result);
            var panel = (GameObject)resultSo.FindProperty("_panel").objectReferenceValue;
            var title = (TMP_Text)resultSo.FindProperty("_title").objectReferenceValue;
            K.DestroyChild(panel.transform, AmberLineName);
            K.DestroyChild(panel.transform, BreakdownLineName);

            TextMeshProUGUI amber = K.Text(panel.transform, AmberLineName, "", 40, TextAlignmentOptions.Center,
                new Vector2(0f, -192f), new Vector2(1200f, 52f), layer);
            TextMeshProUGUI breakdown = K.Text(panel.transform, BreakdownLineName, "", 28, TextAlignmentOptions.Center,
                new Vector2(0f, -244f), new Vector2(1400f, 40f), layer);
            if (title != null)
            {
                amber.font = title.font;
                amber.color = title.color;
                breakdown.font = title.font;
                breakdown.color = title.color;
            }

            amber.fontStyle = FontStyles.Bold;
            resultSo.FindProperty("_amber").objectReferenceValue = amber;
            resultSo.FindProperty("_amberBreakdown").objectReferenceValue = breakdown;
            resultSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"UI scene: RunPerks on '{perks.gameObject.name}', result panel amber lines wired.");
        }

        // ---- Helpers --------------------------------------------------------------------------

        // Sky positions are 1920x1080 from the top left; the page's boxes are centred, y up.
        private static Vector2 SkyToLocal(Vector2 sky)
        {
            return new Vector2(sky.x - ReferenceCentre.x, ReferenceCentre.y - sky.y);
        }

        private static bool IsRoot(SkillNodeData node)
        {
            return node.Requires == null || node.Requires.Count == 0;
        }

        private static float LineInset(SkillNodeData node)
        {
            return IsRoot(node) ? RootLineInset : NodeLineInset;
        }

        private static Vector2 Centre(List<SkillNodeData> nodes)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (SkillNodeData node in nodes)
            {
                if (node != null)
                {
                    sum += SkyToLocal(node.SkyPosition);
                    count++;
                }
            }

            return count > 0 ? sum / count : Vector2.zero;
        }

        // The nearest point with even coordinates.
        private static Vector2 Even(Vector2 v)
        {
            return new Vector2(Mathf.Round(v.x / 2f) * 2f, Mathf.Round(v.y / 2f) * 2f);
        }

        private static float Bottom(List<SkillNodeData> nodes)
        {
            float bottom = float.MaxValue;
            foreach (SkillNodeData node in nodes)
            {
                if (node != null)
                {
                    bottom = Mathf.Min(bottom, SkyToLocal(node.SkyPosition).y);
                }
            }

            return bottom == float.MaxValue ? 0f : bottom;
        }

        // A full-size, centred box that only groups its children.
        private static RectTransform Layer(Transform parent, string name, int layer)
        {
            return K.NewRect(parent, name, layer, Vector2.zero, B.ReferenceResolution);
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color colour, int layer)
        {
            Button button = B.MakeButton(parent, name, label, layer);
            // A flat plate, never Unity's default button sprite; the chosen kingdom's kit button over it.
            var graphic = (Image)button.targetGraphic;
            graphic.sprite = null;
            graphic.type = Image.Type.Simple;
            graphic.color = colour;
            B.Anchor((RectTransform)button.transform, new Vector2(0.5f, 0.5f), position, size);
            // The arrow keys stay on the sky; these are for the mouse.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.color = DarkButtonText;
            text.fontStyle = FontStyles.Bold;
            KitDressing.Button(button);
            return button;
        }

        // A dark button with an amber outline and cream text, as in the mock. The button's own Image is the
        // amber outline (it takes the clicks); a plain child inset by the outline width is the fill, and
        // the colour states tint that fill (its base colour is white, so the tint is the colour shown).
        private static Button MakeOutlinedButton(Transform parent, string name, string label, Vector2 position, Vector2 size, int layer)
        {
            Button button = B.MakeButton(parent, name, label, layer);
            var outline = (Image)button.targetGraphic;
            outline.sprite = null;
            outline.type = Image.Type.Simple;
            outline.color = Amber;
            B.Anchor((RectTransform)button.transform, new Vector2(0.5f, 0.5f), position, size);

            Image fill = B.MakeImage(button.transform, "Fill", Color.white, layer);
            fill.raycastTarget = false;
            B.Stretch(fill.rectTransform, new Vector2(ButtonOutline, ButtonOutline));
            fill.transform.SetSiblingIndex(0);

            button.targetGraphic = fill;
            ColorBlock colours = button.colors;
            colours.normalColor = ButtonFill;
            colours.highlightedColor = ButtonFillHover;
            colours.selectedColor = ButtonFill;
            colours.pressedColor = ButtonFillPressed;
            colours.disabledColor = ButtonFillDisabled;
            colours.colorMultiplier = 1f;
            button.colors = colours;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.color = Cream;

            // In the chosen kingdom's kit the outline Image shows the kit's button and takes the hover pieces;
            // the dark fill goes, or it would cover the kit button. With no kit, the mock's look above stays.
            KitDressing.Image(outline, KitSlot.ButtonNormal);
            KitButton kitButton = button.gameObject.AddComponent<KitButton>();
            kitButton.SetKitTargetForBuilder(outline);
            KitHides hides = button.gameObject.AddComponent<KitHides>();
            hides.SetForBuilder(KitSlot.ButtonNormal, fill);
            KitDressing.Text(text, KitText.Role.Body, KitSlot.ButtonNormal);
            return button;
        }

        // The sky's three flat colours, sampled from sky_full.png in rows with no dither: black (rows 0-71 and
        // the ground), the night blue (rows 144-451) and the horizon purple (the band above the ground).
        internal static readonly Color SkyBlack = new Color32(0, 0, 0, 255);
        internal static readonly Color SkyNight = new Color32(13, 38, 86, 255);
        internal static readonly Color SkyHorizon = new Color32(40, 36, 92, 255);

        // Where the side bands change, in art rows from the top. The two dithered blends are cut at their
        // middle rows (72-120 black to blue, 452-500 blue to purple). The ground starts where each edge's
        // painted ground (the 1280-wide sky's outer columns) turns solid black: row 533 left, 534 right.
        internal const int SkyNightFromRow = 96;
        internal const int SkyHorizonFromRow = 476;
        internal const int SkyGroundFromRowLeft = 533;
        internal const int SkyGroundFromRowRight = 534;
        private const int SkyRows = 540;

        // The margin beside and below the sky. At the sides, past the 2560-wide sky (only on screens wider than
        // 21.3:9): solid bands of the sky's own flat colours (its outer columns are dithered, so stretching
        // them would draw stripes). Below: the sky's bottom row, which is plain black ground, stretched down.
        // All are children of the box, so they scale with it and line up with the painted rows.
        private static void BuildEdgeFills(RectTransform box, Sprite sky, int layer)
        {
            float halfX = SkySize.x / 2f;
            float halfY = SkySize.y / 2f;
            SideBands(box, "Edge Fill Left", -halfX - EdgeFillReach / 2f, SkyGroundFromRowLeft, layer);
            SideBands(box, "Edge Fill Right", halfX + EdgeFillReach / 2f, SkyGroundFromRowRight, layer);

            if (sky == null)
            {
                return;
            }

            Texture2D texture = sky.texture;
            Rect r = sky.textureRect;
            // A zero-height UV rect samples one pixel row (point filtered) at its centre.
            var bottomRow = new Rect(r.xMin / texture.width, (r.yMin + 0.5f) / texture.height, r.width / texture.width, 0f);
            EdgeFill(box, "Edge Fill Bottom", texture, bottomRow, new Vector2(0f, -halfY - EdgeFillReach / 2f), new Vector2(SkySize.x, EdgeFillReach), layer);
        }

        // One side's stack, top to bottom: black, night blue, horizon purple, ground black. Each band is a
        // plain Image (no sprite) spanning the art rows given, at 2 units a row.
        private static void SideBands(RectTransform box, string name, float centreX, int groundFromRow, int layer)
        {
            RectTransform side = K.NewRect(box, name, layer, new Vector2(centreX, 0f), new Vector2(EdgeFillReach, B.ReferenceResolution.y));
            Band(side, "Top", SkyBlack, 0, SkyNightFromRow, layer);
            Band(side, "Night", SkyNight, SkyNightFromRow, SkyHorizonFromRow, layer);
            Band(side, "Horizon", SkyHorizon, SkyHorizonFromRow, groundFromRow, layer);
            Band(side, "Ground", SkyBlack, groundFromRow, SkyRows, layer);
        }

        private static void Band(RectTransform side, string name, Color colour, int fromRow, int toRow, int layer)
        {
            Image band = B.MakeImage(side, name, colour, layer);
            band.raycastTarget = false;
            float top = B.ReferenceResolution.y / 2f - fromRow * 2f;
            float height = (toRow - fromRow) * 2f;
            B.Anchor(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, top - height / 2f), new Vector2(EdgeFillReach, height));
        }

        private static void EdgeFill(Transform box, string name, Texture2D texture, Rect uv, Vector2 position, Vector2 size, int layer)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
            go.transform.SetParent(box, false);
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.uvRect = uv;
            image.raycastTarget = false;
            B.Anchor(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
        }

        private static void SetList<T>(SerializedProperty list, List<T> items) where T : Object
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
