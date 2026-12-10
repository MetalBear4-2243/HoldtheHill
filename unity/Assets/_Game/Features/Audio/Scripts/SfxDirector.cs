using System;
using HoldTheHill.Core.Audio;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// Plays the Beta sound pack (<see cref="SfxCatalog"/>) when the game's own events happen: hazards
    /// (<see cref="HazardAnnouncer"/>), power-ups, bosses, the siege, bugs, refusals and the World Map.
    /// Lives in the Bootstrap scene beside the AudioManager, so it hears every scene; it only listens,
    /// and every sound goes through <see cref="AudioManager.PlayOneShot(AudioClip, float, float, Vector3, float, UnityEngine.Audio.AudioMixerGroup)"/>
    /// (the pooled voices and the MainMixer SFX group). Each sound has its own cooldown, so a crowd of
    /// one event never stacks. Added to Bootstrap by <c>Tools &gt; Hold the Hill &gt; Audio &gt; Build Beta SFX</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public class SfxDirector : LevelRunListener
    {
        [Tooltip("The sounds, one row per moment, and the mixer group they play through.")]
        [SerializeField] private SfxCatalog _catalog;

        private SfxCooldowns _cooldowns;
        private int[] _lastTake;
        private Action<SfxEvent> _play;
        private EnemySfxListener _enemies;
        private BossSfxListener _bosses;
        private SiegeSfxListener _siege;
        private MapSfxListener _map;
        private LevelPowerUps _powerUps;
        private TowerPlacer _placer;

        public SfxCatalog Catalog
        {
            get => _catalog;
            set => _catalog = value;
        }

        private void Awake()
        {
            int count = SfxCatalog.EventCount;
            _cooldowns = new SfxCooldowns(count);
            _lastTake = new int[count];
            for (int i = 0; i < count; i++)
            {
                _lastTake[i] = -1;
            }

            // One delegate for every listener, made once.
            _play = Play;
            _enemies = new EnemySfxListener(_play);
            _bosses = new BossSfxListener(_play);
            _siege = new SiegeSfxListener(_play);
            _map = new MapSfxListener(_play, this);
        }

        protected override void OnEnable()
        {
            HazardAnnouncer.HazardWarning += HandleHazardWarning;
            HazardAnnouncer.HazardStarted += HandleHazardStarted;
            TowerCardUI.AnyRefused += HandleRefused;
            LockedKingdomTile.AnyRefused += HandleRefused;
            _enemies.Enable();
            _bosses.Enable();
            _siege.Enable();
            _map.Enable();

            // Binds the run in progress, if any.
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            HazardAnnouncer.HazardWarning -= HandleHazardWarning;
            HazardAnnouncer.HazardStarted -= HandleHazardStarted;
            TowerCardUI.AnyRefused -= HandleRefused;
            LockedKingdomTile.AnyRefused -= HandleRefused;
            _map.Disable();
            _siege.Disable();
            _bosses.Disable();
            _enemies.Disable();
            StopAllCoroutines();
        }

        /// <summary>
        /// Plays the row for <paramref name="sfxEvent"/> through the AudioManager, unless its cooldown is
        /// running, it has no takes, or there is no AudioManager (a scene played without Bootstrap).
        /// </summary>
        public void Play(SfxEvent sfxEvent)
        {
            if (!isActiveAndEnabled || _catalog == null)
            {
                return;
            }

            SfxCue cue = _catalog.Find(sfxEvent);
            AudioManager audio = AudioManager.Current;
            if (cue == null || cue.Clips == null || cue.Clips.Length == 0 || audio == null)
            {
                return;
            }

            int index = (int)sfxEvent;
            if (!_cooldowns.TryStart(index, Time.unscaledTime, cue.Cooldown))
            {
                return;
            }

            int take = PickTake(cue.Clips.Length, _lastTake[index]);
            _lastTake[index] = take;
            audio.PlayOneShot(cue.Clips[take], cue.Volume, cue.PitchAt(UnityEngine.Random.value), Vector3.zero, 0f, _catalog.MixerGroup);
        }

        // Any take but the last one played, so a sound with several takes never repeats back to back.
        private static int PickTake(int count, int last)
        {
            if (count <= 1)
            {
                return 0;
            }

            if (last < 0 || last >= count)
            {
                return UnityEngine.Random.Range(0, count);
            }

            int take = UnityEngine.Random.Range(0, count - 1);
            return take >= last ? take + 1 : take;
        }

        // ---- The run: bugs, power-ups, refusals, the siege's end ----

        protected override void Bind(LevelRun run)
        {
            _enemies.Bind(run);
            run.Finished += HandleRunFinished;

            // The placer's one refusal: a build click without the Honeydew, or an upgrade without it.
            // Each refusal raises it once, so each plays the sound once.
            _placer = run.Placer;
            if (_placer != null)
            {
                _placer.Refused += HandleRefused;
            }

            _powerUps = run.PowerUps;
            if (_powerUps != null)
            {
                _powerUps.Dropped += HandlePowerUpDropped;
                _powerUps.Collected += HandlePowerUpCollected;
                _powerUps.Used += HandlePowerUpUsed;
                _powerUps.SlotFull += HandleRefused;
                _powerUps.GiftRefused += HandleRefused;
            }
        }

        protected override void Unbind(LevelRun run)
        {
            // The level's objects may already be gone.
            // The siege binding is left to the next SiegeDirector.Began (or OnDisable): a new siege may
            // begin before its run starts, and unbinding it here would drop it.
            _enemies.Unbind();
            if (run != null)
            {
                run.Finished -= HandleRunFinished;
            }

            if (_placer != null)
            {
                _placer.Refused -= HandleRefused;
            }

            _placer = null;

            if (_powerUps != null)
            {
                _powerUps.Dropped -= HandlePowerUpDropped;
                _powerUps.Collected -= HandlePowerUpCollected;
                _powerUps.Used -= HandlePowerUpUsed;
                _powerUps.SlotFull -= HandleRefused;
                _powerUps.GiftRefused -= HandleRefused;
            }

            _powerUps = null;
        }

        private void HandleRunFinished(RunOutcome outcome)
        {
            _siege.HandleRunFinished(Run, outcome);
        }

        private void HandleRefused()
        {
            Play(SfxEvent.UiRefuse);
        }

        // ---- Hazards ----

        private void HandleHazardWarning(HazardNotice notice)
        {
            // The Sand Pit warns on the frame it lands, so it has only its landing sound.
            switch (notice.Kind)
            {
                case HazardKind.WindGust:
                    Play(SfxEvent.HazardWindGustWarn);
                    break;
                case HazardKind.SapDrip:
                    Play(SfxEvent.HazardSapDripWarn);
                    break;
                case HazardKind.Sunbeam:
                    Play(SfxEvent.HazardSunbeamWarn);
                    break;
                case HazardKind.Eclipse:
                    Play(SfxEvent.HazardEclipseWarn);
                    break;
            }
        }

        private void HandleHazardStarted(HazardNotice notice)
        {
            switch (notice.Kind)
            {
                case HazardKind.WindGust:
                    Play(SfxEvent.HazardWindGust);
                    break;
                case HazardKind.SapDrip:
                    Play(SfxEvent.HazardSapDrip);
                    break;
                case HazardKind.Sunbeam:
                    Play(SfxEvent.HazardSunbeam);
                    break;
                case HazardKind.Eclipse:
                    Play(SfxEvent.HazardEclipse);
                    break;
                case HazardKind.SandPit:
                    Play(SfxEvent.HazardSandPit);
                    break;
            }
        }

        // ---- Power-ups ----

        private void HandlePowerUpDropped(PowerUpKind kind)
        {
            Play(SfxEvent.PowerUpDrop);
        }

        // PowerUpSettings has one Collect and one Use slot (empty on beta-build); when one is filled,
        // LevelPowerUps plays it and this stays quiet, so the two never double up.
        private void HandlePowerUpCollected(PowerUpKind kind)
        {
            if (_powerUps != null && _powerUps.Settings != null && _powerUps.Settings.CollectSound == null)
            {
                Play(SfxEvent.PowerUpCollect);
            }
        }

        private void HandlePowerUpUsed(PowerUpKind kind)
        {
            if (_powerUps == null || _powerUps.Settings == null || _powerUps.Settings.UseSound != null)
            {
                return;
            }

            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy:
                    Play(SfxEvent.PowerUpUseSwarmFrenzy);
                    break;
                case PowerUpKind.RoyalGift:
                    Play(SfxEvent.PowerUpUseRoyalGift);
                    break;
                case PowerUpKind.RoyalJelly:
                    Play(SfxEvent.PowerUpUseRoyalJelly);
                    break;
                case PowerUpKind.StickyFlood:
                    Play(SfxEvent.PowerUpUseStickyFlood);
                    break;
                case PowerUpKind.AcidRain:
                    Play(SfxEvent.PowerUpUseAcidRain);
                    break;
                case PowerUpKind.HardShell:
                    Play(SfxEvent.PowerUpUseHardShell);
                    break;
            }
        }
    }
}
