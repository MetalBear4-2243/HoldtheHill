using HoldTheHill.Features.Kingdoms;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Steps a queen portrait through its clips: idle loops; talk and hurt play a set number of
    /// times and then fall back to idle. Plain C# so EditMode tests can cover it; the caller passes
    /// the time step.
    /// </summary>
    public sealed class QueenAnimator
    {
        private QueenClip _idle;
        private QueenClip _clip;
        private int _frame;
        private int _playsLeft;
        private float _shown;

        /// <summary>Starts idling on <paramref name="idle"/>; drops anything that was playing.</summary>
        public void SetIdle(QueenClip idle)
        {
            _idle = idle;
            Start(idle, 0);
        }

        /// <summary>Plays <paramref name="clip"/> <paramref name="times"/> times, then idles. Ignored when the clip is empty.</summary>
        public void Play(QueenClip clip, int times)
        {
            if (clip != null && clip.HasFrames && times > 0)
            {
                Start(clip, times);
            }
        }

        /// <summary>True while a talk or hurt clip is playing.</summary>
        public bool Busy => _playsLeft > 0;

        /// <summary>The frame to show now.</summary>
        public Sprite Current => _clip != null ? _clip.Frame(_frame) : null;

        /// <summary>Moves the clock on by <paramref name="seconds"/>.</summary>
        public void Tick(float seconds)
        {
            if (_clip == null || !_clip.HasFrames)
            {
                return;
            }

            _shown += seconds;
            // A long step (a hitch, or a paused frame) moves at most one clip's length, never spins.
            int guard = _clip.Count * 2;
            while (_shown >= _clip.Seconds(_frame) && guard-- > 0)
            {
                _shown -= _clip.Seconds(_frame);
                _frame++;
                if (_frame < _clip.Count)
                {
                    continue;
                }

                _frame = 0;
                if (_playsLeft > 0 && --_playsLeft == 0)
                {
                    Start(_idle, 0);
                    return;
                }
            }
        }

        private void Start(QueenClip clip, int times)
        {
            _clip = clip;
            _playsLeft = times;
            _frame = 0;
            _shown = 0f;
        }
    }
}
