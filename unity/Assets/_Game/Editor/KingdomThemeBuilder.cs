using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Puts the kingdom-kit components on the battle UI so it wears the chosen kingdom's UI kit
    /// (<see cref="KingdomThemeSource"/> on the canvas, <see cref="KitElement"/>s on the parts below). Called by
    /// <see cref="KingdomSelectBuilder"/>. Which kit piece dresses what:
    /// <list type="bullet">
    /// <item>Next Wave, the power-up slot, every menu and tower-card button: button pieces, labels in the body font.</item>
    /// <item>Pause and result menus: a dialog frame behind them (clear without a kit), titles in the title font.</item>
    /// <item>Tower card: panel. Controls help: tooltip. Queen bar: health bar frame and fill.</item>
    /// <item>Shop (Adam's TowerList and TowerCardBase prefabs): panel, resource plate, card pad and well, button pieces, tooltip.</item>
    /// </list>
    /// The Honeydew and wave lines float on the map with the team's outlined font and are left alone; so are the
    /// home title and level pages (Nilly's rule: Title and Settings keep the shared look).
    /// </summary>
    internal static class KingdomThemeBuilder
    {
        private const string TowerListPrefabPath = "Assets/_Game/Features/UI/TowerListPrefab/TowerList.prefab";
        private const string TowerCardPrefabPath = "Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab";
        private const string DialogFrameName = "Kit Frame";

        private static readonly string[] HudButtons =
        {
            "Next Wave Button", "Power-up Slot", "Upgrade Button", "Sell Button", "Burrow Button",
            "Order First", "Order Last", "Order Closest",
        };

        /// <summary>Dresses the open UI scene. The caller saves it.</summary>
        internal static void DressUiScene(Canvas canvas, KingdomRoster roster)
        {
            KingdomThemeSource source = canvas.GetComponent<KingdomThemeSource>();
            if (source == null)
            {
                source = canvas.gameObject.AddComponent<KingdomThemeSource>();
            }

            // FX3 (12-08), coordinator call for Nilly to overturn: with no kingdom chosen, every battle (the tutorial
            // too) wears the plain kit, as the World Map does, not the team's art.
            source.SetRosterForBuilder(roster, plainWhenNone: true);
            EditorUtility.SetDirty(source);

            foreach (string name in HudButtons)
            {
                foreach (Button button in FindAll<Button>(canvas.transform, name))
                {
                    KitDressing.Button(button);
                }
            }

            DressMenu(canvas.transform.Find("Pause Menu"), new Vector2(0f, 10f), new Vector2(780f, 540f));
            DressMenu(canvas.transform.Find("Result"), new Vector2(0f, 30f), new Vector2(1320f, 460f));

            foreach (Image card in FindAll<Image>(canvas.transform, "Tower Card"))
            {
                KitDressing.Image(card, KitSlot.Panel);
                foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.GetComponentInParent<Button>(true) == null)
                    {
                        KitDressing.Text(text, KitText.Role.Small, KitSlot.Panel);
                    }
                }
            }

            foreach (Image help in FindAll<Image>(canvas.transform, "Controls Help"))
            {
                KitDressing.Image(help, KitSlot.Tooltip);
                foreach (TMP_Text text in help.GetComponentsInChildren<TMP_Text>(true))
                {
                    KitDressing.Text(text, KitText.Role.Small, KitSlot.Tooltip);
                }
            }

            foreach (Image bar in FindAll<Image>(canvas.transform, "Queen Bar"))
            {
                KitDressing.Image(bar, KitSlot.BarHealthFrame);
                Transform fill = bar.transform.Find("Fill");
                if (fill != null && fill.TryGetComponent(out Image fillImage))
                {
                    KitDressing.Image(fillImage, KitSlot.BarHealthFill);
                }

                Transform label = bar.transform.Find("Label");
                if (label != null && label.TryGetComponent(out TMP_Text labelText))
                {
                    KitDressing.Text(labelText, KitText.Role.Body, KitSlot.BarHealthFrame, useKitColour: false);
                }
            }
        }

        // A menu on a full-screen dimmer: a dialog frame behind its parts, the title in the title font, buttons and
        // other lines in the body font. The kingdom line on the result panel keeps its gold.
        private static void DressMenu(Transform root, Vector2 position, Vector2 size)
        {
            Transform panel = root != null ? root.Find("Panel") : null;
            if (panel == null)
            {
                Debug.LogWarning($"No menu panel under {(root != null ? root.name : "(missing)")}; menu not dressed.");
                return;
            }

            KitDressing.Frame(panel, DialogFrameName, position, size, KitSlot.Dialog);
            foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            {
                KitDressing.Button(button);
            }

            foreach (TMP_Text text in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponentInParent<Button>(true) != null)
                {
                    continue;
                }

                bool title = text.name == "Title";
                bool keepColour = text.name == KingdomSelectBuilder.UnlockLineName;
                KitDressing.Text(text, title ? KitText.Role.Title : KitText.Role.Body, KitSlot.Dialog, !keepColour);
            }
        }

        /// <summary>Dresses the shop prefabs (Adam's): the list frame, the Honeydew plate and each tower card.</summary>
        internal static void DressShopPrefabs()
        {
            DressPrefab(TowerListPrefabPath, root =>
            {
                foreach (Image image in FindAll<Image>(root.transform, "TowerListBackground"))
                {
                    KitDressing.Image(image, KitSlot.Panel);
                }

                foreach (Image image in FindAll<Image>(root.transform, "BalanceBox"))
                {
                    KitDressing.Image(image, KitSlot.ResourcePlate);
                }

                foreach (TMP_Text text in FindAll<TMP_Text>(root.transform, "BalanceAmount"))
                {
                    KitDressing.Text(text, KitText.Role.Body, KitSlot.ResourcePlate);
                }
            });

            DressPrefab(TowerCardPrefabPath, root =>
            {
                // The card root is the background (TowerCardUI tints it while picked); its name and cost
                // lines sit straight on it. The click Button is a child.
                if (root.TryGetComponent(out Image background))
                {
                    // F6 (12-08): the card's own pad (HudLayoutBuilder dresses it the same way).
                    KitDressing.Image(background, KitSlot.CardPad);
                }

                // Small text keeps the team font and takes the kit colour (Nilly 12-06: the pixel fonts
                // were too hard to read small). The name is hidden on the card; it shows in the hover box.
                foreach (string line in new[] { "towerName", "realcost" })
                {
                    foreach (TMP_Text text in FindAll<TMP_Text>(root.transform, line))
                    {
                        KitDressing.Text(text, KitText.Role.Small, KitSlot.Panel);
                    }
                }

                foreach (Image image in FindAll<Image>(root.transform, "TowerIconPad"))
                {
                    KitDressing.Image(image, KitSlot.CardWell, animate: false);
                }

                foreach (Image image in FindAll<Image>(root.transform, "DescriptionBox"))
                {
                    KitDressing.Image(image, KitSlot.Tooltip);
                    foreach (TMP_Text text in image.GetComponentsInChildren<TMP_Text>(true))
                    {
                        KitDressing.Text(text, KitText.Role.Small, KitSlot.Tooltip);
                    }
                }
            });
        }

        private static void DressPrefab(string path, System.Action<GameObject> dress)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning($"No prefab at {path}; shop not dressed.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                dress(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static System.Collections.Generic.List<T> FindAll<T>(Transform root, string name) where T : Component
        {
            var found = new System.Collections.Generic.List<T>();
            foreach (T component in root.GetComponentsInChildren<T>(true))
            {
                if (component.name == name)
                {
                    found.Add(component);
                }
            }

            return found;
        }
    }
}
