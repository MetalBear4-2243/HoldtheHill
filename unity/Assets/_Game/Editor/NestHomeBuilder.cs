using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using HoldTheHill.Core;
using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using Nilly.GameUiKit;
using Nilly.GameUiKit.EditorTools;
using Nilly.GameUiKit.UGui;
using TMPro;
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
    /// The four room close-ups (Task 6) are kit screens under the kit canvas, opened by the nest (<see cref="NestHome"/>)
    /// after the camera glide (<see cref="NestCamera"/>, Task 7). Life in the nest (Task 8, <see cref="NestAmbience"/>): eight ants
    /// on the tunnels, and flipbooks laid over the lanterns and the Queens baked into the paintings (frame 0 = the baked pixels).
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
        private const string MapPinFile = "Map_Pin.png";

        private const string KitPrefabs = "Packages/com.nilly.gameuikit/Prefabs";
        private const string SettingsPrefabPath = KitPrefabs + "/SettingsScreen.prefab";
        private const string PopupPrefabPath = KitPrefabs + "/Popup.prefab";
        private const string ToastsPrefabPath = KitPrefabs + "/Toasts.prefab";
        private const string ButtonPrefabPath = KitPrefabs + "/Button.prefab";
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
        private const string PanelAreaName = "PanelArea";
        private const string SettingsName = "SettingsScreen";
        private const string PopupName = "Popup";
        private const string ToastsName = "Toasts";

        // The old two-page menu (title page, level select), removed from an older Home.unity.
        private const string OldCanvasName = "Canvas";
        private const string OldHomeScreenName = "Home Screen";

        // Draw order on the Default sorting layer (the project has no other): the picture, then room glows.
        // Between them, Task 8's Queen breath, lantern flames and ants: over the picture, under the glow.
        private const int NestPictureOrder = 0;
        private const int QueenOverlayOrder = 1;
        private const int LanternOverlayOrder = 2;
        private const int AntOrder = 3;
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
            if (!BuilderFreeze.Allow(nameof(NestHomeBuilder)))
            {
                return;
            }

            Build();
            WireBootstrap();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.NestHomeBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(NestHomeBuilder)))
            {
                return;
            }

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
            EnsureKitRoot(scene, rooms);
            EnsureQueenPages(scene);
            EnsureNestInput(scene, rooms);
            EnsureAmbience(scene, rooms);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Nest home built: Home Camera (glide), Nest World (picture + 4 rooms + ants, lanterns and the Queen), Kit Canvas (Nest with input and room names, 4 room screens, Settings, Popup, Toasts).");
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
                if (file == "Nest_View.png" || file == MapPinFile || file.StartsWith("Room_", StringComparison.Ordinal))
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
            // No AudioListener here: Bootstrap's is always loaded with Home, and two listeners log a warning
            // every Play (ruling K18).
            AudioListener listener = go.GetComponent<AudioListener>();
            if (listener != null)
            {
                Object.DestroyImmediate(listener);
                Debug.Log("Removed the Home camera's AudioListener (Bootstrap has the one listener).");
            }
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
        private static void EnsureKitRoot(Scene scene, Dictionary<string, object> rooms)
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

            // UiInputMode only listens; nothing in Hold the Hill switches these on (the EventSystem runs Unity's
            // default UI actions), so the kit would never see the mouse. KitInputActionsOn does.
            // RightClick is for NestHome: right-click is Back in Home, as in the kit.
            SetArray(Ensure<KitInputActionsOn>(canvasObject), "_actions", new Object[]
            {
                KitEditorAssets.Action("Navigate"), KitEditorAssets.Action("Submit"),
                KitEditorAssets.Action("Point"), KitEditorAssets.Action("Click"),
                KitEditorAssets.Action("RightClick"),
            });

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

            NestRoomScreen[] roomScreens = EnsureRoomScreens(canvasObject.transform, skin, rooms, settingsScreen, popup.GetComponent<UiPopup>());
            SetArray(Ensure<NestRoomScreens>(canvasObject), "_screens", roomScreens);

            // Draw order at load: the nest, the four rooms, Settings, the popup, the toasts. The host moves each
            // screen it opens to the end, so this order only matters before the first open.
            canvasObject.transform.Find(NestScreenName).SetSiblingIndex(0);
            for (int i = 0; i < roomScreens.Length; i++)
            {
                roomScreens[i].transform.SetSiblingIndex(1 + i);
            }
            settings.transform.SetSiblingIndex(1 + roomScreens.Length);
            popup.transform.SetSiblingIndex(2 + roomScreens.Length);
            toasts.transform.SetSiblingIndex(3 + roomScreens.Length);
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

        // ---- Room screens -------------------------------------------------------------------------

        // The things in each room, as (rooms.json key, object name, caption), left to right.
        private static readonly (string Key, string Name, string Caption)[] WorkshopObjects =
        {
            ("music_box", "MusicBox", UiStrings.AudioSettings),
            ("easel", "Easel", UiStrings.DisplaySettings),
            ("lantern", "Lantern", UiStrings.AccessibilitySettings),
        };

        private static readonly (string Key, string Name, string Caption)[] QueenObjects =
        {
            ("throne", "Throne", UiStrings.Kingdom),
            ("table", "Table", UiStrings.AmberSky),
            ("nursery", "Nursery", UiStrings.Brood),
        };

        private static readonly (string Key, string Name, string Caption)[] SurfaceObjects =
        {
            ("exit", "Exit", UiStrings.Leave),
        };

        private const string RoomAreaName = "Room";
        private const string PaintingName = "Painting";
        private const string ObjectsName = "Objects";
        private const string PinsName = "Pins";
        private const string PinPrefix = "Pin_";
        private const string HitAreaName = "HitArea";
        private const string BackdropName = "Backdrop";
        private const string FocusRingName = "FocusRing";
        private const string CaptionName = "Caption";
        private const string LabelName = "Label";

        // Kit layout numbers (the kit's builder): rows and buttons 20 units high, body text 5 below their top,
        // 10-unit pixel font, focus brackets 2 units outside the control.
        private const float RowHeight = 20f;
        private const float TextTop = 5f;
        private const int FontSize = 10;
        private const float RingMargin = 2f;
        private const float CaptionGap = 2f;
        private const float CaptionPadding = 12f;

        // The Map Room's hill panel: a 288x54 kit panel in the painting's calm floor strip (rooms.json
        // Room_MapRoom.panel_area = 176, 300, 288, 54), so 6 units above the bottom, centred.
        private const float HillPanelWidth = 288f;
        private const float HillPanelHeight = 54f;
        private const float HillPanelBottom = 6f;
        private const float HillTitleTop = 8f;
        private const float DefendTop = 26f;
        private const float CampaignGap = 8f;

        // One close-up screen per room, per the kit checklist (items 4 to 6): CanvasGroup, UiScreen (Screen), a
        // full-window HitArea, UiTransition with skin, group and panel; siblings under the kit canvas, inactive.
        private static NestRoomScreen[] EnsureRoomScreens(Transform canvas, UiSkin skin, Dictionary<string, object> rooms,
            SettingsScreen settings, UiPopup popup)
        {
            var screens = new List<NestRoomScreen>();
            foreach (NestRoom room in (NestRoom[])Enum.GetValues(typeof(NestRoom)))
            {
                string key = "Room_" + room;
                Dictionary<string, object> data = NestRoomsJson.Object(NestRoomsJson.Get(rooms, key, "the file"), key);
                NestRoomScreen screen = EnsureRoomScreen(canvas, skin, room, out RectTransform area, out RectTransform panelArea);
                Dictionary<string, object> objects = NestRoomsJson.Object(NestRoomsJson.Get(data, "objects", key), key + ".objects");

                UiButton[] buttons;
                switch (room)
                {
                    case NestRoom.MapRoom:
                        buttons = EnsureMapRoom(screen, area, panelArea, skin, data);
                        break;
                    case NestRoom.Workshop:
                        buttons = EnsureObjects(area, skin, objects, WorkshopObjects, key);
                        Fields(Ensure<Workshop>(screen.gameObject), ("_musicBox", buttons[0]), ("_easel", buttons[1]),
                            ("_lantern", buttons[2]), ("_settings", settings));
                        break;
                    case NestRoom.QueensChamber:
                        buttons = EnsureObjects(area, skin, objects, QueenObjects, key);
                        Fields(Ensure<QueensChamber>(screen.gameObject), ("_throne", buttons[0]), ("_table", buttons[1]),
                            ("_nursery", buttons[2]));
                        EnsureThroneQueen(buttons[0]);
                        break;
                    default: // Surface
                        buttons = EnsureObjects(area, skin, objects, SurfaceObjects, key);
                        Fields(Ensure<Surface>(screen.gameObject), ("_exit", buttons[0]), ("_popup", popup));
                        break;
                }

                SetArray(screen, "_buttons", buttons);
                SetActive(screen.gameObject, false);
                screens.Add(screen);
            }
            return screens.ToArray();
        }

        // The chosen kingdom's 96 px queen on the throne, at the painting's pixel scale (1 unit = 1 art pixel),
        // centred and seated in the throne's rect; a child of the throne button so a click on her is the throne's.
        private const float ThroneQueenSize = 96f;
        private const float ThroneQueenSeatFromBottom = 40f;

        private static void EnsureThroneQueen(UiButton throne)
        {
            GameObject go = EnsureUiChild(throne.transform, "KingdomQueen", 2);
            RectTransform rt = EnsureRect(go);
            Rect seat = ((RectTransform)throne.transform).rect;
            PlaceTopLeft(rt, Mathf.Round((seat.width - ThroneQueenSize) / 2f),
                seat.height - ThroneQueenSize - ThroneQueenSeatFromBottom, ThroneQueenSize, ThroneQueenSize);
            // The 96 px queens are drawn top-down, facing right: a quarter turn stands her up on the throne, head
            // up, abdomen on the cushion (lying on her side next to the painting's own queen read wrong). A quarter
            // turn keeps every pixel on the grid.
            rt.pivot = new Vector2(0.5f, 0.5f);   // turn about her middle, not the corner
            rt.anchoredPosition += new Vector2(ThroneQueenSize / 2f, -ThroneQueenSize / 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Image image = Ensure<Image>(go);
            image.raycastTarget = false;
            image.color = Color.white;
            ThroneQueen queen = Ensure<ThroneQueen>(go);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (roster == null) Debug.LogWarning("Nest home: no kingdom roster; the throne shows no queen.");
            queen.SetRosterForBuilder(roster);
            EditorUtility.SetDirty(queen);
        }

        private static NestRoomScreen EnsureRoomScreen(Transform canvas, UiSkin skin, NestRoom room,
            out RectTransform area, out RectTransform panelArea)
        {
            GameObject go = EnsureUiChild(canvas, room + "Screen", canvas.childCount - 1);
            Stretch(EnsureRect(go));

            CanvasGroup group = Ensure<CanvasGroup>(go);
            UiScreen screen = Ensure<UiScreen>(go);
            Fields(screen, ("_firstSelected", null), ("_kind", ScreenKind.Screen));

            // Takes every click in the window, so nothing under the room (the nest's hotspots) gets one.
            GameObject hit = EnsureUiChild(go.transform, HitAreaName, 0);
            Stretch(EnsureRect(hit));
            SetImage(Ensure<Image>(hit), null, Color.clear, raycast: true);

            // Around the painting when the window is not 16:9: the camera's letterbox colour.
            GameObject backdrop = EnsureUiChild(go.transform, BackdropName, 1);
            Stretch(EnsureRect(backdrop));
            SetImage(Ensure<Image>(backdrop), null, EarthBackground, raycast: false);

            // The painting and its buttons, 640x360 units; NestRoomScreen scales and centres it in Play.
            GameObject areaObject = EnsureUiChild(go.transform, RoomAreaName, 2);
            area = EnsureRect(areaObject);
            area.anchorMin = area.anchorMax = area.pivot = Vector2.zero;
            area.anchoredPosition = Vector2.zero;
            area.sizeDelta = new Vector2(NestRoomsJson.PictureWidth, NestRoomsJson.PictureHeight);
            area.localScale = Vector3.one;

            GameObject paintingObject = EnsureUiChild(area, PaintingName, 0);
            Stretch(EnsureRect(paintingObject));
            Image painting = Ensure<Image>(paintingObject);
            SetImage(painting, LoadSprite(ArtFolder + "/Room_" + room + ".png"), Color.white, raycast: false);

            // The transition's panel: what rises as the room opens. Holds the Map Room's hill panel; empty elsewhere.
            GameObject panelObject = EnsureUiChild(go.transform, PanelName, 3);
            RectTransform panel = EnsureRect(panelObject);
            Stretch(panel);

            // Over the painting's footprint at canvas scale (NestRoomScreen places it in Play), so panels keep the UI
            // size but stay on the picture when the window is not 16:9 (ruling K25). Starts as the 640x360 picture.
            GameObject panelAreaObject = EnsureUiChild(panel, PanelAreaName, 0);
            panelArea = EnsureRect(panelAreaObject);
            panelArea.anchorMin = panelArea.anchorMax = panelArea.pivot = Vector2.zero;
            panelArea.anchoredPosition = Vector2.zero;
            panelArea.sizeDelta = new Vector2(NestRoomsJson.PictureWidth, NestRoomsJson.PictureHeight);
            panelArea.localScale = Vector3.one;

            Fields(Ensure<UiTransition>(go), ("_group", group), ("_panel", panel), ("_skin", skin));

            NestRoomScreen roomScreen = Ensure<NestRoomScreen>(go);
            Fields(roomScreen, ("_room", room), ("_roomArea", area), ("_panelArea", panelArea), ("_painting", painting));
            return roomScreen;
        }

        // A row of the room's things (left and right move between them, as in the kit's button rows).
        private static UiButton[] EnsureObjects(RectTransform area, UiSkin skin, Dictionary<string, object> objects,
            (string Key, string Name, string Caption)[] wanted, string room)
        {
            GameObject row = EnsureUiChild(area, ObjectsName, 2);
            Stretch(EnsureRect(row));
            Ensure<UiRowGroup>(row);

            var buttons = new UiButton[wanted.Length];
            var names = new HashSet<string>();
            for (int i = 0; i < wanted.Length; i++)
            {
                Rect rect = PixelRect(NestRoomsJson.Get(objects, wanted[i].Key, room + ".objects"), room + "." + wanted[i].Key);
                buttons[i] = EnsureObjectButton(row.transform, wanted[i].Name, i, rect, wanted[i].Caption, null, skin);
                names.Add(wanted[i].Name);
            }
            PruneChildren(row.transform, names, room);
            return buttons;
        }

        // Pins on the wall map (one per level, at the painting's pin slots in order) and the hill panel.
        private static UiButton[] EnsureMapRoom(NestRoomScreen screen, RectTransform area, RectTransform panelArea,
            UiSkin skin, Dictionary<string, object> data)
        {
            List<object> slots = NestRoomsJson.Array(NestRoomsJson.Get(data, "pin_slots", "Room_MapRoom"), "Room_MapRoom.pin_slots");
            if (slots.Count < LevelCatalogue.All.Count)
            {
                throw new FormatException($"rooms.json: the Map Room has {slots.Count} pin slots for {LevelCatalogue.All.Count} levels.");
            }

            GameObject row = EnsureUiChild(area, PinsName, 2);
            Stretch(EnsureRect(row));
            Ensure<UiRowGroup>(row);

            Sprite pinSprite = LoadSprite(ArtFolder + "/" + MapPinFile);
            var pins = new UiButton[LevelCatalogue.All.Count];
            var names = new HashSet<string>();
            for (int i = 0; i < pins.Length; i++)
            {
                LevelInfo level = LevelCatalogue.All[i];
                Dictionary<string, object> slot = NestRoomsJson.Object(slots[i], "pin slot " + i);
                Rect rect = PixelRect(NestRoomsJson.Get(slot, "rect", "pin slot " + i), "pin slot " + i);
                pins[i] = EnsureObjectButton(row.transform, PinPrefix + level.Id, i, rect, level.Title, pinSprite, skin);
                names.Add(PinPrefix + level.Id);
            }

            // A level taken off the catalogue loses its pin.
            PruneChildren(row.transform, names, "Room_MapRoom pins");

            // The hill panel: a strip along the painting's bottom (in the panel area, so it stays on the picture at any
            // window shape), centred on whole units, hidden until a hill is picked. An older build put HillArea
            // straight under the transition's panel: move it.
            Transform oldStrip = panelArea.parent.Find("HillArea");
            if (oldStrip != null)
            {
                oldStrip.SetParent(panelArea, false);
            }
            GameObject strip = EnsureUiChild(panelArea, "HillArea", 0);
            RectTransform stripRect = EnsureRect(strip);
            stripRect.anchorMin = new Vector2(0f, 0f);
            stripRect.anchorMax = new Vector2(1f, 0f);
            stripRect.pivot = new Vector2(0.5f, 0f);
            stripRect.offsetMin = new Vector2(0f, HillPanelBottom);
            stripRect.offsetMax = new Vector2(0f, HillPanelBottom + HillPanelHeight);
            stripRect.localScale = Vector3.one;

            GameObject hill = EnsureUiChild(strip.transform, "HillPanel", 0);
            RectTransform hillRect = EnsureRect(hill);
            PlaceTopLeft(hillRect, 0f, 0f, HillPanelWidth, HillPanelHeight);
            SetImage(Ensure<Image>(hill), skin.GetSprite(UiSkinSlot.Panel), Color.white, raycast: true);
            Fields(Ensure<UiCentreOnGrid>(strip), ("_target", hillRect));

            TextMeshProUGUI title = EnsureText(hillRect, "HillTitle", 0, LevelCatalogue.All[0].Title, skin.Title, skin);
            PlaceTopLeft(title.rectTransform, 0f, HillTitleTop, HillPanelWidth, FontSize);
            Ensure<UiCentredText>(title.gameObject);

            // The Defend button: wide enough for its label, on an even width so it centres on the grid. The hill's
            // title already shows above it, so the label doesn't repeat it ("Defend Know Your Ants" read badly).
            GameObject defendObject = EnsureInstance(ButtonPrefabPath, hillRect, "Defend", 1);
            var defendLabel = defendObject.transform.Find(LabelName).GetComponent<TMP_Text>();
            float widest = defendLabel.GetPreferredValues(UiStrings.DefendHill).x;
            float defendWidth = Mathf.Max(72f, EvenCeil(widest + 2f * CaptionPadding));
            PlaceTopLeft((RectTransform)defendObject.transform, Mathf.Floor((HillPanelWidth - defendWidth) / 2f), DefendTop, defendWidth, RowHeight);
            string defendText = UiStrings.DefendHill;
            if (defendLabel.text != defendText)
            {
                defendLabel.text = defendText;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(defendObject.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(defendLabel);

            // The Campaign button (the world map), beside Defend on the same row; the pair is centred.
            GameObject campaignObject = EnsureInstance(ButtonPrefabPath, hillRect, "Campaign", 2);
            var campaignLabel = campaignObject.transform.Find(LabelName).GetComponent<TMP_Text>();
            float campaignWidth = Mathf.Max(72f, EvenCeil(campaignLabel.GetPreferredValues(WorldMapStrings.Campaign).x + 2f * CaptionPadding));
            float pairLeft = Mathf.Max(0f, Mathf.Floor((HillPanelWidth - defendWidth - CampaignGap - campaignWidth) / 2f));
            PlaceTopLeft((RectTransform)defendObject.transform, pairLeft, DefendTop, defendWidth, RowHeight);
            PlaceTopLeft((RectTransform)campaignObject.transform, pairLeft + defendWidth + CampaignGap, DefendTop, campaignWidth, RowHeight);
            if (campaignLabel.text != WorldMapStrings.Campaign)
            {
                campaignLabel.text = WorldMapStrings.Campaign;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(defendObject.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(campaignObject.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(campaignLabel);
            SetActive(hill, false);

            Fields(Ensure<MapRoom>(screen.gameObject), ("_hillPanel", hill), ("_hillTitle", title),
                ("_defend", defendObject.GetComponent<UiButton>()), ("_campaign", campaignObject.GetComponent<UiButton>()));
            SetArray(screen.GetComponent<MapRoom>(), "_pins", pins);
            return pins;
        }

        // A kit button over a thing in the painting: no face of its own (or the pin sprite), the kit's focus
        // brackets 2 units outside it, and its name on a small kit panel beside it, shown with the brackets (keys,
        // gamepad) or under the pointer (mouse, touch) by NestRoomCaption. The name is the button's label.
        private static UiButton EnsureObjectButton(Transform parent, string name, int sibling, Rect rect, string caption,
            Sprite face, UiSkin skin)
        {
            GameObject go = EnsureUiChild(parent, name, sibling);
            RectTransform rt = EnsureRect(go);
            PlaceTopLeft(rt, rect.x, rect.y, rect.width, rect.height);

            Image image = Ensure<Image>(go);
            SetImage(image, face, face != null ? Color.white : Color.clear, raycast: true);
            Button button = Ensure<Button>(go);
            button.transition = Selectable.Transition.None;

            GameObject ring = EnsureUiChild(go.transform, FocusRingName, 0);
            RectTransform ringRect = EnsureRect(ring);
            ringRect.anchorMin = Vector2.zero;
            ringRect.anchorMax = Vector2.one;
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.offsetMin = new Vector2(-RingMargin, -RingMargin);
            ringRect.offsetMax = new Vector2(RingMargin, RingMargin);
            ringRect.localScale = Vector3.one;
            SetImage(Ensure<Image>(ring), skin.GetSprite(UiSkinSlot.FocusRing), Color.white, raycast: false);

            // The caption: below the thing, or above it near the bottom of the painting, kept inside the painting.
            // A child of the button (not of the brackets), so NestRoomCaption can show it on hover as well as on
            // focus. An older build kept it under the brackets: move that one.
            Transform oldCaption = ring.transform.Find(CaptionName);
            if (oldCaption != null)
            {
                oldCaption.SetParent(go.transform, false);
            }
            GameObject captionObject = EnsureUiChild(go.transform, CaptionName, 1);
            RectTransform captionRect = EnsureRect(captionObject);
            SetImage(Ensure<Image>(captionObject), skin.GetSprite(UiSkinSlot.Panel), Color.white, raycast: false);
            TextMeshProUGUI label = EnsureText(captionRect, LabelName, 0, caption, skin.Text, skin);
            float width = EvenCeil(label.GetPreferredValues(caption).x + CaptionPadding);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -TextTop);
            label.rectTransform.sizeDelta = new Vector2(0f, FontSize);
            label.rectTransform.localScale = Vector3.one;
            Ensure<UiCentredText>(label.gameObject);

            float x = Mathf.Clamp(rect.x + Mathf.Floor((rect.width - width) / 2f), RingMargin, NestRoomsJson.PictureWidth - RingMargin - width);
            float y = rect.yMax + RingMargin + CaptionGap;
            if (y + RowHeight > NestRoomsJson.PictureHeight - RingMargin)
            {
                y = rect.y - RingMargin - CaptionGap - RowHeight;
            }
            // Relative to the button's top-left corner.
            PlaceTopLeft(captionRect, x - rect.x, y - rect.y, width, RowHeight);
            SetActive(ring, false);
            SetActive(captionObject, false);

            Fields(Ensure<UiFocusable>(go), ("_focusRing", ring), ("_image", null), ("_hoverSprite", null),
                ("_pressedSprite", null), ("_label", null));
            Fields(Ensure<UiButton>(go), ("_label", label));
            Fields(Ensure<NestRoomCaption>(go), ("_caption", captionObject));
            return go.GetComponent<UiButton>();
        }

        // Removes the children of a room's button row that the builder no longer makes.
        private static void PruneChildren(Transform row, HashSet<string> keep, string what)
        {
            for (int i = row.childCount - 1; i >= 0; i--)
            {
                GameObject child = row.GetChild(i).gameObject;
                if (!keep.Contains(child.name))
                {
                    Debug.Log($"Removed {child.name} from {what} (the builder no longer makes it).");
                    Object.DestroyImmediate(child);
                }
            }
        }

        // A rooms.json rect [x, y, w, h] in pixels (top-left origin, y down).
        private static Rect PixelRect(object value, string what)
        {
            List<object> list = NestRoomsJson.Array(value, what);
            if (list.Count != 4)
            {
                throw new FormatException($"rooms.json: {what} is not an [x, y, w, h] rect.");
            }
            return new Rect((float)NestRoomsJson.Number(list[0], what), (float)NestRoomsJson.Number(list[1], what),
                (float)NestRoomsJson.Number(list[2], what), (float)NestRoomsJson.Number(list[3], what));
        }

        // Anchored and pivoted at the parent's top left; y counts down, as in rooms.json.
        private static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;
        }

        private static float EvenCeil(float value)
        {
            int whole = Mathf.CeilToInt(value);
            return whole % 2 == 0 ? whole : whole + 1;
        }

        // A sliced image when the sprite has a border (as the kit does), a simple one otherwise.
        private static void SetImage(Image image, Sprite sprite, Color colour, bool raycast)
        {
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = colour;
            image.raycastTarget = raycast;
        }

        // Kit-style text: the skin's pixel font at 10, centred at the top of its box, no wrapping, no clicks.
        private static TextMeshProUGUI EnsureText(RectTransform parent, string name, int sibling, string value, Color colour, UiSkin skin)
        {
            GameObject go = EnsureUiChild(parent, name, sibling);
            EnsureRect(go);
            TextMeshProUGUI text = Ensure<TextMeshProUGUI>(go);
            text.font = skin.Font;
            text.fontSize = FontSize;
            text.color = colour;
            text.alignment = TextAlignmentOptions.Top;
            if (text.text != value)
            {
                text.text = value;
            }
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        // A plain UI child (RectTransform, UI layer), made if missing.
        private static GameObject EnsureUiChild(Transform parent, string name, int sibling)
        {
            GameObject go = EnsureChild(parent, name, sibling);
            go.layer = UiLayer;
            EnsureRect(go);
            return go;
        }

        // ---- Pages over the nest (kingdom page, Amber Sky) -----------------------------------------

        private const string PagesCanvasName = "Pages Canvas";
        private const string PagesName = "Queen Pages";
        private const string PagesScreenName = "QueenPagesScreen";
        private const int PagesSortingOrder = 10;
        private static readonly Vector2 PagesReferenceResolution = new Vector2(1920f, 1080f);

        // The kingdom page and Amber Sky are laid out at 1920x1080 by their own builders (KingdomSelectBuilder,
        // SkillTreeBuilder), so they get their own canvas over the kit canvas, with HomeScreen switching them.
        // On the kit canvas an empty kit screen stands in for them while one is open, so the kit's Back closes
        // the page and nothing under it takes input. QueensChamber links the two. Only what is missing is
        // made: the page builders fill HomeScreen's page fields, and a rerun here leaves them alone.
        private static void EnsureQueenPages(Scene scene)
        {
            GameObject kitCanvas = FindRoot(scene, KitCanvasName);

            GameObject canvasObject = FindRoot(scene, PagesCanvasName);
            if (canvasObject == null)
            {
                canvasObject = new GameObject(PagesCanvasName, typeof(RectTransform));
            }
            canvasObject.layer = UiLayer;
            Canvas canvas = Ensure<Canvas>(canvasObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = PagesSortingOrder;
            CanvasScaler scaler = Ensure<CanvasScaler>(canvasObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = PagesReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Ensure<GraphicRaycaster>(canvasObject);
            // The Settings UI size reaches the pages too (the kit canvas takes it through NestSettingsLink).
            Ensure<SettingsTextSize>(canvasObject);

            GameObject pagesObject = EnsureUiChild(canvasObject.transform, PagesName, 0);
            Stretch(EnsureRect(pagesObject));
            GameObject backdrop = EnsureUiChild(pagesObject.transform, BackdropName, 0);
            Stretch(EnsureRect(backdrop));
            SetImage(Ensure<Image>(backdrop), null, EarthBackground, raycast: true);
            HomeScreen pages = Ensure<HomeScreen>(pagesObject);
            Fields(pages, ("_backdrop", backdrop));
            SetActive(pagesObject, false);

            // After the four rooms, before Settings, the popup and the toasts (EnsureKitRoot's order).
            int sibling = 1 + Enum.GetValues(typeof(NestRoom)).Length;
            GameObject screenObject = EnsureUiChild(kitCanvas.transform, PagesScreenName, sibling);
            Stretch(EnsureRect(screenObject));
            Ensure<CanvasGroup>(screenObject);
            UiScreen screen = Ensure<UiScreen>(screenObject);
            Fields(screen, ("_firstSelected", null), ("_kind", ScreenKind.Screen));
            GameObject hit = EnsureUiChild(screenObject.transform, HitAreaName, 0);
            Stretch(EnsureRect(hit));
            SetImage(Ensure<Image>(hit), null, Color.clear, raycast: true);
            SetActive(screenObject, false);

            NestRoomScreen chamber = kitCanvas.GetComponent<NestRoomScreens>().Get(NestRoom.QueensChamber);
            Fields(chamber.GetComponent<QueensChamber>(), ("_pages", pages), ("_pagesScreen", screen));
        }

        // ---- Nest input and glide (Task 7) --------------------------------------------------------

        private const string LabelsName = "Labels";
        private const string RoomFadeName = "RoomFade";

        private static string RoomName(NestRoom room)
        {
            switch (room)
            {
                case NestRoom.MapRoom: return UiStrings.MapRoom;
                case NestRoom.Workshop: return UiStrings.Workshop;
                case NestRoom.QueensChamber: return UiStrings.QueensChamber;
                default: return UiStrings.Surface;
            }
        }

        // NestHome on the nest screen, NestCamera on the camera, and per room: its name label on the kit canvas
        // (under the nest screen, so it is drawn with the nest and covered by every room and popup), the camera
        // framing (the centre of the room's rooms.json rect, in whole pixels from the picture's centre, y up) and
        // the link back to NestHome.
        private static void EnsureNestInput(Scene scene, Dictionary<string, object> rooms)
        {
            GameObject cameraObject = FindRoot(scene, CameraName);
            GameObject world = FindRoot(scene, WorldName);
            GameObject canvasObject = FindRoot(scene, KitCanvasName);
            Transform nestTransform = canvasObject.transform.Find(NestScreenName);
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);

            Dictionary<string, object> nest = NestRoomsJson.Object(NestRoomsJson.Get(rooms, "Nest_View", "the file"), "Nest_View");
            Dictionary<string, object> roomList = NestRoomsJson.Object(NestRoomsJson.Get(nest, "rooms", "Nest_View"), "Nest_View.rooms");

            // With Reduced motion, a closed room's painting fades out here over the nest (NestHome places and sizes
            // it like the room's own 640x360 holder). Under the names, never a raycast target, off at load.
            GameObject roomFade = EnsureUiChild(nestTransform, RoomFadeName, 1);
            Image fadeImage = Ensure<Image>(roomFade);
            SetImage(fadeImage, null, Color.white, raycast: false);
            RectTransform fadeRect = EnsureRect(roomFade);
            fadeRect.anchorMin = fadeRect.anchorMax = fadeRect.pivot = Vector2.zero;
            fadeRect.anchoredPosition = Vector2.zero;
            fadeRect.sizeDelta = new Vector2(NestRoomsJson.PictureWidth, NestRoomsJson.PictureHeight);
            fadeRect.localScale = Vector3.one;
            SetActive(roomFade, false);

            GameObject labels = EnsureUiChild(nestTransform, LabelsName, 2);
            Stretch(EnsureRect(labels));

            NestHome home = Ensure<NestHome>(nestTransform.gameObject);
            NestCamera glide = Ensure<NestCamera>(cameraObject);

            var all = (NestRoom[])Enum.GetValues(typeof(NestRoom));
            var hotspots = new NestRoomHotspot[all.Length];
            var labelNames = new HashSet<string>();
            for (int i = 0; i < all.Length; i++)
            {
                NestRoom room = all[i];
                string key = room.ToString();
                hotspots[i] = world.transform.Find(key).GetComponent<NestRoomHotspot>();

                Dictionary<string, object> data = NestRoomsJson.Object(NestRoomsJson.Get(roomList, key, "Nest_View.rooms"), key);
                Rect rect = PixelRect(NestRoomsJson.Get(data, "rect", key), key + " rect");
                var framing = new Vector2Int(
                    Mathf.FloorToInt(rect.x + rect.width / 2f) - NestRoomsJson.PictureWidth / 2,
                    NestRoomsJson.PictureHeight / 2 - Mathf.FloorToInt(rect.y + rect.height / 2f));

                string labelName = key + "Label";
                labelNames.Add(labelName);
                RectTransform label = EnsureRoomLabel(labels.transform, labelName, i, RoomName(room), skin);
                Fields(hotspots[i], ("_label", label), ("_framing", framing), ("_home", home));
            }
            PruneChildren(labels.transform, labelNames, "the nest's room names");

            SetArray(glide, "_hotspots", hotspots);

            Transform surfaceScreen = canvasObject.transform.Find(NestRoom.Surface + "Screen");
            Fields(home, ("_host", canvasObject.GetComponent<UiScreenHost>()), ("_nest", nestTransform.GetComponent<UiScreen>()),
                ("_rooms", canvasObject.GetComponent<NestRoomScreens>()), ("_camera", glide),
                ("_surface", surfaceScreen.GetComponent<Surface>()), ("_inputMode", canvasObject.GetComponent<UiInputMode>()),
                ("_navigate", KitEditorAssets.Action("Navigate")), ("_submit", KitEditorAssets.Action("Submit")),
                ("_rightClick", KitEditorAssets.Action("RightClick")), ("_roomFade", fadeImage));
            SetArray(home, "_hotspots", hotspots);
        }

        // A room's name on a small kit panel, like the room objects' captions: anchored at the canvas's bottom left
        // (NestHome puts its bottom centre on the room's label anchor), an even width so it centres on whole units,
        // no raycast target (the hotspots under it take the pointer), hidden until the room is highlighted.
        private static RectTransform EnsureRoomLabel(Transform parent, string name, int sibling, string text, UiSkin skin)
        {
            GameObject go = EnsureUiChild(parent, name, sibling);
            RectTransform rect = EnsureRect(go);
            SetImage(Ensure<Image>(go), skin.GetSprite(UiSkinSlot.Panel), Color.white, raycast: false);

            TextMeshProUGUI label = EnsureText(rect, LabelName, 0, text, skin.Text, skin);
            float width = EvenCeil(label.GetPreferredValues(text).x + CaptionPadding);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -TextTop);
            label.rectTransform.sizeDelta = new Vector2(0f, FontSize);
            label.rectTransform.localScale = Vector3.one;
            Ensure<UiCentredText>(label.gameObject);

            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, RowHeight);
            rect.localScale = Vector3.one;
            SetActive(go, false);
            return rect;
        }

        // ---- Life in the nest (Task 8) -------------------------------------------------------------

        private const string AmbienceName = "Ambience";
        private const string AntPrefix = "Ant_";
        private const string LanternPrefix = "Lantern_";
        private const string QueenName = "Queen";

        // Seed for the ants' start places, start ways and rests (UNITY_RULES 18): every build makes the same nest.
        private const int AntSeed = 20261120;

        // Which tunnel each ant walks (rooms.json Nest_View.tunnels[].id) and whether it carries food along the
        // path (from its first point to its last; it comes back empty). The vertical exit shaft gets none: a
        // side-view ant cannot climb it.
        private static readonly (string Tunnel, bool Carries)[] AntTunnels =
        {
            ("Surface-MapRoom", false),
            ("Surface-Workshop", false),
            ("MapRoom-QueensChamber", true),
            ("MapRoom-QueensChamber", false),
            ("Workshop-QueensChamber", true),
            ("Workshop-QueensChamber", false),
            ("SeedStore-link", true),
            ("LeafStore-link", true),
        };

        // The nest's ants, lantern flames and the Queen's breath under "Nest World/Ambience", and the flames (and the
        // Queen in her chamber) over each room painting, all driven by one NestAmbience.
        private static void EnsureAmbience(Scene scene, Dictionary<string, object> rooms)
        {
            if (AntTunnels.Length != NestAmbience.AntCount)
            {
                throw new InvalidOperationException($"The builder places {AntTunnels.Length} ants; NestAmbience.AntCount is {NestAmbience.AntCount}.");
            }

            Dictionary<string, object> sheets = NestRoomsJson.Object(NestRoomsJson.Get(rooms, "sheets", "the file"), "sheets");
            Dictionary<string, object> nest = NestRoomsJson.Object(NestRoomsJson.Get(rooms, "Nest_View", "the file"), "Nest_View");
            GameObject world = FindRoot(scene, WorldName);
            int sibling = 1 + Enum.GetValues(typeof(NestRoom)).Length; // after the picture and the four rooms
            GameObject holder = EnsureChild(world.transform, AmbienceName, sibling);
            ResetTransform(holder.transform);
            NestAmbience ambience = Ensure<NestAmbience>(holder);

            var keep = new HashSet<string>();
            var flipbooks = new List<NestFlipbook>();

            // The Queen breathes (frame 0 is the Queen baked into Nest_View.png).
            Dictionary<string, object> nestQueen = NestRoomsJson.Object(NestRoomsJson.Get(nest, "queen", "Nest_View"), "Nest_View.queen");
            Rect queenRect = PixelRect(NestRoomsJson.Get(nestQueen, "rect", "Nest_View.queen"), "Nest_View.queen.rect");
            flipbooks.Add(EnsureNestFlipbook(holder.transform, QueenName, keep.Count, queenRect, LoadFrames("Queen_Breathe_Small.png"),
                QueenOverlayOrder, NestAmbience.QueenBreathPeriod, 0f));
            keep.Add(QueenName);

            // The lantern flames.
            Sprite[] smallLantern = LoadFrames("Lantern_Flicker_Small.png");
            List<object> lanterns = NestRoomsJson.Array(NestRoomsJson.Get(nest, "lanterns", "Nest_View"), "Nest_View.lanterns");
            for (int i = 0; i < lanterns.Count; i++)
            {
                Dictionary<string, object> lantern = NestRoomsJson.Object(lanterns[i], "Nest_View.lanterns[" + i + "]");
                string name = LanternPrefix + (string)NestRoomsJson.Get(lantern, "id", "a nest lantern");
                Rect rect = PixelRect(NestRoomsJson.Get(lantern, "rect", name), name + " rect");
                flipbooks.Add(EnsureNestFlipbook(holder.transform, name, keep.Count, rect, smallLantern, LanternOverlayOrder,
                    NestAmbience.LanternPeriod, Phase(i)));
                keep.Add(name);
            }

            // The ants.
            Sprite[] walk = LoadFrames("Ant_Walk.png");
            Sprite[] carry = LoadFrames("Ant_Carry.png");
            Dictionary<string, object> walkSheet = NestRoomsJson.Object(NestRoomsJson.Get(sheets, "Ant_Walk.png", "sheets"), "Ant_Walk.png");
            int feetRow = (int)NestRoomsJson.Number(NestRoomsJson.Get(walkSheet, "feet_y", "Ant_Walk.png"), "Ant_Walk.png feet_y");
            Dictionary<string, Vector2[]> paths = TunnelPaths(nest);
            var random = new System.Random(AntSeed);
            var ants = new NestAnt[AntTunnels.Length];
            for (int i = 0; i < AntTunnels.Length; i++)
            {
                (string tunnel, bool carries) = AntTunnels[i];
                if (!paths.TryGetValue(tunnel, out Vector2[] path))
                {
                    throw new FormatException("rooms.json: Nest_View.tunnels has no '" + tunnel + "'.");
                }
                string name = AntPrefix + i;
                ants[i] = EnsureAnt(holder.transform, name, keep.Count, path, walk, carries ? carry : new Sprite[0], feetRow, random);
                keep.Add(name);
            }
            PruneChildren(holder.transform, keep, "the nest's ambience");

            // The room paintings: their lanterns, and the Queen in her chamber (frame 0 of each is baked).
            Sprite[] lanternFrames = LoadFrames("Lantern_Flicker.png");
            Sprite[] queenFrames = LoadFrames("Queen_Breathe.png");
            GameObject canvasObject = FindRoot(scene, KitCanvasName);
            int phaseIndex = lanterns.Count;
            foreach (NestRoom room in (NestRoom[])Enum.GetValues(typeof(NestRoom)))
            {
                string key = "Room_" + room;
                Dictionary<string, object> data = NestRoomsJson.Object(NestRoomsJson.Get(rooms, key, "the file"), key);
                Transform area = canvasObject.transform.Find(room + "Screen/" + RoomAreaName);
                if (area == null)
                {
                    throw new InvalidOperationException($"The {room} screen has no {RoomAreaName} child to put its ambience in; rerun Build Nest Home.");
                }
                GameObject roomHolder = EnsureUiChild(area, AmbienceName, 1);
                Stretch(EnsureRect(roomHolder));

                var roomKeep = new HashSet<string>();
                if (room == NestRoom.QueensChamber)
                {
                    Dictionary<string, object> queen = NestRoomsJson.Object(NestRoomsJson.Get(data, "queen_sprite", key), key + ".queen_sprite");
                    Rect rect = PixelRect(NestRoomsJson.Get(queen, "rect", key + ".queen_sprite"), key + ".queen_sprite.rect");
                    flipbooks.Add(EnsureRoomFlipbook(roomHolder.transform, QueenName, roomKeep.Count, rect, queenFrames,
                        NestAmbience.QueenBreathPeriod, 0f));
                    roomKeep.Add(QueenName);
                }

                List<object> roomLanterns = NestRoomsJson.Array(NestRoomsJson.Get(data, "lanterns", key), key + ".lanterns");
                for (int i = 0; i < roomLanterns.Count; i++)
                {
                    Dictionary<string, object> lantern = NestRoomsJson.Object(roomLanterns[i], key + ".lanterns[" + i + "]");
                    string name = LanternPrefix + (string)NestRoomsJson.Get(lantern, "id", key + " lantern");
                    Rect rect = PixelRect(NestRoomsJson.Get(lantern, "rect", key + "." + name), key + "." + name + " rect");
                    flipbooks.Add(EnsureRoomFlipbook(roomHolder.transform, name, roomKeep.Count, rect, lanternFrames,
                        NestAmbience.LanternPeriod, Phase(phaseIndex++)));
                    roomKeep.Add(name);
                }
                PruneChildren(roomHolder.transform, roomKeep, key + " ambience");
            }

            SetArray(ambience, "_ants", ants);
            SetArray(ambience, "_flipbooks", flipbooks.ToArray());
        }

        // Spreads the lanterns over their loop (golden-ratio steps), so no two side by side flicker together.
        private static float Phase(int index)
        {
            float phase = index * 0.618034f;
            return phase - Mathf.Floor(phase);
        }

        // A flipbook over the nest picture: a SpriteRenderer whose frame (centre pivot) covers the rooms.json rect.
        private static NestFlipbook EnsureNestFlipbook(Transform parent, string name, int sibling, Rect rect, Sprite[] frames,
            int order, float period, float phase)
        {
            GameObject go = EnsureChild(parent, name, sibling);
            go.transform.SetLocalPositionAndRotation(PixelCentre(rect), Quaternion.identity);
            go.transform.localScale = Vector3.one;
            SpriteRenderer renderer = Ensure<SpriteRenderer>(go);
            renderer.sprite = frames[0];
            renderer.sortingLayerID = 0;
            renderer.sortingOrder = order;
            NestFlipbook flipbook = Ensure<NestFlipbook>(go);
            Fields(flipbook, ("_renderer", renderer), ("_image", null), ("_period", period), ("_phase", phase));
            SetArray(flipbook, "_frames", frames);
            return flipbook;
        }

        // A flipbook over a room painting: a uGUI Image on the painting's 640x360 grid (whole units = whole pixels).
        private static NestFlipbook EnsureRoomFlipbook(Transform parent, string name, int sibling, Rect rect, Sprite[] frames,
            float period, float phase)
        {
            GameObject go = EnsureUiChild(parent, name, sibling);
            PlaceTopLeft(EnsureRect(go), rect.x, rect.y, rect.width, rect.height);
            Image image = Ensure<Image>(go);
            SetImage(image, frames[0], Color.white, raycast: false);
            NestFlipbook flipbook = Ensure<NestFlipbook>(go);
            Fields(flipbook, ("_renderer", null), ("_image", image), ("_period", period), ("_phase", phase));
            SetArray(flipbook, "_frames", frames);
            return flipbook;
        }

        // One ant: a seeded start place (never at an end, so every ant walks when Home opens), start way and rest.
        private static NestAnt EnsureAnt(Transform parent, string name, int sibling, Vector2[] path, Sprite[] walk, Sprite[] carry,
            int feetRow, System.Random random)
        {
            GameObject go = EnsureChild(parent, name, sibling);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            SpriteRenderer renderer = Ensure<SpriteRenderer>(go);
            renderer.sortingLayerID = 0;
            renderer.sortingOrder = AntOrder;

            float length = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                length += Vector2.Distance(path[i - 1], path[i]);
            }
            float start = Mathf.Round((0.1f + 0.8f * (float)random.NextDouble()) * length);
            bool forward = random.Next(2) == 0;
            float rest = 1f + 0.25f * random.Next(7); // 1 to 2.5 s

            NestAnt ant = Ensure<NestAnt>(go);
            Fields(ant, ("_feetRow", feetRow), ("_startDistance", start), ("_startForward", forward), ("_restSeconds", rest));
            SetArray(ant, "_walk", walk);
            SetArray(ant, "_carry", carry);
            SetVector2Array(ant, "_path", path);
            // Puts the ant where Play starts it (position, facing, first frame), so the Scene view shows it there.
            ant.Restart();
            return ant;
        }

        // Every tunnel path by id, in picture pixels (top-left origin, y down), as NestAnt takes them.
        private static Dictionary<string, Vector2[]> TunnelPaths(Dictionary<string, object> nest)
        {
            var paths = new Dictionary<string, Vector2[]>();
            foreach (object entry in NestRoomsJson.Array(NestRoomsJson.Get(nest, "tunnels", "Nest_View"), "Nest_View.tunnels"))
            {
                Dictionary<string, object> tunnel = NestRoomsJson.Object(entry, "a tunnel");
                string id = (string)NestRoomsJson.Get(tunnel, "id", "a tunnel");
                List<object> points = NestRoomsJson.Array(NestRoomsJson.Get(tunnel, "path", id), id + " path");
                var path = new Vector2[points.Count];
                for (int i = 0; i < points.Count; i++)
                {
                    List<object> pair = NestRoomsJson.Array(points[i], id + " path point");
                    path[i] = new Vector2((float)NestRoomsJson.Number(pair[0], id), (float)NestRoomsJson.Number(pair[1], id));
                }
                paths[id] = path;
            }
            return paths;
        }

        // The centre of a rooms.json rect in world units (the picture centred on the origin): with a centre pivot,
        // the sprite then covers exactly the rect's pixels.
        private static Vector3 PixelCentre(Rect rect)
        {
            return new Vector3(
                (rect.x + rect.width / 2f - NestRoomsJson.PictureWidth / 2f) / NestRoomsJson.PixelsPerUnit,
                (NestRoomsJson.PictureHeight / 2f - rect.y - rect.height / 2f) / NestRoomsJson.PixelsPerUnit, 0f);
        }

        // A sheet's frames (<file>_0, <file>_1, ... as ImportSheet names them), in order.
        private static Sprite[] LoadFrames(string file)
        {
            string path = ArtFolder + "/" + file;
            string baseName = Path.GetFileNameWithoutExtension(file);
            var byName = new Dictionary<string, Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    byName[sprite.name] = sprite;
                }
            }
            var frames = new List<Sprite>();
            while (byName.TryGetValue(baseName + "_" + frames.Count, out Sprite frame))
            {
                frames.Add(frame);
            }
            if (frames.Count == 0)
            {
                throw new FileNotFoundException("No frames in " + path + " (is it imported as a sheet?)");
            }
            return frames.ToArray();
        }

        // Sets a serialized Vector2 array by name.
        private static void SetVector2Array(Object target, string name, Vector2[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null || !property.isArray)
            {
                throw new MissingFieldException(target.GetType().Name, name);
            }
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).vector2Value = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
                    case float real: property.floatValue = real; break;
                    case Vector2Int point: property.vector2IntValue = point; break;
                    case int number: property.intValue = number; break;
                    case Enum choice: property.intValue = Convert.ToInt32(choice); break;
                    default: throw new ArgumentException(name + " has a value this builder cannot set: " + value);
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Sets a serialized array of object references by name.
        private static void SetArray(Object target, string name, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null || !property.isArray)
            {
                throw new MissingFieldException(target.GetType().Name, name);
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
