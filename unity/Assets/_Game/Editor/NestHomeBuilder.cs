using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Home;
using Nilly.GameUiKit;
using Nilly.GameUiKit.EditorTools;
using Nilly.GameUiKit.UGui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Builds the nest home screen: the <c>Home</c> scene (the nest picture with one clickable shape per room,
    /// a pixel-perfect camera, and the game UI kit's root on top), the import settings of the nest art, and the
    /// settings objects in Bootstrap. Every step finds what exists and fills in only what is missing or
    /// different, so a second run changes nothing.
    /// </summary>
    /// <remarks>
    /// Room screens come with Task 6, hotspot input and the camera glide with Task 7, ants and flickering
    /// lanterns with Task 8. The nest's lanterns and its small Queen are part of <c>Nest_View.png</c> for now.
    /// </remarks>
    public static class NestHomeBuilder
    {
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";
        private const string PrefabEnvironmentPath = "Packages/com.nilly.gameuikit/Prefabs/PrefabEnvironment.unity";
        private const string SettingsObjectName = "Settings";

        private const string ArtFolder = "Assets/_Game/Features/Home/Art";
        private const string RoomsJsonPath = ArtFolder + "/rooms.json";
        private const string NestViewPath = ArtFolder + "/Nest_View.png";

        private const string KitPrefabs = "Packages/com.nilly.gameuikit/Prefabs";
        private const string SettingsPrefabPath = KitPrefabs + "/SettingsScreen.prefab";
        private const string PopupPrefabPath = KitPrefabs + "/Popup.prefab";
        private const string ToastsPrefabPath = KitPrefabs + "/Toasts.prefab";
        private const string SkinPath = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/HoldTheHill.asset";

        // Object names in Home.unity.
        private const string CameraName = "Home Camera";
        private const string WorldName = "Nest World";
        private const string NestViewName = "Nest View";
        private const string GlowName = "Glow";
        private const string LabelAnchorName = "Label Anchor";
        private const string KitCanvasName = "Kit Canvas";
        private const string NestScreenName = "Nest";
        private const string PanelName = "Panel";
        private const string SettingsName = "SettingsScreen";
        private const string PopupName = "Popup";
        private const string ToastsName = "Toasts";

        // The old two-page menu (title page, level select), removed from an older Home.unity.
        private const string OldCanvasName = "Canvas";
        private const string OldHomeScreenName = "Home Screen";

        // Draw order on the Default sorting layer (the project has no other): the picture, then room glows.
        // 1-19 are free for Task 8's ants and lanterns, which walk over the picture and under the glow.
        private const int NestPictureOrder = 0;
        private const int GlowOrder = 20;

        // The camera shows the 640x360 picture whole: 360 / 2 / 32 units. The Pixel Perfect Camera sets the
        // same size in Play; the builder sets it too so the Scene and Game views match before Play.
        private const int ReferenceWidth = 640;
        private const int ReferenceHeight = 360;
        private const float CameraSize = ReferenceHeight / 2f / NestRoomsJson.PixelsPerUnit;

        // The letterbox and any area around the picture: the darkest soil brown of the art's palette (#352517).
        private static readonly Color32 EarthBackground = new Color32(0x35, 0x25, 0x17, 0xFF);

        private const int UiLayer = 5;

        [MenuItem("Tools/Hold the Hill/Build Nest Home")]
        private static void BuildMenu()
        {
            Build();
            WireBootstrap();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.NestHomeBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            BuildMenu();
        }

        /// <summary>Imports the nest art and builds the Home scene. Makes Home.unity if it is missing.</summary>
        public static void Build()
        {
            Dictionary<string, object> rooms = ReadRooms();
            ImportArt(rooms);

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HomeScenePath) == null)
            {
                Scene fresh = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(fresh, HomeScenePath);
                Debug.Log($"Made {HomeScenePath}.");
            }

            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);

            // Assets are loaded after OpenScene: opening a scene can unload loose ScriptableObjects.
            RemoveOldHome(scene);
            EnsureCamera(scene);
            EnsureNestWorld(scene, rooms);
            EnsureKitRoot(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Nest home built: Home Camera, Nest World (picture + 4 rooms), Kit Canvas (Nest, Settings, Popup, Toasts).");
        }

        // ---- Art ------------------------------------------------------------------------------

        private static Dictionary<string, object> ReadRooms()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(RoomsJsonPath);
            if (json == null)
            {
                throw new FileNotFoundException("The nest art's layout file is missing: " + RoomsJsonPath);
            }
            return NestRoomsJson.Object(NestRoomsJson.Parse(json.text), "the file");
        }

        // Pixel art (UNITY_RULES 24): 32 per unit, Point filter, no compression, no mipmaps. The 640x360
        // pictures are single sprites; the animation sheets are cut into the frames rooms.json gives.
        private static void ImportArt(Dictionary<string, object> rooms)
        {
            foreach (string path in Directory.GetFiles(ArtFolder, "*.png"))
            {
                string file = Path.GetFileName(path);
                if (file == "Nest_View.png" || file.StartsWith("Room_", StringComparison.Ordinal))
                {
                    ImportSingle(ArtFolder + "/" + file);
                }
            }

            Dictionary<string, object> sheets = NestRoomsJson.Object(NestRoomsJson.Get(rooms, "sheets", "the file"), "sheets");
            foreach (KeyValuePair<string, object> entry in sheets)
            {
                Dictionary<string, object> sheet = NestRoomsJson.Object(entry.Value, entry.Key);
                List<object> frame = NestRoomsJson.Array(NestRoomsJson.Get(sheet, "frame", entry.Key), entry.Key + " frame");
                int width = (int)NestRoomsJson.Number(frame[0], entry.Key);
                int height = (int)NestRoomsJson.Number(frame[1], entry.Key);
                int count = (int)NestRoomsJson.Number(NestRoomsJson.Get(sheet, "frames", entry.Key), entry.Key);
                ImportSheet(ArtFolder + "/" + entry.Key, width, height, count);
            }
        }

        private static bool SetPixelArtSettings(TextureImporter importer, SpriteImportMode mode)
        {
            if (importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == mode
                && Mathf.Approximately(importer.spritePixelsPerUnit, NestRoomsJson.PixelsPerUnit)
                && importer.filterMode == FilterMode.Point
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && !importer.mipmapEnabled)
            {
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = NestRoomsJson.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return true;
        }

        private static void ImportSingle(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Not a texture: " + path);
                return;
            }
            if (SetPixelArtSettings(importer, SpriteImportMode.Single))
            {
                Debug.Log($"{path}: import settings set (sprite, 32 per unit, Point, uncompressed, no mipmaps).");
            }
        }

        // One row of equal frames, left to right, named <file>_0, <file>_1, ...
        private static void ImportSheet(string path, int frameWidth, int frameHeight, int frames)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Sprite sheet missing: " + path);
                return;
            }
            bool settingsChanged = SetPixelArtSettings(importer, SpriteImportMode.Multiple);

            // The data provider reads the import mode when it is made, so it comes after the settings.
            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width < frameWidth * frames || height < frameHeight)
            {
                Debug.LogError($"{path} is {width}x{height}, too small for {frames} frames of {frameWidth}x{frameHeight}.");
                return;
            }

            string baseName = Path.GetFileNameWithoutExtension(path);
            SpriteRect[] current = provider.GetSpriteRects();
            var wanted = new SpriteRect[frames];
            for (int i = 0; i < frames; i++)
            {
                string name = baseName + "_" + i;
                SpriteRect existing = Array.Find(current, r => r.name == name);
                wanted[i] = new SpriteRect
                {
                    name = name,
                    rect = new Rect(i * frameWidth, height - frameHeight, frameWidth, frameHeight),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = existing != null ? existing.spriteID : StableId(path + "/" + name),
                };
            }

            if (SameRects(current, wanted))
            {
                if (settingsChanged)
                {
                    Debug.Log($"{path}: import settings set; {frames} frames kept.");
                }
                return;
            }

            provider.SetSpriteRects(wanted);
            provider.Apply();
            importer.SaveAndReimport();
            Debug.Log($"{path}: cut into {frames} frames of {frameWidth}x{frameHeight}.");
        }

        private static bool SameRects(SpriteRect[] current, SpriteRect[] wanted)
        {
            if (current.Length != wanted.Length)
            {
                return false;
            }
            foreach (SpriteRect want in wanted)
            {
                SpriteRect match = Array.Find(current, c => c.name == want.name);
                if (match == null || match.rect != want.rect || match.alignment != want.alignment)
                {
                    return false;
                }
            }
            return true;
        }

        // A sprite id made from its path and name, so a rebuilt sheet gets the same ids.
        private static GUID StableId(string text)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(text));
                var hex = new StringBuilder(32);
                foreach (byte b in hash)
                {
                    hex.Append(b.ToString("x2"));
                }
                return new GUID(hex.ToString());
            }
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new FileNotFoundException("No sprite at " + path);
            }
            return sprite;
        }

        // ---- The old home -----------------------------------------------------------------------

        // The Alpha home was a canvas named "Canvas" holding only "Home Screen" (title page and level select).
        private static void RemoveOldHome(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == OldHomeScreenName)
                {
                    Object.DestroyImmediate(root);
                    Debug.Log("Removed the old Home Screen.");
                    continue;
                }

                Transform oldScreen = root.transform.Find(OldHomeScreenName);
                if (oldScreen == null)
                {
                    continue;
                }

                if (root.name == OldCanvasName)
                {
                    Object.DestroyImmediate(root);
                    Debug.Log("Removed the old home canvas and its Home Screen.");
                }
                else
                {
                    Object.DestroyImmediate(oldScreen.gameObject);
                    Debug.Log($"Removed the old Home Screen from {root.name}.");
                }
            }
        }

        // ---- Camera -----------------------------------------------------------------------------

        // From z = -10 like the level cameras. Hotspots get pointer events through the camera's
        // Physics2DRaycaster; the UI scene's EventSystem is the only one, so Home adds none.
        private static void EnsureCamera(Scene scene)
        {
            GameObject go = FindRoot(scene, CameraName);
            if (go == null)
            {
                Camera any = AlphaRunFrameBuilder.FindInScene<Camera>(scene);
                go = any != null ? any.gameObject : new GameObject(CameraName);
            }
            go.name = CameraName;
            go.tag = "MainCamera";
            go.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);

            Camera camera = Ensure<Camera>(go);
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = EarthBackground;
            // The Pixel Perfect Camera runs in edit mode too: its Awake, on opening the scene, crops the
            // viewport to whatever window the Editor has (in batch, 0.125 / 0.75). It sets the crop again
            // every frame in Play, so the scene keeps the full viewport and two runs save the same file.
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            Ensure<AudioListener>(go);
            Ensure<UniversalAdditionalCameraData>(go);

            PixelPerfectCamera pixelPerfect = Ensure<PixelPerfectCamera>(go);
            pixelPerfect.assetsPPU = NestRoomsJson.PixelsPerUnit;
            pixelPerfect.refResolutionX = ReferenceWidth;
            pixelPerfect.refResolutionY = ReferenceHeight;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.Letterbox;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.None;

            Ensure<Physics2DRaycaster>(go);
            go.transform.SetSiblingIndex(0);
        }

        // ---- Nest world ---------------------------------------------------------------------------

        // The picture centred on the origin, and one hotspot per room. A hotspot sits at the origin too, so its
        // collider points and its glow (a 640x360 overlay lined up with the picture) need no offset.
        private static void EnsureNestWorld(Scene scene, Dictionary<string, object> rooms)
        {
            GameObject world = FindRoot(scene, WorldName);
            if (world == null)
            {
                world = new GameObject(WorldName);
            }
            ResetTransform(world.transform);
            world.transform.SetSiblingIndex(1);

            GameObject view = EnsureChild(world.transform, NestViewName, 0);
            ResetTransform(view.transform);
            SpriteRenderer picture = Ensure<SpriteRenderer>(view);
            picture.sprite = LoadSprite(NestViewPath);
            picture.sortingLayerID = 0;
            picture.sortingOrder = NestPictureOrder;

            Dictionary<string, object> nest = NestRoomsJson.Object(NestRoomsJson.Get(rooms, "Nest_View", "the file"), "Nest_View");
            Dictionary<string, object> roomList = NestRoomsJson.Object(NestRoomsJson.Get(nest, "rooms", "Nest_View"), "Nest_View.rooms");

            int sibling = 1;
            foreach (NestRoom room in (NestRoom[])Enum.GetValues(typeof(NestRoom)))
            {
                string key = room.ToString();
                Dictionary<string, object> data = NestRoomsJson.Object(NestRoomsJson.Get(roomList, key, "Nest_View.rooms"), key);
                EnsureHotspot(world.transform, room, data, sibling++);
            }
        }

        private static void EnsureHotspot(Transform world, NestRoom room, Dictionary<string, object> data, int sibling)
        {
            string key = room.ToString();
            GameObject go = EnsureChild(world, key, sibling);
            ResetTransform(go.transform);

            PolygonCollider2D shape = Ensure<PolygonCollider2D>(go);
            shape.isTrigger = true;
            shape.points = NestRoomsJson.Polygon(NestRoomsJson.Get(data, "outline", key), key + " outline");
            NestRoomHotspot hotspot = Ensure<NestRoomHotspot>(go);

            GameObject glowObject = EnsureChild(go.transform, GlowName, 0);
            ResetTransform(glowObject.transform);
            SpriteRenderer glow = Ensure<SpriteRenderer>(glowObject);
            glow.sprite = LoadSprite(ArtFolder + "/" + (string)NestRoomsJson.Get(data, "glow", key));
            glow.sortingLayerID = 0;
            glow.sortingOrder = GlowOrder;
            glow.enabled = false;

            GameObject anchor = EnsureChild(go.transform, LabelAnchorName, 1);
            Vector2 at = NestRoomsJson.Point(NestRoomsJson.Get(data, "label_anchor", key), key + " label_anchor");
            anchor.transform.SetLocalPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.identity);
            anchor.transform.localScale = Vector3.one;

            Fields(hotspot, ("_room", room), ("_glow", glow), ("_labelAnchor", anchor.transform));
        }

        // ---- Kit root -----------------------------------------------------------------------------

        // The game UI kit's root, per its Hold the Hill wiring checklist (kit LEDGER, "Where to pick up"): one
        // canvas with the pixel scaler, the one screen host of the scene, the nest as the bottom screen, and the
        // kit's Settings, popup and toast prefabs.
        private static void EnsureKitRoot(Scene scene)
        {
            GameObject canvasObject = FindRoot(scene, KitCanvasName);
            if (canvasObject == null)
            {
                canvasObject = new GameObject(KitCanvasName, typeof(RectTransform));
            }
            canvasObject.layer = UiLayer;
            canvasObject.transform.SetSiblingIndex(2);

            Canvas canvas = Ensure<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler canvasScaler = Ensure<CanvasScaler>(canvasObject);
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            canvasScaler.referencePixelsPerUnit = NestRoomsJson.PixelsPerUnit;
            Ensure<GraphicRaycaster>(canvasObject);
            UiPixelCanvasScaler pixelScaler = Ensure<UiPixelCanvasScaler>(canvasObject);

            Fields(Ensure<UiInputMode>(canvasObject),
                ("_navigate", KitEditorAssets.Action("Navigate")), ("_submit", KitEditorAssets.Action("Submit")),
                ("_cancel", KitEditorAssets.Action("Cancel")), ("_previousTab", KitEditorAssets.Action("PreviousTab")),
                ("_nextTab", KitEditorAssets.Action("NextTab")), ("_point", KitEditorAssets.Action("Point")),
                ("_click", KitEditorAssets.Action("Click")));

            // Back on the nest must not close the nest: _backClosesRoot is off and the game answers BackAtRoot
            // (Task 7). _settings stays empty: the SettingsHost lives in Bootstrap, NestSettingsLink sets it.
            UiScreenHost host = Ensure<UiScreenHost>(canvasObject);
            Fields(host, ("_cancel", KitEditorAssets.Action("Cancel")), ("_previousTab", KitEditorAssets.Action("PreviousTab")),
                ("_nextTab", KitEditorAssets.Action("NextTab")), ("_settings", null), ("_backClosesRoot", false));

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
            if (skin == null)
            {
                throw new FileNotFoundException("The kit's Hold the Hill skin is missing: " + SkinPath);
            }

            EnsureNestScreen(canvasObject.transform, skin);

            // Screens are siblings under the canvas; only the bottom one (the nest) is active at load.
            GameObject settings = EnsureInstance(SettingsPrefabPath, canvasObject.transform, SettingsName, 1);
            GameObject popup = EnsureInstance(PopupPrefabPath, canvasObject.transform, PopupName, 2);
            GameObject toasts = EnsureInstance(ToastsPrefabPath, canvasObject.transform, ToastsName, 3);

            SettingsScreen settingsScreen = settings.GetComponent<SettingsScreen>();
            Fields(settingsScreen, ("_host", null), ("_scaler", pixelScaler), ("_resetPopup", popup.GetComponent<UiPopup>()),
                ("_hiddenRows", GameSettingsBridge.HiddenRows));
            SetActive(settings, false);
            SetActive(popup, false);
            SetActive(toasts, true);

            Fields(host, ("_toasts", toasts.GetComponent<UiToasts>()));

            Fields(Ensure<NestSettingsLink>(canvasObject),
                ("_screenHost", host), ("_settingsScreen", settingsScreen), ("_scaler", pixelScaler));
        }

        // The nest is the bottom screen: CanvasGroup, UiScreen (Screen) and UiTransition as the checklist asks, but
        // NO full-window HitArea (ruling K16). A full-window raycast target here would take every click before
        // the camera's Physics2DRaycaster reaches the room hotspots. Room screens and popups keep their HitArea,
        // and that is what blocks the nest while one of them is open.
        private static void EnsureNestScreen(Transform canvas, UiSkin skin)
        {
            GameObject nest = EnsureChild(canvas, NestScreenName, 0);
            nest.layer = UiLayer;
            var rect = EnsureRect(nest);
            Stretch(rect);

            CanvasGroup group = Ensure<CanvasGroup>(nest);
            UiScreen screen = Ensure<UiScreen>(nest);
            Fields(screen, ("_firstSelected", null), ("_kind", ScreenKind.Screen));

            // The transition's panel: empty for now (the title is part of the nest picture).
            GameObject panelObject = EnsureChild(nest.transform, PanelName, 0);
            panelObject.layer = UiLayer;
            RectTransform panel = EnsureRect(panelObject);
            Stretch(panel);

            Fields(Ensure<UiTransition>(nest), ("_group", group), ("_panel", panel), ("_skin", skin));
            nest.SetActive(true);
        }

        // ---- Bootstrap --------------------------------------------------------------------------

        /// <summary>Adds SettingsHost and GameSettingsBridge to Bootstrap if missing and wires the bridge.</summary>
        public static void WireBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);

            SettingsHost host = Object.FindAnyObjectByType<SettingsHost>();
            GameSettingsBridge bridge = Object.FindAnyObjectByType<GameSettingsBridge>();
            AudioManager audio = Object.FindAnyObjectByType<AudioManager>();
            if (audio == null)
            {
                Debug.LogError("Bootstrap has no AudioManager; the settings bridge has nothing to drive. Nothing saved: fix Bootstrap and rerun.");
                return;
            }

            GameObject holder = host != null ? host.gameObject : bridge != null ? bridge.gameObject : new GameObject(SettingsObjectName);
            if (host == null)
            {
                host = holder.AddComponent<SettingsHost>();
            }
            if (bridge == null)
            {
                bridge = holder.AddComponent<GameSettingsBridge>();
            }

            var so = new SerializedObject(bridge);
            so.FindProperty("_host").objectReferenceValue = host;
            so.FindProperty("_audio").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EnsurePrefabEnvironment();
        }

        // Prefab Mode opens UI prefabs in the kit's environment scene (32 pixels per unit, not Unity's 100).
        // Writes ProjectSettings/EditorSettings.asset (kit wiring checklist, item 8).
        private static void EnsurePrefabEnvironment()
        {
            var environment = AssetDatabase.LoadAssetAtPath<SceneAsset>(PrefabEnvironmentPath);
            if (environment == null)
            {
                Debug.LogError("Kit prefab environment scene is missing: " + PrefabEnvironmentPath);
                return;
            }
            if (EditorSettings.prefabUIEnvironment != environment)
            {
                EditorSettings.prefabUIEnvironment = environment;
                AssetDatabase.SaveAssets();
            }
        }

        // ---- Find or create ---------------------------------------------------------------------

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }
            return null;
        }

        // A plain child by name (not a prefab instance), made if missing, at the given place among its siblings.
        private static GameObject EnsureChild(Transform parent, string name, int sibling)
        {
            GameObject found = null;
            foreach (Transform child in parent)
            {
                if (child.name == name && !PrefabUtility.IsPartOfPrefabInstance(child))
                {
                    found = child.gameObject;
                    break;
                }
            }

            if (found == null)
            {
                found = new GameObject(name);
                found.transform.SetParent(parent, false);
            }
            found.transform.SetSiblingIndex(sibling);
            return found;
        }

        // An instance of a kit prefab by name, made if missing. Its links to the scene are overrides.
        private static GameObject EnsureInstance(string prefabPath, Transform parent, string name, int sibling)
        {
            GameObject instance = null;
            foreach (Transform child in parent)
            {
                if (child.name == name
                    && PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject)
                    && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject) == prefabPath)
                {
                    instance = child.gameObject;
                    break;
                }
            }

            if (instance == null)
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(KitEditorAssets.Require<GameObject>(prefabPath), parent);
                instance.name = name;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }
            instance.transform.SetSiblingIndex(sibling);
            return instance;
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static RectTransform EnsureRect(GameObject go)
        {
            var rect = go.transform as RectTransform;
            return rect != null ? rect : go.AddComponent<RectTransform>();
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf == active)
            {
                return;
            }
            go.SetActive(active);
            if (PrefabUtility.IsPartOfPrefabInstance(go))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }
        }

        private static void ResetTransform(Transform t)
        {
            t.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            t.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        // Sets serialized fields by name, the way the Inspector would (and as overrides on prefab instances).
        private static void Fields(Object target, params (string Name, object Value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(name);
                if (property == null)
                {
                    throw new MissingFieldException(target.GetType().Name, name);
                }

                switch (value)
                {
                    case null: property.objectReferenceValue = null; break;
                    case Object reference: property.objectReferenceValue = reference; break;
                    case bool flag: property.boolValue = flag; break;
                    case int number: property.intValue = number; break;
                    case Enum choice: property.intValue = Convert.ToInt32(choice); break;
                    default: throw new ArgumentException(name + " has a value this builder cannot set: " + value);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
