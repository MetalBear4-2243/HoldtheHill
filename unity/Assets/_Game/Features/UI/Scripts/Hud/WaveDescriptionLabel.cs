using HoldTheHill.Features.GameFlow;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Shows the upcoming wave's description under the wave counter once a wave is cleared,
    /// and hides it when the next wave starts. Stays hidden when there is no next wave or
    /// the upcoming wave description is blank or still the default placeholder.
    /// Before the first wave is sent it shows the first wave's description the same way, so a
    /// level can open with a line of its own (Tutorial Hill uses it to say how to build and start).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class WaveDescriptionLabel : LevelRunListener
    {
        private TMP_Text _label;
        private EnemySpawner _spawner;

        // A line said over the wave description (12-08, tutorial lessons): shown until _saidUntil
        // (unscaled time), then the wave description comes back.
        private string _base = string.Empty;
        private string _said;
        private float _saidUntil;

        /// <summary>
        /// Shows <paramref name="line"/> in place of the wave description for <paramref name="seconds"/>
        /// (real time, so it also runs while the game is held), then puts the description back.
        /// The Queen's one-off lesson lines come through here, so there is one speech line, not two.
        /// </summary>
        public void Say(string line, float seconds)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            _said = line;
            _saidUntil = Time.unscaledTime + Mathf.Max(0.5f, seconds);
            Apply();
        }

        /// <summary>True while a said line covers the wave description.</summary>
        public bool Saying => _said != null;

        private void Update()
        {
            if (_said != null && Time.unscaledTime >= _saidUntil)
            {
                _said = null;
                Apply();
            }
        }

        private void Awake()
        {
            EnsureLabel();
            Hide();
        }

        protected override void Bind(LevelRun run)
        {
            BindSpawner(run != null ? run.Spawner : null);
        }

        protected override void Unbind(LevelRun run)
        {
            UnbindSpawner();
        }

        /// <summary>
        /// Subscribes to <paramref name="spawner"/>'s wave events and clears any previous text.
        /// </summary>
        public void BindSpawner(EnemySpawner spawner)
        {
            UnbindSpawner();

            _spawner = spawner;
            if (_spawner == null)
            {
                return;
            }

            if (_spawner.onWaveStarted == null)
            {
                _spawner.onWaveStarted = new UnityEvent<int, int>();
            }

            if (_spawner.onWaveCleared == null)
            {
                _spawner.onWaveCleared = new UnityEvent<int>();
            }

            if (_spawner.onMapChanged == null)
            {
                _spawner.onMapChanged = new UnityEvent<string>();
            }

            _spawner.onWaveStarted.AddListener(HandleWaveStarted);
            _spawner.onWaveCleared.AddListener(HandleWaveCleared);
            _spawner.onMapChanged.AddListener(HandleMapChanged);
            ShowFirstWaveIfNotStarted();
        }

        /// <summary>
        /// Unsubscribes from the bound spawner and hides the description label.
        /// </summary>
        public void UnbindSpawner()
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted?.RemoveListener(HandleWaveStarted);
                _spawner.onWaveCleared?.RemoveListener(HandleWaveCleared);
                _spawner.onMapChanged?.RemoveListener(HandleMapChanged);
                _spawner = null;
            }

            Hide();
        }

        private void HandleWaveStarted(int wave, int total)
        {
            Hide();
        }

        private void HandleWaveCleared(int clearedWaveNumber)
        {
            if (_spawner == null || (Run != null && Run.Outcome != RunOutcome.Playing))
            {
                Hide();
                return;
            }

            Show(_spawner.GetUpcomingWaveDescription(clearedWaveNumber));
        }

        private void HandleMapChanged(string mapId)
        {
            ShowFirstWaveIfNotStarted();
        }

        // Shows wave 1's description while no wave has been sent yet; otherwise leaves the label alone.
        private void ShowFirstWaveIfNotStarted()
        {
            if (_spawner == null
                || _spawner.CurrentState != EnemySpawner.SpawnerState.Idle
                || _spawner.CurrentWaveIndex != 0)
            {
                return;
            }

            Show(EnemySpawner.GetDisplayableWaveDescription(_spawner.GetWave(0)));
        }

        private void Show(string description)
        {
            _base = description ?? string.Empty;
            Apply();
        }

        private void Hide()
        {
            _base = string.Empty;
            Apply();
        }

        // Writes the said line if one is up, else the wave description; hidden when both are empty.
        private void Apply()
        {
            TMP_Text label = EnsureLabel();
            if (label == null)
            {
                return;
            }

            string text = _said ?? _base;
            label.text = text;
            label.enabled = !string.IsNullOrEmpty(text);
        }

        private TMP_Text EnsureLabel()
        {
            if (_label == null)
            {
                _label = GetComponent<TMP_Text>();
            }

            return _label;
        }
    }
}
