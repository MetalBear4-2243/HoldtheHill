using HoldTheHill.Features.Home;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Settings UI size on the fixed 1920x1080 screens (world map, kingdom page, Amber Sky): the words grow or
    /// shrink inside the same box on screen, and Normal puts every text back as built (AX 5).
    /// </summary>
    public class SettingsTextSizeTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        private (SettingsTextSize size, RectTransform point, RectTransform stretched) Build()
        {
            _root = new GameObject("Screen", typeof(RectTransform));
            ((RectTransform)_root.transform).sizeDelta = new Vector2(400f, 100f);
            SettingsTextSize size = _root.AddComponent<SettingsTextSize>();

            var pointObject = new GameObject("Point", typeof(RectTransform));
            pointObject.transform.SetParent(_root.transform, false);
            pointObject.AddComponent<TextMeshProUGUI>();
            var point = (RectTransform)pointObject.transform;
            point.anchorMin = point.anchorMax = new Vector2(0f, 1f);
            point.pivot = new Vector2(0f, 1f);
            point.anchoredPosition = new Vector2(10f, -10f);
            point.sizeDelta = new Vector2(200f, 40f);

            var stretchedObject = new GameObject("Stretched", typeof(RectTransform));
            stretchedObject.transform.SetParent(_root.transform, false);
            stretchedObject.AddComponent<TextMeshProUGUI>();
            var stretched = (RectTransform)stretchedObject.transform;
            stretched.anchorMin = Vector2.zero;
            stretched.anchorMax = Vector2.one;
            stretched.offsetMin = new Vector2(20f, 10f);
            stretched.offsetMax = new Vector2(-20f, -10f);
            return (size, point, stretched);
        }

        [Test]
        public void Large_DrawsTheWordsBigger_InTheSameBoxOnScreen()
        {
            (SettingsTextSize size, RectTransform point, RectTransform stretched) = Build();
            Vector2 pointBox = point.rect.size;
            Vector2 stretchedBox = stretched.rect.size;
            Vector2 pointCorner = point.anchoredPosition;

            size.Apply(1);

            float scale = SettingsTextSize.LargeScale;
            Assert.AreEqual(scale, point.localScale.x, 1e-4f);
            Assert.AreEqual(scale, stretched.localScale.y, 1e-4f);
            Assert.AreEqual(pointBox.x, point.rect.width * scale, 0.01f);
            Assert.AreEqual(pointBox.y, point.rect.height * scale, 0.01f);
            Assert.AreEqual(stretchedBox.x, stretched.rect.width * scale, 0.01f);
            Assert.AreEqual(stretchedBox.y, stretched.rect.height * scale, 0.01f);
            Assert.AreEqual(pointCorner, point.anchoredPosition, "The box moved.");
            Assert.AreEqual(1, size.Offset);
        }

        [Test]
        public void Normal_PutsEveryTextBackAsBuilt()
        {
            (SettingsTextSize size, RectTransform point, RectTransform stretched) = Build();
            Vector2 pointSize = point.sizeDelta;
            Vector2 stretchedMin = stretched.offsetMin;
            Vector2 stretchedMax = stretched.offsetMax;

            size.Apply(1);
            size.Apply(-1);
            size.Apply(0);

            Assert.AreEqual(Vector3.one, point.localScale);
            Assert.AreEqual(pointSize, point.sizeDelta);
            Assert.AreEqual(Vector3.one, stretched.localScale);
            Assert.AreEqual(stretchedMin, stretched.offsetMin);
            Assert.AreEqual(stretchedMax, stretched.offsetMax);
            Assert.AreEqual(0, size.Offset);
        }

        [Test]
        public void Small_KeepsTheScreensSmallestText_At21PxOrMore()
        {
            // The world map builds no text under 24 units at the 1080p reference (WorldMapBuilder.TextSize).
            Assert.GreaterOrEqual(24f * SettingsTextSize.ScaleFor(-1), 21f);
            Assert.Greater(SettingsTextSize.ScaleFor(1), 1f);
            Assert.AreEqual(1f, SettingsTextSize.ScaleFor(0));
        }
    }
}
