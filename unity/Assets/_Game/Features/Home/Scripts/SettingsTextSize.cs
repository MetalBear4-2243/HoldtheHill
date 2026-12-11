using System.Collections.Generic;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Kingdoms;
using Nilly.GameUiKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Settings "UI size" (Small / Normal / Large) on a canvas laid out at a fixed 1920x1080 reference, where
    /// nothing has room to grow (the world map, the kingdom page, Amber Sky). It scales the words, not the boxes:
    /// each text is drawn <see cref="ScaleFor"/> times bigger inside the same box on screen, so the layout never
    /// moves. Texts that shrink to fit their box stay fitted; the rest grow. The pixel-font titles of a kit keep
    /// their whole-pixel size. The kit canvases (nest, rooms) use the kit's own whole-number scale instead
    /// (<see cref="NestSettingsLink"/>).
    /// </summary>
    /// <remarks>
    /// Links to the Bootstrap settings like <see cref="NestSettingsLink"/>: until <see cref="GameSettingsBridge.Current"/>
    /// exists, and whenever it changes, it links again from Update (a comparison per frame, no allocation).
    /// Texts made after the first apply (none on these screens) keep their own size until the next change.
    /// </remarks>
    [DisallowMultipleComponent]
    public class SettingsTextSize : MonoBehaviour
    {
        /// <summary>Small: the world map's 24-unit floor still reads 21 px at 1080p (AX 5).</summary>
        public const float SmallScale = 0.9f;
        public const float LargeScale = 1.15f;

        private struct Entry
        {
            public RectTransform Rect;
            public Vector3 Scale;
            public Vector2 SizeDelta;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private bool _captured;
        private int _offset;
        private int _screenWidth;
        private int _screenHeight;

        private GameSettingsBridge _linkedBridge;
        private SettingsModel _model;

        /// <summary>The UI size now shown: -1 Small, 0 Normal, +1 Large.</summary>
        public int Offset => _offset;

        /// <summary>How much bigger the words draw for a UI size (-1, 0, +1).</summary>
        public static float ScaleFor(int offset) => offset < 0 ? SmallScale : offset > 0 ? LargeScale : 1f;

        private void Update()
        {
            if (_model == null || _linkedBridge == null || _linkedBridge != GameSettingsBridge.Current)
            {
                Relink();
            }

            // A new window size moves stretched boxes: put the words back in step.
            if (_offset != 0 && (Screen.width != _screenWidth || Screen.height != _screenHeight))
            {
                int offset = _offset;
                Apply(0);
                Apply(offset);
            }
        }

        private void OnDisable()
        {
            Unlink();
        }

        private void Relink()
        {
            Unlink();
            GameSettingsBridge bridge = GameSettingsBridge.Current;
            if (bridge == null || bridge.Host == null || bridge.Host.Model == null)
            {
                return;
            }

            _linkedBridge = bridge;
            _model = bridge.Host.Model;
            _model.Changed += FromModel;
            FromModel();
        }

        private void Unlink()
        {
            if (_model != null)
            {
                _model.Changed -= FromModel;
                _model = null;
            }
            _linkedBridge = null;
        }

        private void FromModel()
        {
            if (_model != null)
            {
                Apply(_model.UiScaleOffset);
            }
        }

        /// <summary>Shows a UI size (-1 Small, 0 Normal, +1 Large). Public for tests and the offscreen renders.</summary>
        public void Apply(int offset)
        {
            offset = Mathf.Clamp(offset, -1, 1);
            if (offset == _offset && (offset == 0 || _captured))
            {
                return;
            }

            Capture();
            float scale = ScaleFor(offset);
            foreach (Entry entry in _entries)
            {
                if (entry.Rect == null)
                {
                    continue;
                }

                entry.Rect.localScale = entry.Scale;
                entry.Rect.sizeDelta = entry.SizeDelta;
                if (offset == 0)
                {
                    continue;
                }

                // Bigger glyphs, the same box on screen: scale up, then shrink the box's own size to match.
                entry.Rect.localScale = new Vector3(entry.Scale.x * scale, entry.Scale.y * scale, entry.Scale.z);
                Vector2 size = entry.Rect.rect.size;
                entry.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x / scale);
                entry.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y / scale);
            }

            _offset = offset;
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text is TextMeshPro || !Scales(text))
                {
                    continue;
                }

                RectTransform rect = text.rectTransform;
                _entries.Add(new Entry { Rect = rect, Scale = rect.localScale, SizeDelta = rect.sizeDelta });
            }
        }

        // Not a text a layout group places (it would undo the box), not a kit pixel-font title or body (it keeps
        // whole pixels), and not a text with a nested canvas scaler of its own.
        private static bool Scales(TMP_Text text)
        {
            Transform parent = text.transform.parent;
            if (parent != null && parent.GetComponent<LayoutGroup>() != null)
            {
                return false;
            }

            KitText kit = text.GetComponent<KitText>();
            return kit == null || kit.TextRole == KitText.Role.Small;
        }
    }
}
