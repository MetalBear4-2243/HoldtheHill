using System;
using System.Globalization;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.SkillTree;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The side card on the Amber Sky page: the node's tree, its drop and creature, name, effect line (with its value filled
    /// in), cost, why it cannot be bought or refunded, and one Set in amber / Refund button.
    /// <see cref="SkillTreePage"/> says what to show and does the buying.
    /// </summary>
    public class SkillNodeCard : MonoBehaviour
    {
        private const string ValueToken = "{value}";
        private const string StarterToken = "{starter}";

        // The card keeps one height (CardHeight, the old fixed size) so its bottom edge never moves. The
        // effect line, cost and status stack under the name, with no gap under the effect; any spare room
        // sits between the status and the button, which is pinned to the card's bottom. Distances are card
        // units from the top of the card's body (the frame's child, inset by BodyInset on every side). The
        // effect box grows with its text from one line up to MaxDescriptionHeight; longer text shrinks to
        // fit (TMP auto size). With the tallest box the status ends 18 units above the button.
        public const float CardHeight = 640f;
        public const float BodyInset = 3f;
        public const float DescriptionTop = 241f;
        public const float MinDescriptionHeight = 40f;
        public const float MaxDescriptionHeight = 152f;
        public const float CostGap = 8f;
        public const float ButtonBottomInset = 35f;

        [SerializeField] private Image _accent;
        [SerializeField] private TMP_Text _tree;
        [SerializeField] private TMP_Text _name;
        [Tooltip("The selected node's drop frame for its state, at 2x.")]
        [SerializeField] private Image _nodeFrame;
        [Tooltip("The selected node's creature over the drop. Hidden for the root gem, whose Queen is painted in.")]
        [SerializeField] private Image _nodeIcon;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _cost;
        [Tooltip("The cost row (drop and amount), placed under the effect line.")]
        [SerializeField] private RectTransform _costRow;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _action;
        [SerializeField] private TMP_Text _actionLabel;

        private static readonly Color ReasonColour = new Color(1f, 0.62f, 0.45f, 1f);
        private static readonly Color OwnedColour = new Color(1f, 0.85f, 0.5f, 1f);

        /// <summary>The Set in amber / Refund button was pressed.</summary>
        public event Action ActionPressed;

        private void OnEnable()
        {
            _action.onClick.AddListener(HandleAction);
        }

        private void OnDisable()
        {
            _action.onClick.RemoveListener(HandleAction);
        }

        /// <summary>
        /// Shows one node. <paramref name="reason"/> is the line under the cost: why the button is off,
        /// or empty. <paramref name="canAct"/> turns the button on. <paramref name="frame"/> and
        /// <paramref name="icon"/> are the node's own sprites for its state (null hides each).
        /// </summary>
        public void Show(SkillNodeData node, string treeName, Color treeColour, NodeState state, bool canAct, string reason,
            Sprite frame, Sprite icon)
        {
            if (node == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            _accent.color = treeColour;
            _tree.text = treeName;
            _tree.color = treeColour;
            _name.text = node.DisplayName;
            SetSprite(_nodeFrame, frame);
            SetSprite(_nodeIcon, icon);
            _description.text = FormatDescription(node);
            _cost.text = string.Format(UiStrings.AmberCountFormat, node.Cost);

            bool owned = state == NodeState.Owned;
            _actionLabel.text = owned ? UiStrings.Refund : UiStrings.Buy;
            _action.interactable = canAct;

            if (string.IsNullOrEmpty(reason) && owned)
            {
                _status.text = UiStrings.Owned;
                _status.color = OwnedColour;
            }
            else
            {
                _status.text = reason ?? "";
                _status.color = ReasonColour;
            }

            FitToText();
        }

        /// <summary>
        /// Sizes the effect box to its text (one line up to <see cref="MaxDescriptionHeight"/>, in whole
        /// 2-unit steps) and stacks the cost and status under it. The card's height and its button, which
        /// is pinned to the card's bottom, do not move.
        /// </summary>
        private void FitToText()
        {
            RectTransform text = _description.rectTransform;
            float wanted = _description.GetPreferredValues(text.rect.width, 0f).y;
            float height = Mathf.Ceil(Mathf.Clamp(wanted, MinDescriptionHeight, MaxDescriptionHeight) / 2f) * 2f;
            text.sizeDelta = new Vector2(text.sizeDelta.x, height);
            text.anchoredPosition = new Vector2(text.anchoredPosition.x, -DescriptionTop);

            float y = DescriptionTop + height + CostGap;
            y = PlaceBelow(_costRow, y);
            PlaceBelow(_status.rectTransform, y);
        }

        // Puts a top-pinned rect's top edge this far below the body's top; returns where its bottom is.
        private static float PlaceBelow(RectTransform rect, float top)
        {
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
            return top + rect.sizeDelta.y;
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void HandleAction()
        {
            ActionPressed?.Invoke();
        }

        /// <summary>
        /// The node's description with <c>{value}</c> replaced by its first effect's value: percentages
        /// and plain adds as numbers (no decimals when whole), a sell refund fraction as points (0.10 is
        /// "10 points"). Text without the token comes back as it is.
        /// </summary>
        public static string FormatDescription(SkillNodeData node)
        {
            return FormatDescription(node, KingdomCatalogue.StarterTowerName(ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : null));
        }

        /// <summary>
        /// As above, with <c>{starter}</c> replaced by <paramref name="starterTower"/>: the leading kingdom's first
        /// roster tower (the Founding Swarm's free build is an Ember Guard, a Chisel Bite or a Bivouac).
        /// </summary>
        public static string FormatDescription(SkillNodeData node, string starterTower)
        {
            if (node == null || string.IsNullOrEmpty(node.Description))
            {
                return "";
            }

            string text = node.Description.Replace(StarterToken, string.IsNullOrEmpty(starterTower) ? KingdomCatalogue.PlainStarterTower : starterTower);
            if (!text.Contains(ValueToken) || node.Effects == null || node.Effects.Count == 0)
            {
                return text;
            }

            StatModifierSpec effect = node.Effects[0];
            string value = effect.Op == ModOp.Add && effect.Stat == StatId.SellRefund
                ? string.Format(UiStrings.AmountPointsFormat, Number(effect.Value * 100f))
                : Number(effect.Value);
            return text.Replace(ValueToken, value);
        }

        private static string Number(float value)
        {
            // Round first so 0.1 * 100 reads 10, not 10.0000002.
            double rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            return rounded.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
