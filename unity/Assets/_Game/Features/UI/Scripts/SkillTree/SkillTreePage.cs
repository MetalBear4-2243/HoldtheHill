using System;
using System.Collections.Generic;
using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.SkillTree;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Amber Sky, the skill tree page on the home screen: the Queen root, the three trunk
    /// constellations and the chosen kingdom's crown on a night sky. Spend amber to set a node in
    /// amber; refunds are free. <see cref="HomeScreen"/> shows and hides it.
    /// </summary>
    /// <remarks>
    /// Buying and refunding go through <see cref="SkillTreeRule"/>, then <see cref="SkillTreeStats.Refresh()"/>,
    /// then <see cref="SaveStore.Save"/>. Every crown's nodes are in the scene (built by the skill tree
    /// builder); only the chosen kingdom's crown is switched on, or the dim "Uncharted" cluster when
    /// there is none. Arrow keys and the stick move along the lines (explicit navigation, made when
    /// the page opens); Submit buys, Cancel goes back. Hovering a node previews it on the card.
    /// </remarks>
    public class SkillTreePage : MonoBehaviour
    {
        [Tooltip("Used when SkillTreeCatalogue.Current is not set (the Bootstrap scene sets it).")]
        [SerializeField] private SkillTreeCatalogue _catalogue;

        [Tooltip("Kingdom crests and names.")]
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("Every node on the page: the trunk and all crowns.")]
        [SerializeField] private List<SkillNodeView> _nodes = new List<SkillNodeView>();

        [Header("Crowns")]
        [Tooltip("One group per crown, in the same order as Crown Ids.")]
        [SerializeField] private List<GameObject> _crownGroups = new List<GameObject>();
        [SerializeField] private List<string> _crownIds = new List<string>();
        [Tooltip("The dim cluster shown when the chosen kingdom has no crown, or none is chosen.")]
        [SerializeField] private GameObject _uncharted;
        [SerializeField] private Image _crownCrest;
        [SerializeField] private TMP_Text _crownName;

        [Header("Top bar")]
        [SerializeField] private TMP_Text _amberCount;
        [SerializeField] private RectTransform _amberCounter;
        [SerializeField] private Image _kingdomCrest;
        [SerializeField] private Button _refundAll;
        [SerializeField] private Button _back;

        [Header("Card and sound")]
        [SerializeField] private SkillNodeCard _card;
        [Tooltip("Played when a node is set in amber. Reuses an existing chime.")]
        [SerializeField] private SoundEffectSO _unlockSound;

        private const float CounterPunchSeconds = 0.3f;
        private const float LinkedMinDot = 0.35f;
        private const float AnyMinDot = 0.55f;
        private static readonly Vector2 ReferenceCentre = new Vector2(960f, 540f);

        private const float DisabledFade = 0.4f;
        private const string AntsSuffix = " Ants";

        private SkillNodeView _selected;
        private SkillNodeView _hovered;
        private int _shownAmber = -1;
        private float _punchTime = -1f;

        /// <summary>The player pressed Back or Cancel.</summary>
        public event Action BackPressed;

        private SkillTreeCatalogue Catalogue => SkillTreeCatalogue.Current != null ? SkillTreeCatalogue.Current : _catalogue;

        private void OnEnable()
        {
            foreach (SkillNodeView node in _nodes)
            {
                node.Selected += HandleSelected;
                node.HoverStarted += HandleHoverStarted;
                node.HoverEnded += HandleHoverEnded;
                node.BuyRequested += HandleBuyRequested;
                node.BackRequested += HandleBackRequested;
            }

            _refundAll.onClick.AddListener(RefundAll);
            _back.onClick.AddListener(HandleBack);
            _card.ActionPressed += HandleCardAction;

            _hovered = null;
            _shownAmber = -1;
            ShowCrown();
            BuildNavigation();
            Redraw();
            Select(FirstSelection());
        }

        private void OnDisable()
        {
            foreach (SkillNodeView node in _nodes)
            {
                node.Selected -= HandleSelected;
                node.HoverStarted -= HandleHoverStarted;
                node.HoverEnded -= HandleHoverEnded;
                node.BuyRequested -= HandleBuyRequested;
                node.BackRequested -= HandleBackRequested;
            }

            _refundAll.onClick.RemoveListener(RefundAll);
            _back.onClick.RemoveListener(HandleBack);
            _card.ActionPressed -= HandleCardAction;

            // Leave no hidden node holding the keyboard focus for the next page.
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null
                && events.currentSelectedGameObject.transform.IsChildOf(transform))
            {
                events.SetSelectedGameObject(null);
            }

            if (_selected != null)
            {
                _selected.SetSelected(false);
                _selected = null;
            }
        }

        private void Update()
        {
            // A click on empty sky drops the uGUI selection; keep the keys and stick working.
            if (_selected != null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                EventSystem.current.SetSelectedGameObject(_selected.gameObject);
            }

            if (_punchTime < 0f || _amberCounter == null)
            {
                return;
            }

            _punchTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_punchTime / CounterPunchSeconds);
            float scale = 1f + 0.18f * (1f - t) * (1f - t);
            _amberCounter.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f)
            {
                _punchTime = -1f;
            }
        }

        // ---- Crown ----------------------------------------------------------------------------

        private string ChosenKingdom => SkillTreeStats.ActiveKingdom(SaveStore.Data);

        private void ShowCrown()
        {
            string kingdom = ChosenKingdom;
            SkillTreeCatalogue catalogue = Catalogue;
            SkillTreeData crown = catalogue != null ? catalogue.CrownFor(kingdom) : null;

            bool shown = false;
            for (int i = 0; i < _crownGroups.Count; i++)
            {
                bool on = crown != null && i < _crownIds.Count && _crownIds[i] == crown.Id;
                if (_crownGroups[i] != null)
                {
                    _crownGroups[i].SetActive(on);
                }

                shown |= on;
            }

            if (_uncharted != null)
            {
                _uncharted.SetActive(!shown);
            }

            KingdomData data = _roster != null && !string.IsNullOrEmpty(kingdom) ? _roster.Find(kingdom) : null;
            Sprite crest = data != null ? data.Crest : null;

            if (_crownCrest != null)
            {
                _crownCrest.sprite = crest;
                _crownCrest.gameObject.SetActive(shown && crest != null);
            }

            if (_crownName != null)
            {
                _crownName.gameObject.SetActive(shown);
                if (shown)
                {
                    _crownName.text = CrownTitle(crown.DisplayName, data != null ? data.DisplayName : null);
                    _crownName.color = crown.BranchColour;
                }
            }

            if (_kingdomCrest != null)
            {
                _kingdomCrest.sprite = crest;
                _kingdomCrest.gameObject.SetActive(crest != null);
            }
        }

        /// <summary>
        /// The crown's label under its constellation, "Fire Crown": the crown's short name, or when it has
        /// none the kingdom's name without " Ants" ("Carpenter Ants" gives "Carpenter").
        /// </summary>
        public static string CrownTitle(string crownName, string kingdomName)
        {
            string shortName = crownName;
            if (string.IsNullOrEmpty(shortName))
            {
                shortName = kingdomName ?? "";
                if (shortName.EndsWith(AntsSuffix, StringComparison.Ordinal))
                {
                    shortName = shortName.Substring(0, shortName.Length - AntsSuffix.Length);
                }
            }

            return string.Format(UiStrings.CrownNameFormat, shortName);
        }

        // ---- Drawing --------------------------------------------------------------------------

        private void Redraw()
        {
            SaveData data = SaveStore.Data;
            foreach (SkillNodeView node in _nodes)
            {
                if (node.gameObject.activeInHierarchy)
                {
                    node.Show(NodeStates.StateOf(data, node.Node), data);
                }
            }

            int amber = data != null ? data.amber : 0;
            _amberCount.text = string.Format(UiStrings.AmberCountFormat, amber);
            if (_shownAmber >= 0 && amber != _shownAmber)
            {
                _punchTime = 0f;
            }

            _shownAmber = amber;
            _refundAll.interactable = data != null && data.ownedNodes != null && data.ownedNodes.Count > 0;
            ShowButtonState(_refundAll);
            ShowButtonState(_back);
            ShowCard();
        }

        private void ShowCard()
        {
            ShowCard(_hovered != null ? _hovered : _selected, SaveStore.Data);
        }

        /// <summary>
        /// Fills the card for <paramref name="view"/> (null hides it) as <paramref name="data"/> stands:
        /// the node's drop and creature for its state, its text, and whether the button acts. The page
        /// calls it with the hovered or selected node and the save; tests call it with their own data.
        /// </summary>
        public void ShowCard(SkillNodeView view, SaveData data)
        {
            if (view == null || view.Node == null)
            {
                _card.Show(null, "", Color.white, NodeState.Locked, false, "", null, null);
                return;
            }

            SkillTreeCatalogue catalogue = Catalogue;
            SkillNodeData node = view.Node;
            NodeState state = NodeStates.StateOf(data, node);
            SkillTreeData tree = TreeOf(catalogue, node);
            string treeName = tree != null ? TreeTitle(tree) : "";
            Color treeColour = tree != null ? tree.BranchColour : Color.white;

            bool canAct;
            string reason = "";
            switch (state)
            {
                case NodeState.Owned:
                    canAct = SkillTreeRule.CanRefund(data, catalogue, node);
                    if (!canAct)
                    {
                        SkillNodeData blocker = SkillTreeRule.RefundBlocker(data, catalogue, node);
                        reason = NodeStates.NeededByText(catalogue, blocker, SkillTreeStats.ActiveKingdom(data));
                    }

                    break;
                case NodeState.Affordable:
                    canAct = true;
                    break;
                case NodeState.Available:
                    canAct = false;
                    reason = UiStrings.NotEnoughAmber;
                    break;
                default:
                    canAct = false;
                    string needed = RequirementNames(node);
                    reason = needed.Length > 0 ? string.Format(UiStrings.NeedsFormat, needed) : "";
                    break;
            }

            _card.Show(node, treeName, treeColour, state, canAct, reason, view.StillFrame(state), view.StillIcon(state));
        }

        private string TreeTitle(SkillTreeData tree)
        {
            if (tree.Id != "trunk" && _roster != null)
            {
                KingdomData kingdom = _roster.Find(tree.Id);
                if (kingdom != null)
                {
                    return kingdom.DisplayName;
                }
            }

            return tree.DisplayName;
        }

        /// <summary>
        /// A top-bar button's outline (its own Image) and label fade while it is disabled. Its fill dims
        /// through the button's colour states, so it stays opaque and the outline never shows through.
        /// </summary>
        public static void ShowButtonState(Button button)
        {
            if (button == null)
            {
                return;
            }

            float alpha = button.interactable ? 1f : DisabledFade;
            var outline = button.GetComponent<Image>();
            if (outline != null && outline != button.targetGraphic)
            {
                Color colour = outline.color;
                colour.a = alpha;
                outline.color = colour;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                Color colour = label.color;
                colour.a = alpha;
                label.color = colour;
            }
        }

        // ---- Selection ------------------------------------------------------------------------

        private SkillNodeView FirstSelection()
        {
            SaveData data = SaveStore.Data;
            SkillNodeView root = null;
            foreach (SkillNodeView node in _nodes)
            {
                if (!node.gameObject.activeInHierarchy || node.Node == null)
                {
                    continue;
                }

                if (root == null)
                {
                    root = node;
                }

                NodeState state = NodeStates.StateOf(data, node.Node);
                if (state == NodeState.Affordable || state == NodeState.Available)
                {
                    return node;
                }
            }

            return root;
        }

        private void Select(SkillNodeView view)
        {
            if (view == null)
            {
                ShowCard();
                return;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(view.gameObject);
            }

            // Without an EventSystem (or when it already had this object) OnSelect does not fire.
            HandleSelected(view);
        }

        private void HandleSelected(SkillNodeView view)
        {
            if (_selected != null && _selected != view)
            {
                _selected.SetSelected(false);
            }

            _selected = view;
            _selected.SetSelected(true);
            ShowCard();
        }

        private void HandleHoverStarted(SkillNodeView view)
        {
            _hovered = view;
            ShowCard();
        }

        private void HandleHoverEnded(SkillNodeView view)
        {
            if (_hovered == view)
            {
                _hovered = null;
                ShowCard();
            }
        }

        // ---- Buying and refunding -------------------------------------------------------------

        private void HandleBuyRequested(SkillNodeView view)
        {
            TryBuy(view);
        }

        private void HandleCardAction()
        {
            SkillNodeView view = _hovered != null ? _hovered : _selected;
            if (view == null)
            {
                return;
            }

            if (view.State == NodeState.Owned)
            {
                TryRefund(view);
            }
            else
            {
                TryBuy(view);
            }

            // Keep the keyboard on the sky after a mouse click on the card.
            Select(view);
        }

        private void TryBuy(SkillNodeView view)
        {
            SaveData data = SaveStore.Data;
            if (view == null || !SkillTreeRule.Buy(data, view.Node))
            {
                return;
            }

            Commit();
            view.PlayFill();
            if (_unlockSound != null)
            {
                _unlockSound.Play();
            }
        }

        private void TryRefund(SkillNodeView view)
        {
            if (view == null || !SkillTreeRule.Refund(SaveStore.Data, Catalogue, view.Node))
            {
                return;
            }

            Commit();
        }

        private void RefundAll()
        {
            SkillTreeRule.RefundAll(SaveStore.Data, Catalogue);
            Commit();
            Select(_selected != null ? _selected : FirstSelection());
        }

        private void Commit()
        {
            SkillTreeStats.Refresh();
            SaveStore.Save();
            Redraw();
        }

        private void HandleBackRequested(SkillNodeView view)
        {
            HandleBack();
        }

        private void HandleBack()
        {
            BackPressed?.Invoke();
        }

        // ---- Navigation -----------------------------------------------------------------------

        // Arrow keys follow the lines first (a node's requirements and the nodes that require it),
        // then fall back to the nearest node that way.
        private void BuildNavigation()
        {
            var active = new List<SkillNodeView>();
            foreach (SkillNodeView node in _nodes)
            {
                if (node.gameObject.activeInHierarchy && node.Node != null)
                {
                    active.Add(node);
                }
            }

            var points = new List<Vector2>(active.Count);
            var index = new Dictionary<SkillNodeData, int>();
            for (int i = 0; i < active.Count; i++)
            {
                Vector2 sky = active[i].Node.SkyPosition;
                points.Add(new Vector2(sky.x - ReferenceCentre.x, ReferenceCentre.y - sky.y));
                index[active[i].Node] = i;
            }

            var links = new List<List<int>>(active.Count);
            for (int i = 0; i < active.Count; i++)
            {
                links.Add(new List<int>());
            }

            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Node.Requires == null)
                {
                    continue;
                }

                foreach (SkillNodeData requirement in active[i].Node.Requires)
                {
                    if (requirement != null && index.TryGetValue(requirement, out int j))
                    {
                        links[i].Add(j);
                        links[j].Add(i);
                    }
                }
            }

            var everyone = new List<int>(active.Count);
            for (int i = 0; i < active.Count; i++)
            {
                everyone.Add(i);
            }

            for (int i = 0; i < active.Count; i++)
            {
                var navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Neighbour(active, points, links[i], everyone, i, Vector2.up),
                    selectOnDown = Neighbour(active, points, links[i], everyone, i, Vector2.down),
                    selectOnLeft = Neighbour(active, points, links[i], everyone, i, Vector2.left),
                    selectOnRight = Neighbour(active, points, links[i], everyone, i, Vector2.right),
                };
                active[i].Selectable.navigation = navigation;
            }
        }

        private static Selectable Neighbour(List<SkillNodeView> active, List<Vector2> points, List<int> linked, List<int> everyone, int from, Vector2 direction)
        {
            int pick = SkillTreeNavigation.Pick(points, from, linked, direction, LinkedMinDot);
            if (pick < 0)
            {
                pick = SkillTreeNavigation.Pick(points, from, everyone, direction, AnyMinDot);
            }

            return pick >= 0 ? active[pick].Selectable : null;
        }

        // ---- Lookups --------------------------------------------------------------------------

        private static SkillTreeData TreeOf(SkillTreeCatalogue catalogue, SkillNodeData node)
        {
            if (catalogue == null)
            {
                return null;
            }

            if (catalogue.Trunk != null && catalogue.Trunk.Nodes.Contains(node))
            {
                return catalogue.Trunk;
            }

            foreach (SkillTreeData crown in catalogue.Crowns)
            {
                if (crown != null && crown.Nodes.Contains(node))
                {
                    return crown;
                }
            }

            return null;
        }

        // Every requirement's name, joined with " or ": owning any one of them opens the node.
        private static string RequirementNames(SkillNodeData node)
        {
            if (node.Requires == null)
            {
                return "";
            }

            var names = new List<string>();
            foreach (SkillNodeData requirement in node.Requires)
            {
                if (requirement != null)
                {
                    names.Add(requirement.DisplayName);
                }
            }

            return string.Join(UiStrings.OrSeparator, names);
        }
    }
}
