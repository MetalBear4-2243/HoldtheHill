using System;
using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.SkillTree;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// One amber drop on the sky: its frame and creature for its state, the lines up to its requirements,
    /// and its motion (the 4-frame halo while affordable, the 6-frame fill when bought). Selecting it (keys,
    /// stick or click) or hovering it tells the page; Submit or a double click asks to buy it; Cancel asks to
    /// go back.
    /// </summary>
    /// <remarks>
    /// Sits on the same object as its <see cref="Selectable"/>, so uGUI navigation lands here. Every sprite
    /// is assigned by the skill tree builder. Motion swaps whole frames on unscaled time and never scales
    /// the art, so the 2x pixels stay square and a paused game never freezes the menu.
    /// </remarks>
    public class SkillNodeView : MonoBehaviour, ISelectHandler, IPointerEnterHandler, IPointerExitHandler,
        IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        [SerializeField] private SkillNodeData _node;
        [SerializeField] private Selectable _selectable;

        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [Tooltip("The gold corner brackets shown while the node holds the keyboard and controller selection.")]
        [SerializeField] private Image _focus;
        [Tooltip("Shown inside the drop only when its icon slot has no creature to show. Unwired on the root gem.")]
        [SerializeField] private TMP_Text _cost;

        [SerializeField] private NodeFrameSet _frames = new NodeFrameSet();

        [Tooltip("The brown silhouette shown on available nodes. Owned nodes show the node's Icon.")]
        [SerializeField] private Sprite _iconAvailable;
        [Tooltip("The faint indigo ghost shown on locked nodes.")]
        [SerializeField] private Sprite _iconLocked;

        [Tooltip("One line per entry of the node's Requires, in the same order.")]
        [SerializeField] private List<Image> _lines = new List<Image>();
        [Tooltip("Line texture once both ends are owned: amber on the trunk, the kingdom's colour in a crown.")]
        [SerializeField] private Sprite _lineLit;
        [Tooltip("The dark dashed line.")]
        [SerializeField] private Sprite _lineUnlit;

        private static readonly Color LockedText = new Color(0.55f, 0.62f, 0.75f, 0.7f);
        private static readonly Color AvailableText = new Color(1f, 0.93f, 0.8f, 1f);

        private const float PulseFrameSeconds = 0.3f;
        private const float FillSeconds = 0.35f;

        // The fill shows the silhouette until the amber is this far up, then the creature in colour.
        private const int FillColourFrame = 3;

        private NodeState _state = NodeState.Locked;
        private bool _selected;
        private float _fillTime = -1f;
        private float _pulseStart;
        private int _shownFrame = -1;
        private bool _settled;

        public SkillNodeData Node => _node;
        public Selectable Selectable => _selectable;
        public NodeState State => _state;

        /// <summary>Took the uGUI selection (keys, stick, click, or the page).</summary>
        public event Action<SkillNodeView> Selected;

        public event Action<SkillNodeView> HoverStarted;
        public event Action<SkillNodeView> HoverEnded;

        /// <summary>Submit (Enter, gamepad south) or a double click: the player wants to buy it.</summary>
        public event Action<SkillNodeView> BuyRequested;

        /// <summary>Cancel (Esc, gamepad east): the player wants to leave the page.</summary>
        public event Action<SkillNodeView> BackRequested;

        private void OnEnable()
        {
            _pulseStart = Time.unscaledTime;
            _fillTime = -1f;
            ApplyMotion();
        }

        /// <summary>Draws the node for its state; <paramref name="data"/> decides which lines are lit.</summary>
        public void Show(NodeState state, SaveData data)
        {
            if (state == NodeState.Affordable && _state != NodeState.Affordable)
            {
                _pulseStart = Time.unscaledTime;
            }

            _state = state;
            bool owned = state == NodeState.Owned;
            bool open = state != NodeState.Locked;

            if (_cost != null)
            {
                // A fallback for a drop with an icon slot but no creature sprite. The root gem has its Queen
                // painted in (its icon object is off), so it never shows a number over its art.
                bool iconSlot = _icon != null && _icon.gameObject.activeSelf;
                _cost.gameObject.SetActive(!owned && iconSlot && IconFor(state) == null);
                if (_node != null)
                {
                    _cost.text = _node.Cost.ToString();
                }

                _cost.color = open ? AvailableText : LockedText;
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i] == null)
                {
                    continue;
                }

                SkillNodeData parent = _node != null && _node.Requires != null && i < _node.Requires.Count ? _node.Requires[i] : null;
                bool lit = owned && SkillTreeRule.IsOwned(data, parent);
                _lines[i].sprite = lit ? _lineLit : _lineUnlit;
            }

            _shownFrame = -1;
            ApplyMotion();
        }

        /// <summary>The still drop frame this node shows in <paramref name="state"/> (the card copies it).</summary>
        public Sprite StillFrame(NodeState state)
        {
            return FrameFor(state);
        }

        /// <summary>
        /// The creature this node shows over its drop in <paramref name="state"/>, or null for the root gem
        /// (the node with no requirement), whose Queen is painted into the frame.
        /// </summary>
        public Sprite StillIcon(NodeState state)
        {
            return IsRoot ? null : IconFor(state);
        }

        /// <summary>The Queen root gem: the one node with no requirement.</summary>
        public bool IsRoot => _node != null && (_node.Requires == null || _node.Requires.Count == 0);

        public void SetSelected(bool selected)
        {
            _selected = selected;
            ApplyMotion();
        }

        /// <summary>The "set in amber" fill: amber rises from the bottom, then the owned frame.</summary>
        public void PlayFill()
        {
            if (_frames.Fill == null || _frames.Fill.Length == 0)
            {
                return;
            }

            _fillTime = 0f;
            _shownFrame = -1;
            ApplyMotion();
        }

        private void Update()
        {
            // Idle (no pulse, no fill, not selected): nothing moves, so write nothing. The last
            // ApplyMotion, from Show, SetSelected or the frame the motion ended, left the rest look.
            bool moving = _state == NodeState.Affordable || _fillTime >= 0f || _selected;
            if (!moving)
            {
                if (!_settled)
                {
                    ApplyMotion();
                    _settled = true;
                }

                return;
            }

            _settled = false;
            if (_fillTime >= 0f)
            {
                _fillTime += Time.unscaledDeltaTime;
                if (_fillTime >= FillSeconds)
                {
                    _fillTime = -1f;
                    _shownFrame = -1;
                }
            }

            ApplyMotion();
        }

        // Frame numbers: 0 the state's still frame, 10+ a pulse frame, 20+ a fill frame. A frame is
        // written only when its number changes.
        private void ApplyMotion()
        {
            int frame = 0;
            if (_fillTime >= 0f)
            {
                int last = _frames.Fill.Length - 1;
                frame = 20 + Mathf.Min(last, (int)(_fillTime / FillSeconds * _frames.Fill.Length));
            }
            else if (_state == NodeState.Affordable && _frames.Pulse != null && _frames.Pulse.Length > 0)
            {
                int index = (int)((Time.unscaledTime - _pulseStart) / PulseFrameSeconds) % _frames.Pulse.Length;
                frame = 10 + index;
            }

            if (frame != _shownFrame)
            {
                _shownFrame = frame;
                DrawFrame(frame);
            }

            if (_focus != null)
            {
                _focus.enabled = _selected;
                if (_selected)
                {
                    // Through the renderer's alpha, so the breathing does not dirty the graphic every frame.
                    float breathe = 0.8f + 0.2f * HoldTheHill.Core.Animation.Glimmer.Wave();   // the shared slow swell
                    _focus.canvasRenderer.SetAlpha(breathe);
                }
            }
        }

        private void DrawFrame(int frame)
        {
            Sprite sprite;
            Sprite icon;
            if (frame >= 20)
            {
                int index = frame - 20;
                sprite = _frames.Fill[index];
                icon = index >= FillColourFrame ? IconFor(NodeState.Owned) : IconFor(NodeState.Available);
            }
            else if (frame >= 10)
            {
                sprite = _frames.Pulse[frame - 10];
                icon = IconFor(_state);
            }
            else
            {
                sprite = FrameFor(_state);
                icon = IconFor(_state);
            }

            if (_frame != null)
            {
                _frame.sprite = sprite;
                _frame.enabled = sprite != null;
            }

            if (_icon != null)
            {
                _icon.sprite = icon;
                _icon.enabled = icon != null;
            }
        }

        private Sprite FrameFor(NodeState state)
        {
            switch (state)
            {
                case NodeState.Owned:
                    return _frames.Owned;
                case NodeState.Locked:
                    return _frames.Locked;
                default:
                    return _frames.Available;
            }
        }

        private Sprite IconFor(NodeState state)
        {
            switch (state)
            {
                case NodeState.Owned:
                    return _node != null ? _node.Icon : null;
                case NodeState.Locked:
                    return _iconLocked;
                default:
                    return _iconAvailable;
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            Selected?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            HoverStarted?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            HoverEnded?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount >= 2)
            {
                BuyRequested?.Invoke(this);
            }
        }

        public void OnSubmit(BaseEventData eventData)
        {
            BuyRequested?.Invoke(this);
        }

        public void OnCancel(BaseEventData eventData)
        {
            BackRequested?.Invoke(this);
        }
    }
}
