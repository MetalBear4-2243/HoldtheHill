using System;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The boss sounds of <see cref="SfxDirector"/>: any boss walking in (<see cref="BossBars.Appeared"/>),
    /// and the Beta bosses' moves, hooked on each boss while it is on the bar: the Stag Beetle's wind-up,
    /// charge and winded phases, the Marsh Toad's mark, swallow and miss, the Antlion's dig and return,
    /// and the Moon Queen's phases and summons. Listens only.
    /// </summary>
    internal sealed class BossSfxListener
    {
        private readonly Action<SfxEvent> _play;

        public BossSfxListener(Action<SfxEvent> play)
        {
            _play = play;
        }

        public void Enable()
        {
            BossBars.Appeared += HandleAppeared;
            BossBars.Gone += HandleGone;

            // Bosses already walking (the director woke after them) get their moves, not an arrival.
            for (int i = 0; i < BossBars.Live.Count; i++)
            {
                Hook(BossBars.Live[i]);
            }
        }

        public void Disable()
        {
            BossBars.Appeared -= HandleAppeared;
            BossBars.Gone -= HandleGone;
            for (int i = 0; i < BossBars.Live.Count; i++)
            {
                Unhook(BossBars.Live[i]);
            }
        }

        private void HandleAppeared(IBossBarSource boss)
        {
            // Jason's LevelAudioDirector._bossAppearedSfx is empty on beta-build; fill one, not both.
            _play(SfxEvent.BossArrive);
            Hook(boss);
        }

        private void HandleGone(IBossBarSource boss)
        {
            Unhook(boss);
        }

        private void Hook(IBossBarSource boss)
        {
            // -= first, so a boss hooked twice still plays once.
            Unhook(boss);
            switch (boss)
            {
                case StagBeetleBoss stag when stag != null:
                    stag.PhaseChanged += HandleStagPhase;
                    break;
                case MarshToadBoss toad when toad != null:
                    toad.TowerMarked += HandleToadMarked;
                    toad.TowerSwallowed += HandleToadSwallowed;
                    toad.TongueMissed += HandleToadMissed;
                    break;
                case AntlionBoss antlion when antlion != null:
                    antlion.DigStarted += HandleAntlionDug;
                    antlion.DigEnded += HandleAntlionEmerged;
                    break;
                case MoonQueenBoss queen when queen != null:
                    queen.PhaseChanged += HandleMoonPhase;
                    queen.Summoned += HandleMoonSummoned;
                    break;
            }
        }

        private void Unhook(IBossBarSource boss)
        {
            switch (boss)
            {
                case StagBeetleBoss stag when stag != null:
                    stag.PhaseChanged -= HandleStagPhase;
                    break;
                case MarshToadBoss toad when toad != null:
                    toad.TowerMarked -= HandleToadMarked;
                    toad.TowerSwallowed -= HandleToadSwallowed;
                    toad.TongueMissed -= HandleToadMissed;
                    break;
                case AntlionBoss antlion when antlion != null:
                    antlion.DigStarted -= HandleAntlionDug;
                    antlion.DigEnded -= HandleAntlionEmerged;
                    break;
                case MoonQueenBoss queen when queen != null:
                    queen.PhaseChanged -= HandleMoonPhase;
                    queen.Summoned -= HandleMoonSummoned;
                    break;
            }
        }

        private void HandleStagPhase(StagBeetlePhase phase)
        {
            switch (phase)
            {
                case StagBeetlePhase.WindUp:
                    _play(SfxEvent.BossStagWindup);
                    break;
                case StagBeetlePhase.Charging:
                    _play(SfxEvent.BossStagCharge);
                    break;
                case StagBeetlePhase.Winded:
                    _play(SfxEvent.BossStagWinded);
                    break;
            }
        }

        private void HandleToadMarked(Tower tower)
        {
            _play(SfxEvent.BossToadMark);
        }

        private void HandleToadSwallowed(Tower tower)
        {
            _play(SfxEvent.BossToadSwallow);
        }

        private void HandleToadMissed()
        {
            _play(SfxEvent.BossToadMiss);
        }

        private void HandleAntlionDug(GameObject pit)
        {
            _play(SfxEvent.BossAntlionDig);
        }

        private void HandleAntlionEmerged()
        {
            _play(SfxEvent.BossAntlionEmerge);
        }

        private void HandleMoonPhase(MoonPhase phase)
        {
            _play(phase == MoonPhase.NewMoon ? SfxEvent.BossMoonQueenNewMoon : SfxEvent.BossMoonQueenFullMoon);
        }

        private void HandleMoonSummoned(int count)
        {
            if (count > 0)
            {
                _play(SfxEvent.BossMoonQueenSummon);
            }
        }
    }
}
