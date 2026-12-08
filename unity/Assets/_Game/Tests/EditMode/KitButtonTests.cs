using HoldTheHill.Features.Kingdoms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A kit button shows the kit's pieces at their art colour (PM finding, coordinator call 12-08): the tint the
    /// colour transition left on the graphic (the World Map's buttons rest at 0.8 grey) is cleared when the kit
    /// goes on, and the button's own colours come back when it goes off.
    /// </summary>
    public class KitButtonTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private static readonly Color MapRest = new Color(0.8f, 0.8f, 0.8f, 1f);

        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            KingdomTheme.Set(null);
        }

        [TearDown]
        public void TearDown()
        {
            KingdomTheme.Set(null);
            if (_go != null)
            {
                Object.DestroyImmediate(_go);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AKitButton_DrawsItsFaceUntinted_AndGivesTheTintBackWithNoKit(bool interactable)
        {
            KingdomUiKit kit = FireKit();
            _go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var image = _go.GetComponent<Image>();
            var button = _go.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.interactable = interactable;
            ColorBlock colours = button.colors;
            colours.normalColor = MapRest;   // the World Map's FrameButtons
            colours.disabledColor = new Color(0.42f, 0.42f, 0.42f, 0.75f);
            button.colors = colours;
            var part = _go.AddComponent<KitButton>();

            // The tint the colour transition leaves on the graphic before the kit goes on.
            image.canvasRenderer.SetColor(interactable ? colours.normalColor : colours.disabledColor);

            KingdomTheme.Set(kit);
            part.Apply();
            Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition);
            Assert.AreEqual(Color.white, image.canvasRenderer.GetColor(), "The kit's face should draw at its art colour.");
            Assert.AreEqual(Color.white, button.colors.normalColor);
            Assert.AreEqual(Color.white, button.colors.disabledColor);
            Assert.AreEqual(1f, button.colors.colorMultiplier);

            KingdomTheme.Set(null);
            part.Apply();
            Assert.AreEqual(Selectable.Transition.ColorTint, button.transition);
            Assert.AreEqual(MapRest, button.colors.normalColor, "With no kit the button's own colours come back.");
            Assert.AreEqual(colours.disabledColor, button.colors.disabledColor);
        }

        private static KingdomUiKit FireKit()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster);
            KingdomUiKit kit = roster.Find("fire")?.UiKit;
            Assert.IsNotNull(kit, "Fire has no UI kit; run Build UI Kits.");
            return kit;
        }
    }
}
