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
    /// One amber drop on the sky: its outline, fill, glow and icon, the lines up to its requirements,
    /// and its motion (a slow pulse while affordable, a fill when bought). Selecting it (keys, stick or
    /// click) or hovering it tells the page; Submit or a double click asks to buy it; Cancel asks to go back.
    /// </summary>
    /// <remarks>
    /// Sits on the same object as its <see cref="Selectable"/>, so uGUI navigation lands here. Motion
    /// runs on unscaled time, so a paused or slowed game never freezes the menu.
    /// </remarks>
    public class SkillNodeView : MonoBehaviour, ISelectHandler, IPointerEnterHandler, IPointerExitHandler,
        IPointerClickHandler, ISubmitHandler, ICancelHandler
    {
        [SerializeField] private SkillNodeData _node;
        [SerializeField] private Selectable _selectable;

        [Tooltip("Holds the drawn parts; scaled by the pulse so the hit area stays put.")]
        [SerializeField] private RectTransform _body;
        [SerializeField] private Image _glow;
        [SerializeField] private Image _ring;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _selection;
        [SerializeField] private TMP_Text _cost;

        [Tooltip("Owned and available colour: amber on the trunk, the kingdom's colour in a crown.")]
        [SerializeField] private Color _colour = new Color(0.91f, 0.64f, 0.24f, 1f);

        [Tooltip("One line per entry of the node's Requires, in the same order.")]
        [SerializeField] private List<Image> _lines = new List<Image>();

        private static readonly Color LockedRing = new Color(0.42f, 0.50f, 0.66f, 0.55f);
        private static readonly Color LockedText = new Color(0.55f, 0.62f, 0.75f, 0.7f);
        private static readonly Color DarkLine = new Color(0.32f, 0.38f, 0.55f, 0.35f);
        private static readonly Color AvailableText = new Color(1f, 0.93f, 0.8f, 1f);

        private const float PulsePeriod = 1.2f;
        private const float PulseScale = 0.06f;
        private const float FillSeconds = 0.35f;
        private const float FlashSeconds = 0.6f;

        private NodeState _state = NodeState.Locked;
        private bool _selected;
        private float _fillTime = -1f;
        private float _pulseStart;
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

            _ring.color = owned ? Brighter(_colour) : open ? WithAlpha(_colour, state == NodeState.Affordable ? 1f : 0.7f) : LockedRing;
            _fill.enabled = true;
            if (_fillTime < 0f)
            {
                _fill.fillAmount = 1f;
            }

            _fill.color = owned ? _colour : state == NodeState.Affordable ? WithAlpha(_colour, 0.22f) : open ? WithAlpha(_colour, 0.1f) : new Color(0f, 0f, 0f, 0.35f);
            _glow.enabled = owned || state == NodeState.Affordable;

            Sprite icon = _node != null ? _node.Icon : null;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _icon.color = owned ? Color.white : open ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.3f);

            // The cost sits inside the drop until it is bought (and when there is no creature to show).
            _cost.gameObject.SetActive(!owned && icon == null);
            if (_node != null)
            {
                _cost.text = _node.Cost.ToString();
            }

            _cost.color = open ? AvailableText : LockedText;

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i] == null)
                {
                    continue;
                }

                SkillNodeData parent = _node != null && _node.Requires != null && i < _node.Requires.Count ? _node.Requires[i] : null;
                bool parentOwned = SkillTreeRule.IsOwned(data, parent);
                _lines[i].color = owned && parentOwned ? _colour : parentOwned ? WithAlpha(_colour, 0.4f) : DarkLine;
            }

            ApplyMotion();
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            ApplyMotion();
        }

        /// <summary>The "set in amber" fill: the drop fills from the bottom and flashes.</summary>
        public void PlayFill()
        {
            _fillTime = 0f;
            _fill.fillAmount = 0f;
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
                if (_fillTime >= FlashSeconds)
                {
                    _fillTime = -1f;
                }
            }

            ApplyMotion();
        }

        private void ApplyMotion()
        {
            if (_body == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            float scale = 1f;
            if (_state == NodeState.Affordable)
            {
                // 1 -> 1.06 -> 1 every 1.2 s, eased at both ends.
                float phase = (now - _pulseStart) / PulsePeriod * Mathf.PI * 2f;
                scale = 1f + PulseScale * 0.5f * (1f - Mathf.Cos(phase));
            }

            float flash = 0f;
            if (_fillTime >= 0f)
            {
                float t = Mathf.Clamp01(_fillTime / FillSeconds);
                _fill.fillAmount = 1f - (1f - t) * (1f - t);
                flash = 1f - Mathf.Clamp01(_fillTime / FlashSeconds);
                scale += 0.12f * flash;
            }
            else if (_fill != null)
            {
                _fill.fillAmount = 1f;
            }

            _body.localScale = new Vector3(scale, scale, 1f);

            if (_glow != null)
            {
                float glowAlpha = _state == NodeState.Owned ? 0.55f : 0.25f + 0.15f * (scale - 1f) / PulseScale;
                _glow.color = WithAlpha(_colour, Mathf.Clamp01(glowAlpha + 0.45f * flash));
                _glow.enabled = _state == NodeState.Owned || _state == NodeState.Affordable || flash > 0f;
                float glowScale = 1f + 0.5f * flash;
                _glow.rectTransform.localScale = new Vector3(glowScale, glowScale, 1f);
            }

            if (_selection != null)
            {
                _selection.enabled = _selected;
                if (_selected)
                {
                    float breathe = 0.75f + 0.25f * Mathf.Sin(now * 4f);
                    _selection.color = new Color(1f, 0.97f, 0.88f, breathe);
                }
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

        private static Color WithAlpha(Color colour, float alpha)
        {
            colour.a = alpha;
            return colour;
        }

        private static Color Brighter(Color colour)
        {
            return new Color(Mathf.Lerp(colour.r, 1f, 0.45f), Mathf.Lerp(colour.g, 1f, 0.45f), Mathf.Lerp(colour.b, 1f, 0.45f), 1f);
        }
    }
}
