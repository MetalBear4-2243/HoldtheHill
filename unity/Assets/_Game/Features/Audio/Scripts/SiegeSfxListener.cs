using System;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Towers;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The siege sounds of <see cref="SfxDirector"/>, bound to each siege's director when it begins
    /// (<see cref="SiegeDirector.Began"/>): a card mustered, sent back or refused (too dear, queue full,
    /// no brood), the Charge, ants hitting the enemy hill, the moon thread fraying when the hill drops
    /// under the siege's fray share, a defender digging in, and, when the siege is won, the hill
    /// breaking and the thread snapping.
    /// </summary>
    internal sealed class SiegeSfxListener
    {
        private readonly Action<SfxEvent> _play;
        private SiegeDirector _siege;
        private Queen _hill;
        private double _lastHillHealth;
        private bool _frayed;

        public SiegeSfxListener(Action<SfxEvent> play)
        {
            _play = play;
        }

        public void Enable()
        {
            SiegeDirector.Began += Bind;
        }

        public void Disable()
        {
            SiegeDirector.Began -= Bind;
            Unbind();
        }

        /// <summary>The level's run won or lost. A won siege breaks the hill and cuts the thread.</summary>
        public void HandleRunFinished(LevelRun run, RunOutcome outcome)
        {
            if (outcome != RunOutcome.Won || run == null || !run.IsSiege || _siege == null)
            {
                return;
            }

            _play(SfxEvent.SiegeHillBreak);
            if (_siege.Thread != null)
            {
                _play(SfxEvent.SiegeThreadSnap);
            }
        }

        public void Unbind()
        {
            // The siege's objects may already be gone with their scene.
            if (_siege != null)
            {
                _siege.DugIn -= HandleDugIn;
                _siege.MusterTried -= HandleMusterTried;
                _siege.Unmustered -= HandleUnmustered;
                _siege.Charged -= HandleCharged;
            }

            if (_hill != null)
            {
                _hill.OnHealthChanged -= HandleHillHealth;
            }

            _siege = null;
            _hill = null;
        }

        private void Bind(SiegeDirector siege)
        {
            Unbind();
            if (siege == null)
            {
                return;
            }

            _siege = siege;
            _siege.DugIn += HandleDugIn;
            _siege.MusterTried += HandleMusterTried;
            _siege.Unmustered += HandleUnmustered;
            _siege.Charged += HandleCharged;

            _hill = siege.Hill;
            if (_hill != null)
            {
                _lastHillHealth = _hill.CurrentHealth;
                _hill.OnHealthChanged += HandleHillHealth;
            }

            _frayed = siege.Thread == null || siege.Thread.State != SiegeThreadView.ThreadState.Intact;
        }

        private void HandleHillHealth(double current, double max)
        {
            bool hit = current < _lastHillHealth;
            _lastHillHealth = current;
            if (!hit || _siege == null)
            {
                return;
            }

            _play(SfxEvent.SiegeHillHit);

            // The thread view frays on the director's next tick by this same rule; the sound goes with the hit that crossed it.
            if (!_frayed && _siege.Thread != null && _siege.Tuning != null && _siege.HillShare < _siege.Tuning.ThreadFraysBelow)
            {
                _frayed = true;
                _play(SfxEvent.SiegeThreadFray);
            }
        }

        private void HandleDugIn(Tower defender)
        {
            _play(SfxEvent.SiegeDigIn);
        }

        private void HandleMusterTried(SiegeMuster.Verdict verdict)
        {
            switch (verdict)
            {
                case SiegeMuster.Verdict.Ready:
                    _play(SfxEvent.SiegeMusterClick);
                    break;
                case SiegeMuster.Verdict.TooDear:
                case SiegeMuster.Verdict.QueueFull:
                case SiegeMuster.Verdict.NoBrood:
                    _play(SfxEvent.UiRefuse);
                    break;
            }
        }

        private void HandleUnmustered()
        {
            _play(SfxEvent.SiegeMusterUndo);
        }

        private void HandleCharged()
        {
            _play(SfxEvent.SiegeChargeHorn);
        }
    }
}
