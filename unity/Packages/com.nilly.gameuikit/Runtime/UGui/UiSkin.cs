using TMPro;
using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>The 19 named sprites a skin draws the kit with. Each name is also the sprite's file name.</summary>
    public enum UiSkinSlot
    {
        Arrow,
        ArrowHover,
        Button,
        ButtonDisabled,
        ButtonHover,
        ButtonPressed,
        Divider,
        FocusRing,
        Panel,
        SliderFill,
        SliderHandle,
        SliderHandleHover,
        TabActive,
        TabHover,
        TabInactive,
        ToggleBox,
        ToggleBoxHover,
        ToggleCheck,
        Well,
    }

    /// <summary>
    /// A skin: the sprites, the font, the colours and the motion numbers that make the kit look and move
    /// the way a game wants, and nothing about layout. Layout numbers stay in the builders. Two skins must
    /// agree on every sprite's size and slice border, so swapping skins moves no rectangle (milestone 2,
    /// step 7); the EditMode tests check it.
    /// </summary>
    [CreateAssetMenu(menuName = "Game UI Kit/Skin", fileName = "UiSkin")]
    public class UiSkin : ScriptableObject
    {
        [Header("Sprites")]
        [SerializeField] private Sprite _arrow;
        [SerializeField] private Sprite _arrowHover;
        [SerializeField] private Sprite _button;
        [SerializeField] private Sprite _buttonDisabled;
        [SerializeField] private Sprite _buttonHover;
        [SerializeField] private Sprite _buttonPressed;
        [SerializeField] private Sprite _divider;
        [SerializeField] private Sprite _focusRing;
        [SerializeField] private Sprite _panel;
        [SerializeField] private Sprite _sliderFill;
        [SerializeField] private Sprite _sliderHandle;
        [SerializeField] private Sprite _sliderHandleHover;
        [SerializeField] private Sprite _tabActive;
        [SerializeField] private Sprite _tabHover;
        [SerializeField] private Sprite _tabInactive;
        [SerializeField] private Sprite _toggleBox;
        [SerializeField] private Sprite _toggleBoxHover;
        [SerializeField] private Sprite _toggleCheck;
        [SerializeField] private Sprite _well;

        [Header("Text")]
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Color _text = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
        [SerializeField] private Color _textDim = new Color32(0xC4, 0xBF, 0xB2, 0xFF);
        [SerializeField] private Color _title = new Color32(0xEC, 0xC4, 0x77, 0xFF);

        [Header("Background")]
        [Tooltip("The flat colour behind the UI, set as the camera's clear colour. That is exact; a tinted Image is not in a linear-colour project.")]
        [SerializeField] private Color _background = new Color32(0x2A, 0x1D, 0x14, 0xFF);

        [Header("Motion (seconds; the rise is in canvas units)")]
        [SerializeField, Min(0f)] private float _openSeconds = 0.15f;
        [SerializeField, Min(0f)] private float _closeSeconds = 0.1f;
        [Tooltip("How far below its resting place a panel starts as it opens.")]
        [SerializeField, Min(0f)] private float _rise = 8f;
        [SerializeField, Min(0f)] private float _pressedSeconds = 0.1f;
        [Tooltip("How long a toast lives from the moment it starts, its fade in included.")]
        [SerializeField, Min(0f)] private float _toastSeconds = 2.5f;

        public TMP_FontAsset Font => _font;
        public Color Text => _text;
        public Color TextDim => _textDim;
        public Color Title => _title;
        public Color Background => _background;
        public float OpenSeconds => _openSeconds;
        public float CloseSeconds => _closeSeconds;
        public float Rise => _rise;
        public float PressedSeconds => _pressedSeconds;
        public float ToastSeconds => _toastSeconds;

        /// <summary>The sprite in a slot; null when the slot is empty.</summary>
        public Sprite GetSprite(UiSkinSlot slot)
        {
            switch (slot)
            {
                case UiSkinSlot.Arrow: return _arrow;
                case UiSkinSlot.ArrowHover: return _arrowHover;
                case UiSkinSlot.Button: return _button;
                case UiSkinSlot.ButtonDisabled: return _buttonDisabled;
                case UiSkinSlot.ButtonHover: return _buttonHover;
                case UiSkinSlot.ButtonPressed: return _buttonPressed;
                case UiSkinSlot.Divider: return _divider;
                case UiSkinSlot.FocusRing: return _focusRing;
                case UiSkinSlot.Panel: return _panel;
                case UiSkinSlot.SliderFill: return _sliderFill;
                case UiSkinSlot.SliderHandle: return _sliderHandle;
                case UiSkinSlot.SliderHandleHover: return _sliderHandleHover;
                case UiSkinSlot.TabActive: return _tabActive;
                case UiSkinSlot.TabHover: return _tabHover;
                case UiSkinSlot.TabInactive: return _tabInactive;
                case UiSkinSlot.ToggleBox: return _toggleBox;
                case UiSkinSlot.ToggleBoxHover: return _toggleBoxHover;
                case UiSkinSlot.ToggleCheck: return _toggleCheck;
                case UiSkinSlot.Well: return _well;
                default: throw new System.ArgumentOutOfRangeException(nameof(slot), slot, null);
            }
        }

        /// <summary>The name of a slot's serialized field, for editor code that fills it.</summary>
        public static string FieldName(UiSkinSlot slot)
        {
            string name = slot.ToString();
            return "_" + char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
