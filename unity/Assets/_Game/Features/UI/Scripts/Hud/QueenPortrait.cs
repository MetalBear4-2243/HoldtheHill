using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The queen corner at the bottom left of the HUD: the chosen kingdom's animated queen and her
    /// speech box. She idles, talks while a new line comes up in the box, and flinches when an
    /// enemy reaches the hill. The line itself comes from whatever owns the speech text (the
    /// <see cref="WaveDescriptionLabel"/>, which shows each wave's description); the box hides while
    /// that text is empty. With no kingdom chosen yet (the tutorial) she is the stand-in kingdom's queen.
    /// </summary>
    public class QueenPortrait : LevelRunListener
    {
        private const int TalkPlays = 2;

        [SerializeField] private KingdomRoster _roster;

        [Tooltip("The kingdom whose queen speaks before one is chosen.")]
        [SerializeField] private string _standInKingdom = "fire";

        [SerializeField] private Image _portrait;

        [Tooltip("The speech line. Another component writes it; this one only watches it.")]
        [SerializeField] private TMP_Text _speech;

        [Tooltip("The box around the speech line; shown only while there is a line.")]
        [SerializeField] private GameObject _speechBox;

        private readonly QueenAnimator _animator = new QueenAnimator();
        private KingdomData _kingdom;
        private Queen _queen;
        private double _lastHealth = double.NaN;
        private string _lastLine;

        protected override void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            ShowKingdom();
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
        }

        protected override void Bind(LevelRun run)
        {
            ShowKingdom();
            // In a siege the run's Queen object is the enemy hill: its hurt is not our queen's.
            _queen = run != null && !run.IsSiege ? run.Queen : null;
            _lastHealth = double.NaN;
            if (_queen != null)
            {
                _queen.OnHealthChanged += HandleHealthChanged;
            }
        }

        protected override void Unbind(LevelRun run)
        {
            if (_queen != null)
            {
                _queen.OnHealthChanged -= HandleHealthChanged;
                _queen = null;
            }
        }

        private void HandleKingdomChosen(string id)
        {
            ShowKingdom();
        }

        private void ShowKingdom()
        {
            KingdomData kingdom = null;
            if (_roster != null)
            {
                kingdom = ColonyGrowth.HasChosen ? _roster.Find(ColonyGrowth.Chosen) : null;
                if (kingdom == null)
                {
                    kingdom = _roster.Find(_standInKingdom);
                }
            }

            if (kingdom == _kingdom && kingdom != null)
            {
                return;
            }

            _kingdom = kingdom;
            _animator.SetIdle(kingdom != null ? kingdom.QueenIdle : null);
            Draw();
        }

        private void HandleHealthChanged(double current, double max)
        {
            if (!double.IsNaN(_lastHealth) && current < _lastHealth && _kingdom != null)
            {
                _animator.Play(_kingdom.QueenHurt, 1);
            }

            _lastHealth = current;
        }

        // The speech text is read each frame: a bool and a string reference compare.
        private void Update()
        {
            string line = _speech != null && _speech.enabled ? _speech.text : null;
            bool hasLine = !string.IsNullOrEmpty(line);
            if (_speechBox != null && _speechBox.activeSelf != hasLine)
            {
                _speechBox.SetActive(hasLine);
            }

            if (hasLine && line != _lastLine && _kingdom != null && !_animator.Busy)
            {
                _animator.Play(_kingdom.QueenTalk, TalkPlays);
            }

            _lastLine = hasLine ? line : null;

            // Unscaled, so she keeps breathing under the pause menu and at 2x.
            _animator.Tick(Time.unscaledDeltaTime);
            Draw();
        }

        private void Draw()
        {
            if (_portrait == null)
            {
                return;
            }

            Sprite frame = _animator.Current;
            if (_portrait.sprite != frame)
            {
                _portrait.sprite = frame;
            }

            _portrait.enabled = frame != null;
        }
    }
}
