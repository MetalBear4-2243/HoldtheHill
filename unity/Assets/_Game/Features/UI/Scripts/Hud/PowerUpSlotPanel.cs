using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.PowerUps;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The HUD's one power-up slot: a button with the held power-up's icon and its name (words from
    /// <see cref="PowerUpStrings"/>); the pointer on it opens the hover box with the description and "Click to
    /// use". Clicking it uses the power-up through the run; the icon breathes while something is held.
    /// While a Royal Gift waits for a tower it says so; while a Swarm Frenzy or a Hard Shell runs it
    /// counts the seconds down. A used power-up, a gift aimed at a tower at its last level, or a drop
    /// clicked while the slot is full, shows a short notice instead.
    /// </summary>
    public class PowerUpSlotPanel : LevelRunListener, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _label;

        [Tooltip("How long the 'already max level' and 'slot full' notices stay, in unscaled seconds.")]
        [SerializeField, Min(0.5f)] private float _noticeSeconds = 2f;

        [Tooltip("The label's left margin while the icon shows, so the words start right of it. With no icon (empty, a " +
                 "countdown, a used power-up's notice) the words use the whole width inside the kit frame. Set by the HUD builder.")]
        [SerializeField, Min(0f)] private float _iconRoom;

        private readonly TimedNotice _notice = new TimedNotice();
        private LevelPowerUps _powerUps;
        private bool _noticeShown;
        private int _frenzySecondsShown = NoCountdown;
        private int _shellSecondsShown = NoCountdown;
        private bool _hovered;
        private bool _pulsing;
        private HoverTip _slotTip;

        private const int NoCountdown = -1;

        /// <summary>
        /// The whole seconds the frenzy countdown shows for <paramref name="secondsLeft"/> (rounded
        /// up, so it reads 1 until the end), or -1 when no frenzy runs.
        /// </summary>
        public static int CountdownSeconds(float secondsLeft)
        {
            return secondsLeft > 0f ? (int)System.Math.Ceiling(secondsLeft) : NoCountdown;
        }

        /// <summary>
        /// What a tooltip on the slot should say right now: the held power-up's name and description,
        /// or the empty-slot line. The rail's tooltip can read it.
        /// </summary>
        public string HoverText => HoverTextFor(_powerUps != null ? _powerUps.Slot.Held : null, _powerUps != null ? _powerUps.Settings : null);

        /// <summary>The tooltip text for a slot holding <paramref name="held"/>.</summary>
        public static string HoverTextFor(PowerUpKind? held, PowerUpSettings settings)
        {
            return held == null
                ? UiStrings.PowerUpEmpty
                : PowerUpStrings.Name(held.Value) + ": " + PowerUpStrings.Description(held.Value, settings);
        }

        /// <summary>
        /// The slot's label for a held power-up: its name over its description in smaller type; with
        /// the pointer on it, "Click to use" is added.
        /// </summary>
        public static string HeldLabel(PowerUpKind held, PowerUpSettings settings, bool hovered)
        {
            string text = PowerUpStrings.Name(held) + "\n<size=85%>" + PowerUpStrings.Description(held, settings);
            if (hovered)
            {
                text += "\n" + PowerUpStrings.ClickToUse;
            }

            return text + "</size>";
        }

        /// <summary>
        /// The slot's own label for a held power-up: its name only (P1a-3, 12-08). The description did not fit the
        /// rail slot ("Flood! Every bug is slowed" spilled out, and on the Carpenter kit it could not be read), so it
        /// opens in the hover box with "Click to use" (<see cref="HoverBoxText"/>).
        /// </summary>
        public static string NameLabel(PowerUpKind held)
        {
            return PowerUpStrings.Name(held);
        }

        /// <summary>The hover box while something is held: name, description, then "Click to use".</summary>
        public static string HoverBoxText(PowerUpKind held, PowerUpSettings settings)
        {
            return HoverTextFor(held, settings) + "\n" + PowerUpStrings.ClickToUse;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Refresh();
            ShowHoverBox();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            Refresh();
            HideHoverBox();
        }

        private void ShowHoverBox()
        {
            PowerUpKind? held = _powerUps != null ? _powerUps.Slot.Held : null;
            HoverTipBox box = HoverTipBox.Current;
            if (box != null && held != null && !(held == PowerUpKind.RoyalGift && _powerUps.PickingGiftTarget))
            {
                box.Show(HoverBoxText(held.Value, _powerUps.Settings), (RectTransform)transform, this);
            }
        }

        private void HideHoverBox()
        {
            HoverTipBox box = HoverTipBox.Current;
            if (box != null)
            {
                box.Hide(this);
            }
        }

        protected override void OnEnable()
        {
            // Two or three lines must fit the slot whatever size the layout gives it.
            _label.enableAutoSizing = true;
            // AX 5 (12-08): nothing under 21 at 1080 (14 px at 720).
            _label.fontSizeMin = 21f;
            _label.textWrappingMode = TextWrappingModes.Normal;
            _button.onClick.AddListener(Use);
            // The tutorial's one-line tooltip ("Your power-up. Click a drop ...") explains the empty
            // slot. While something is held the label itself carries the name, the description and
            // "Click to use", so the tooltip stays away: one hover text at a time.
            _slotTip = _button.GetComponent<HoverTip>();
            Refresh();
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _button.onClick.RemoveListener(Use);
            _hovered = false;
            HideHoverBox();
            StopPulse();
        }

        protected override void Bind(LevelRun run)
        {
            // A notice from the last run must not greet the new one.
            _notice.Clear();
            _powerUps = run.PowerUps;
            if (_powerUps != null)
            {
                _powerUps.Changed += Refresh;
                _powerUps.GiftRefused += ShowGiftRefused;
                _powerUps.SlotFull += ShowSlotFull;
                _powerUps.Used += ShowUsed;
            }

            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            if (_powerUps != null)
            {
                _powerUps.Changed -= Refresh;
                _powerUps.GiftRefused -= ShowGiftRefused;
                _powerUps.SlotFull -= ShowSlotFull;
                _powerUps.Used -= ShowUsed;
                _powerUps = null;
            }

            _notice.Clear();
            Refresh();
        }

        private void Update()
        {
            // Only the countdown and the notice change without an event. The countdown is redrawn
            // when its shown second changes, not every frame. A notice that was up at the last
            // refresh gets one more, on the frame it runs out, to put the label back.
            if (_powerUps != null
                && (_noticeShown
                    || CountdownSeconds(_powerUps.FrenzySecondsLeft) != _frenzySecondsShown
                    || CountdownSeconds(_powerUps.ShellSecondsLeft) != _shellSecondsShown))
            {
                Refresh();
            }

            // The held icon breathes (unscaled, so it keeps going under a pause): "this can be clicked".
            if (_pulsing)
            {
                float scale = 1f + 0.05f * HoldTheHill.Core.Animation.Glimmer.Wave();   // slow shared swell
                _icon.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void StopPulse()
        {
            _pulsing = false;
            if (_icon != null)
            {
                _icon.rectTransform.localScale = Vector3.one;
            }
        }

        private void Refresh()
        {
            string notice = _notice.TextAt(Time.unscaledTime);
            _noticeShown = notice != null;
            _frenzySecondsShown = _powerUps != null ? CountdownSeconds(_powerUps.FrenzySecondsLeft) : NoCountdown;
            _shellSecondsShown = _powerUps != null ? CountdownSeconds(_powerUps.ShellSecondsLeft) : NoCountdown;

            PowerUpKind? held = _powerUps != null ? _powerUps.Slot.Held : null;
            bool hasIcon = held != null && _powerUps.Settings != null;

            _icon.enabled = hasIcon;
            if (hasIcon)
            {
                _icon.sprite = _powerUps.Settings.IconFor(held.Value);
                _icon.color = _powerUps.Settings.ColorFor(held.Value);
            }

            // FX3 (12-08): the words keep clear of the icon only while it shows.
            float left = hasIcon ? _iconRoom : 0f;
            Vector4 margin = _label.margin;
            if (!Mathf.Approximately(margin.x, left))
            {
                _label.margin = new Vector4(left, margin.y, margin.z, margin.w);
            }

            if (held != null)
            {
                _pulsing = true;
            }
            else if (_pulsing)
            {
                StopPulse();
            }

            _button.interactable = held != null;
            if (held == null && _hovered)
            {
                HideHoverBox();
            }
            if (_slotTip != null && _slotTip.enabled != (held == null))
            {
                _slotTip.enabled = held == null;
            }

            _label.text = notice ?? LabelFor(held);
        }

        private string LabelFor(PowerUpKind? held)
        {
            if (held == PowerUpKind.RoyalGift && _powerUps.PickingGiftTarget)
            {
                return PowerUpStrings.PickTower;
            }

            if (held != null)
            {
                return NameLabel(held.Value);
            }

            return RunningLabel(
                _powerUps != null ? _powerUps.FrenzySecondsLeft : 0f,
                _powerUps != null ? _powerUps.ShellSecondsLeft : 0f);
        }

        /// <summary>
        /// The empty slot's label: the countdown of whatever is still running (Frenzy, Hard Shell or
        /// both, one per line), or the empty-slot line.
        /// </summary>
        public static string RunningLabel(float frenzySecondsLeft, float shellSecondsLeft)
        {
            string frenzy = frenzySecondsLeft > 0f
                ? string.Format(PowerUpStrings.FrenzyRunningFormat, CountdownSeconds(frenzySecondsLeft))
                : null;
            string shell = shellSecondsLeft > 0f
                ? string.Format(PowerUpStrings.ShellRunningFormat, CountdownSeconds(shellSecondsLeft))
                : null;

            if (frenzy != null && shell != null)
            {
                return frenzy + "\n" + shell;
            }

            return frenzy ?? shell ?? UiStrings.PowerUpEmpty;
        }

        private void ShowGiftRefused()
        {
            _notice.Show(UiStrings.GiftAtMaxLevel, Time.unscaledTime, _noticeSeconds);
            Refresh();
        }

        private void ShowUsed(PowerUpKind kind)
        {
            _notice.Show(PowerUpStrings.Used(kind, _powerUps != null ? _powerUps.Settings : null), Time.unscaledTime, _noticeSeconds);
            Refresh();
        }

        private void ShowSlotFull()
        {
            _notice.Show(UiStrings.SlotFull, Time.unscaledTime, _noticeSeconds);
            Refresh();
        }

        private void Use()
        {
            if (Run != null)
            {
                Run.UsePowerUp();
            }
        }
    }
}
