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
    /// or the Alpha run frame builder. Every sprite comes through <see cref="LoadArt"/>, so real art
    /// dropped into <c>Features/SkillTree/Art/</c> replaces the placeholders on the next run.
    /// Layout is for the 1920x1080 reference canvas; sky positions are measured from the top left.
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

        private static readonly Color Amber = new Color(0.91f, 0.64f, 0.24f, 1f);
        private static readonly Color Cream = new Color(1f, 0.93f, 0.78f, 1f);
        private static readonly Color BodyText = new Color(0.88f, 0.89f, 0.94f, 1f);
        private static readonly Color DimText = new Color(0.58f, 0.64f, 0.78f, 0.8f);
        private static readonly Color DimRing = new Color(0.42f, 0.50f, 0.66f, 0.35f);
        private static readonly Color DarkLine = new Color(0.32f, 0.38f, 0.55f, 0.35f);
        private static readonly Color BarColor = new Color(0.02f, 0.03f, 0.09f, 0.82f);
        private static readonly Color CardColor = new Color(0.04f, 0.06f, 0.14f, 0.95f);
        private static readonly Color QuietButton = new Color(0.86f, 0.84f, 0.78f, 1f);
        private static readonly Color DarkButtonText = new Color(0.12f, 0.08f, 0.04f, 1f);

        private static readonly Vector2 ReferenceCentre = new Vector2(960f, 540f);
        private const float NodeSize = 48f;
        private const float RootSize = 96f;
        private const float HitPadding = 14f;
        private const float LineThickness = 7f;
        private const float BarHeight = 84f;
        private static readonly Vector2 CardPosition = new Vector2(760f, -40f);
        private static readonly Vector2 CardSize = new Vector2(360f, 640f);

        // The sprites the page uses, loaded through LoadArt after the scene opens.
        private struct Art
        {
            public Sprite Sky, Moon, NodeRing, NodeFill, RootRing, RootFill, Glow, Line, AmberDrop, Panel;
        }

        [MenuItem("Tools/Hold the Hill/Skill Tree/Build Amber Sky Page")]
        private static void BuildMenu()
        {
            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.SkillTreeBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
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
            Debug.Log("Amber Sky built: Home has the skill tree page and its title button, UI has RunPerks and the result amber lines.");
        }

        /// <summary>
        /// The one art lookup: <c>Features/SkillTree/Art/&lt;name&gt;.png</c> when it exists (the approved
        /// art), otherwise the generated placeholder of the same name.
        /// </summary>
        internal static Sprite LoadArt(string name)
        {
            string path = ArtFolder + "/" + name + ".png";
            var real = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (real != null)
            {
                return real;
            }

            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                Debug.LogWarning($"{path} exists but holds no Sprite (import it as a Sprite); using the placeholder.");
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SkillTreePlaceholderArt.PathOf(name));
        }

        private static Art LoadAllArt()
        {
            return new Art
            {
                Sky = LoadArt(SkillTreePlaceholderArt.Sky),
                Moon = LoadArt(SkillTreePlaceholderArt.Moon),
                NodeRing = LoadArt(SkillTreePlaceholderArt.NodeRing),
                NodeFill = LoadArt(SkillTreePlaceholderArt.NodeFill),
                RootRing = LoadArt(SkillTreePlaceholderArt.RootRing),
                RootFill = LoadArt(SkillTreePlaceholderArt.RootFill),
                Glow = LoadArt(SkillTreePlaceholderArt.Glow),
                Line = LoadArt(SkillTreePlaceholderArt.Line),
                AmberDrop = LoadArt(SkillTreePlaceholderArt.AmberDrop),
                Panel = LoadArt(SkillTreePlaceholderArt.Panel),
            };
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
            Art art = LoadAllArt();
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
                Debug.LogError("The Home scene has no HomeScreen; run Build Home Screen first.");
                return false;
            }

            int layer = LayerMask.NameToLayer("UI");
            var screenSo = new SerializedObject(screen);
            var titlePage = (GameObject)screenSo.FindProperty("_titlePage").objectReferenceValue;
            var quit = (Button)screenSo.FindProperty("_quit").objectReferenceValue;
            Transform root = screen.transform;

            K.DestroyChild(root, PageName);
            K.DestroyChild(titlePage.transform, TitleButtonName);
            K.DestroyChild(titlePage.transform, TitleCounterName);

            // Title page: the Amber Sky button in the row between Kingdom and Quit, the amber beside it.
            Button button = B.MakeButton(titlePage.transform, TitleButtonName, UiStrings.AmberSky, layer);
            B.Anchor((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), B.MenuButtonSize);
            button.transform.SetSiblingIndex(quit.transform.GetSiblingIndex());

            RectTransform counter = K.NewRect(titlePage.transform, TitleCounterName, layer, new Vector2(330f, -220f), new Vector2(300f, 56f));
            Image counterDrop = K.Picture(counter, "Drop", art.AmberDrop, new Vector2(-128f, 0f), new Vector2(34f, 34f), layer);
            counterDrop.color = Amber;
            TextMeshProUGUI counterText = K.Text(counter, "Text", "", 32, TextAlignmentOptions.MidlineLeft, new Vector2(22f, 0f), new Vector2(256f, 56f), layer);
            counterText.color = Amber;
            counterText.fontStyle = FontStyles.Bold;

            SkillTreePage page = BuildPage(root, catalogue, roster, unlockSound, art, layer);

            screenSo.FindProperty("_skillTreePage").objectReferenceValue = page;
            screenSo.FindProperty("_skillTreeButton").objectReferenceValue = button;
            screenSo.FindProperty("_amberCounter").objectReferenceValue = counterText;
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            page.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Home: Amber Sky page with {page.GetComponentsInChildren<SkillNodeView>(true).Length} nodes, title button and amber counter wired.");
            return true;
        }

        private static SkillTreePage BuildPage(Transform root, SkillTreeCatalogue catalogue, KingdomRoster roster, SoundEffectSO unlockSound, Art art, int layer)
        {
            RectTransform pageRoot = B.EnsureStretchedChild(root, PageName, layer);

            // The sky fills the whole screen, behind the 1920x1080 box that shrinks to fit.
            Image sky = B.MakeImage(pageRoot, "Sky", Color.white, layer);
            sky.sprite = art.Sky;
            B.Stretch(sky.rectTransform, Vector2.zero);

            RectTransform content = K.NewRect(pageRoot, "Content", layer, Vector2.zero, B.ReferenceResolution);
            content.gameObject.AddComponent<UiFitBox>();

            Image moon = K.Picture(content, "Moon", art.Moon, new Vector2(835f, 385f), new Vector2(160f, 160f), layer);
            moon.color = new Color(1f, 1f, 1f, 0.42f);

            // ---- Constellations ----
            var nodes = new List<SkillNodeView>();
            RectTransform sky2 = Layer(content, "Constellations", layer);

            RectTransform trunk = Layer(sky2, "Trunk", layer);
            BuildTree(trunk, catalogue.Trunk.Nodes, Amber, art, layer, nodes);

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
                BuildTree(group, crown.Nodes, crown.BranchColour, art, layer, nodes);
                crownGroups.Add(group.gameObject);
                crownIds.Add(crown.Id);
            }

            Vector2 crownCentre = pattern != null ? Centre(pattern.Nodes) : SkyToLocal(new Vector2(300f, 260f));
            float crownBottom = pattern != null ? Bottom(pattern.Nodes) : crownCentre.y - 110f;
            GameObject uncharted = BuildUncharted(sky2, pattern, crownCentre, art, layer);

            Image crownCrest = K.Picture(sky2, "Crown Crest", null, crownCentre, new Vector2(72f, 72f), layer);
            TextMeshProUGUI crownName = K.Text(sky2, "Crown Name", "", 30, TextAlignmentOptions.Center,
                new Vector2(crownCentre.x, crownBottom - 52f), new Vector2(360f, 44f), layer);
            crownName.fontStyle = FontStyles.Bold;

            // ---- Top bar ----
            Image bar = B.MakeImage(content, "Top Bar", BarColor, layer);
            B.Anchor(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, ReferenceCentre.y - BarHeight / 2f), new Vector2(B.ReferenceResolution.x, BarHeight));
            Image barEdge = K.Picture(bar.transform, "Edge", art.Line, new Vector2(0f, -BarHeight / 2f), new Vector2(B.ReferenceResolution.x, 3f), layer);
            barEdge.preserveAspect = false;
            barEdge.color = new Color(Amber.r, Amber.g, Amber.b, 0.45f);

            RectTransform amberCounter = K.NewRect(bar.transform, "Amber", layer, new Vector2(-770f, 0f), new Vector2(320f, 64f));
            Image barDrop = K.Picture(amberCounter, "Drop", art.AmberDrop, new Vector2(-138f, 0f), new Vector2(40f, 40f), layer);
            barDrop.color = Amber;
            TextMeshProUGUI amberCount = K.Text(amberCounter, "Count", "", 40, TextAlignmentOptions.MidlineLeft, new Vector2(24f, 0f), new Vector2(260f, 64f), layer);
            amberCount.color = Amber;
            amberCount.fontStyle = FontStyles.Bold;

            Image kingdomCrest = K.Picture(bar.transform, "Kingdom Crest", null, new Vector2(-545f, 0f), new Vector2(56f, 56f), layer);

            TextMeshProUGUI title = K.Text(bar.transform, "Title", UiStrings.AmberSky, 48, TextAlignmentOptions.Center, Vector2.zero, new Vector2(640f, 72f), layer);
            title.color = Cream;
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 6f;

            Button refundAll = MakeButton(bar.transform, "Refund All", UiStrings.RefundAll, new Vector2(560f, 0f), new Vector2(260f, 60f), QuietButton, layer);
            Button back = MakeButton(bar.transform, "Back", UiStrings.Back, new Vector2(830f, 0f), new Vector2(200f, 60f), QuietButton, layer);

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
        private static void BuildTree(RectTransform group, List<SkillNodeData> treeNodes, Color colour, Art art, int layer, List<SkillNodeView> views)
        {
            RectTransform lines = Layer(group, "Lines", layer);
            foreach (SkillNodeData node in treeNodes)
            {
                if (node == null)
                {
                    continue;
                }

                bool isRoot = node.Requires == null || node.Requires.Count == 0;
                var nodeLines = new List<Image>();
                if (node.Requires != null)
                {
                    foreach (SkillNodeData requirement in node.Requires)
                    {
                        nodeLines.Add(requirement != null ? MakeLine(lines, node, requirement, art, DarkLine, layer) : null);
                    }
                }

                views.Add(MakeNode(group, node, colour, isRoot, nodeLines, art, layer));
            }
        }

        private static SkillNodeView MakeNode(Transform parent, SkillNodeData node, Color colour, bool isRoot, List<Image> lines, Art art, int layer)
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

            Image selection = K.Picture(rect, "Selection", isRoot ? art.RootRing : art.NodeRing, Vector2.zero, Vector2.one * size * 1.42f, layer);
            selection.enabled = false;

            RectTransform body = K.NewRect(rect, "Body", layer, Vector2.zero, new Vector2(size, size));
            Image glow = K.Picture(body, "Glow", art.Glow, Vector2.zero, Vector2.one * size * 2.4f, layer);
            glow.color = new Color(colour.r, colour.g, colour.b, 0.4f);
            Image fill = K.Picture(body, "Fill", isRoot ? art.RootFill : art.NodeFill, Vector2.zero, new Vector2(size, size), layer);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.color = new Color(0f, 0f, 0f, 0.35f);
            Image ring = K.Picture(body, "Ring", isRoot ? art.RootRing : art.NodeRing, Vector2.zero, new Vector2(size, size), layer);
            ring.color = DimRing;
            Image icon = K.Picture(body, "Icon", null, Vector2.zero, Vector2.one * (isRoot ? 48f : 26f), layer);
            icon.enabled = false;
            TextMeshProUGUI cost = K.Text(body, "Cost", node.Cost.ToString(), isRoot ? 34 : 22, TextAlignmentOptions.Center, Vector2.zero, new Vector2(size, size), layer);
            cost.fontStyle = FontStyles.Bold;

            var view = rect.gameObject.AddComponent<SkillNodeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_node").objectReferenceValue = node;
            so.FindProperty("_selectable").objectReferenceValue = selectable;
            so.FindProperty("_body").objectReferenceValue = body;
            so.FindProperty("_glow").objectReferenceValue = glow;
            so.FindProperty("_ring").objectReferenceValue = ring;
            so.FindProperty("_fill").objectReferenceValue = fill;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_selection").objectReferenceValue = selection;
            so.FindProperty("_cost").objectReferenceValue = cost;
            so.FindProperty("_colour").colorValue = colour;
            SetList(so.FindProperty("_lines"), lines);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // A stretched strip from a node's edge to its requirement's edge.
        private static Image MakeLine(Transform parent, SkillNodeData from, SkillNodeData to, Art art, Color colour, int layer)
        {
            return MakeLine(parent, $"Line {from.Id} to {to.Id}", from.SkyPosition, Radius(from), to.SkyPosition, Radius(to), art, colour, layer);
        }

        private static Image MakeLine(Transform parent, string name, Vector2 skyFrom, float insetFrom, Vector2 skyTo, float insetTo, Art art, Color colour, int layer)
        {
            Vector2 a = SkyToLocal(skyFrom);
            Vector2 b = SkyToLocal(skyTo);
            Vector2 offset = b - a;
            float length = offset.magnitude;
            Vector2 direction = length > 0.001f ? offset / length : Vector2.right;
            float shown = Mathf.Max(0f, length - insetFrom - insetTo);

            Image line = B.MakeImage(parent, name, colour, layer);
            line.sprite = art.Line;
            line.raycastTarget = false;
            B.Anchor(line.rectTransform, new Vector2(0.5f, 0.5f), a + direction * (insetFrom + shown / 2f), new Vector2(shown, LineThickness));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            return line;
        }

        // The dim stand-in for a crown: the crown shape as faint rings and lines, and "Uncharted".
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
                            MakeLine(lines, node, requirement, art, DarkLine, layer);
                        }
                    }
                }

                foreach (SkillNodeData node in pattern.Nodes)
                {
                    if (node == null)
                    {
                        continue;
                    }

                    Vector2 position = SkyToLocal(node.SkyPosition);
                    Image hollow = K.Picture(group, "Star " + node.Id, art.NodeFill, position, new Vector2(NodeSize, NodeSize), layer);
                    hollow.color = new Color(0f, 0f, 0f, 0.35f);
                    Image ring = K.Picture(group, "Ring " + node.Id, art.NodeRing, position, new Vector2(NodeSize, NodeSize), layer);
                    ring.color = DimRing;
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
            B.Anchor(frame.rectTransform, new Vector2(0.5f, 0.5f), CardPosition, CardSize);

            Image body = B.MakeImage(frame.transform, "Body", CardColor, layer);
            body.sprite = art.Panel;
            body.type = Image.Type.Sliced;
            B.Stretch(body.rectTransform, new Vector2(3f, 3f));
            Transform c = body.transform;

            float top = CardSize.y / 2f;
            Image accent = K.Picture(c, "Accent", art.Line, new Vector2(0f, top - 22f), new Vector2(CardSize.x - 60f, 4f), layer);
            accent.preserveAspect = false;

            TextMeshProUGUI tree = K.Text(c, "Tree", "", 22, TextAlignmentOptions.Center, new Vector2(0f, top - 50f), new Vector2(320f, 30f), layer);
            tree.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tree.characterSpacing = 8f;

            TextMeshProUGUI name = K.Text(c, "Name", "", 36, TextAlignmentOptions.Center, new Vector2(0f, top - 96f), new Vector2(320f, 52f), layer);
            name.fontStyle = FontStyles.Bold;
            name.color = Cream;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 24;
            name.fontSizeMax = 36;

            Image divider = K.Picture(c, "Divider", art.Line, new Vector2(0f, top - 134f), new Vector2(260f, 3f), layer);
            divider.preserveAspect = false;
            divider.color = new Color(Amber.r, Amber.g, Amber.b, 0.35f);

            TextMeshProUGUI description = K.Text(c, "Description", "", 27, TextAlignmentOptions.Top, new Vector2(0f, top - 240f), new Vector2(316f, 190f), layer);
            description.textWrappingMode = TextWrappingModes.Normal;
            description.color = BodyText;
            description.lineSpacing = 6f;

            RectTransform costRow = K.NewRect(c, "Cost", layer, new Vector2(0f, -62f), new Vector2(300f, 48f));
            Image costDrop = K.Picture(costRow, "Drop", art.AmberDrop, new Vector2(-72f, 0f), new Vector2(34f, 34f), layer);
            costDrop.color = Amber;
            TextMeshProUGUI cost = K.Text(costRow, "Text", "", 32, TextAlignmentOptions.MidlineLeft, new Vector2(40f, 0f), new Vector2(190f, 48f), layer);
            cost.color = Amber;
            cost.fontStyle = FontStyles.Bold;

            TextMeshProUGUI status = K.Text(c, "Status", "", 24, TextAlignmentOptions.Center, new Vector2(0f, -128f), new Vector2(316f, 64f), layer);
            status.textWrappingMode = TextWrappingModes.Normal;

            Button action = MakeButton(c, "Action", UiStrings.Buy, new Vector2(0f, -230f), new Vector2(300f, 76f), Amber, layer);

            SkillNodeCard card = frame.gameObject.AddComponent<SkillNodeCard>();
            var so = new SerializedObject(card);
            so.FindProperty("_accent").objectReferenceValue = accent;
            so.FindProperty("_tree").objectReferenceValue = tree;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_description").objectReferenceValue = description;
            so.FindProperty("_cost").objectReferenceValue = cost;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_action").objectReferenceValue = action;
            so.FindProperty("_actionLabel").objectReferenceValue = action.GetComponentInChildren<TMP_Text>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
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

        private static float Radius(SkillNodeData node)
        {
            bool isRoot = node.Requires == null || node.Requires.Count == 0;
            return (isRoot ? RootSize : NodeSize) / 2f + 4f;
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
            ((Image)button.targetGraphic).color = colour;
            B.Anchor((RectTransform)button.transform, new Vector2(0.5f, 0.5f), position, size);
            // The arrow keys stay on the sky; these are for the mouse.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.color = DarkButtonText;
            text.fontStyle = FontStyles.Bold;
            return button;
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
