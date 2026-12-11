using System;
using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// One locked kingdom on the kingdom page: its crest, dimmed, with a padlock. Pointing at it with the
    /// mouse, or moving focus onto it with keys or a gamepad, raises <see cref="Focused"/> so the shelf shows
    /// the description box; leaving raises <see cref="Blurred"/>. Click and Submit buy nothing: they raise
    /// <see cref="Refused"/> (a soft refusal sound) and change nothing.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class LockedKingdomTile : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        // The crest multiplies by this while the tile is neither pointed at nor focused.
        private static readonly Color DimTint = new Color(0.55f, 0.55f, 0.6f, 1f);

        [SerializeField] private Button _button;
        [SerializeField] private Image _crest;
        [SerializeField] private Image _ring;
        [SerializeField] private GameObject _lock;

        private bool _pointed;
        private bool _selected;

        /// <summary>Raised by any locked tile that was clicked or submitted, for the refusal sound.</summary>
        public static event Action AnyRefused;

        /// <summary>The pointer came over the tile, or focus moved onto it.</summary>
        public event Action<LockedKingdomTile> Focused;

        /// <summary>The pointer and focus have both left the tile.</summary>
        public event Action<LockedKingdomTile> Blurred;

        /// <summary>The tile was clicked or submitted. Nothing is bought.</summary>
        public event Action<LockedKingdomTile> Refused;

        public LockedKingdom Kingdom { get; private set; }

        public Button Button => _button;

        /// <summary>True while the pointer is over the tile or it has focus.</summary>
        public bool IsLit => _pointed || _selected;

        /// <summary>Fills the tile for one locked kingdom.</summary>
        public void Show(LockedKingdom kingdom)
        {
            Kingdom = kingdom;
            if (_crest != null)
            {
                _crest.sprite = kingdom != null ? kingdom.Icon : null;
                _crest.enabled = _crest.sprite != null;
            }

            if (_ring != null && kingdom != null)
            {
                _ring.color = kingdom.Accent;
            }

            Redraw();
        }

        private void OnEnable()
        {
            if (_button == null) _button = GetComponent<Button>();
            _button.onClick.AddListener(Press);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(Press);
            bool was = IsLit;
            _pointed = false;
            _selected = false;
            Redraw();
            if (was) Blurred?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData) => Set(true, _selected);

        public void OnPointerExit(PointerEventData eventData) => Set(false, _selected);

        public void OnSelect(BaseEventData eventData) => Set(_pointed, true);

        public void OnDeselect(BaseEventData eventData) => Set(_pointed, false);

        private void Set(bool pointed, bool selected)
        {
            bool was = IsLit;
            _pointed = pointed;
            _selected = selected;
            Redraw();
            if (IsLit && !was) Focused?.Invoke(this);
            else if (!IsLit && was) Blurred?.Invoke(this);
            else if (IsLit) Focused?.Invoke(this); // focus and pointer swapped: the box stays on this tile
        }

        private void Redraw()
        {
            if (_crest != null) _crest.color = IsLit ? Color.white : DimTint;
            if (_ring != null) _ring.enabled = IsLit;
            if (_lock != null) _lock.SetActive(true);
        }

        /// <summary>What a click or Submit does. The price is for show: it only says no.</summary>
        public void Press()
        {
            Refused?.Invoke(this);
            AnyRefused?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AnyRefused = null;

#if UNITY_EDITOR
        public void SetForAuthoring(Button button, Image crest, Image ring, GameObject padlock)
        {
            _button = button;
            _crest = crest;
            _ring = ring;
            _lock = padlock;
        }
#endif
    }
}
