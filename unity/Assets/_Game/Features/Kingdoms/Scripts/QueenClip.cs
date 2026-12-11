using System;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>One of a kingdom queen's 96 px animations (idle, talk, hurt): its frames and how long each shows.</summary>
    [Serializable]
    public class QueenClip
    {
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [SerializeField] private float[] _seconds = new float[0];

        public QueenClip(Sprite[] frames, float[] seconds)
        {
            _frames = frames ?? new Sprite[0];
            _seconds = seconds ?? new float[0];
        }

        public int Count => _frames != null ? _frames.Length : 0;
        public bool HasFrames => Count > 0;

        public Sprite Frame(int index)
        {
            return HasFrames ? _frames[Mathf.Clamp(index, 0, Count - 1)] : null;
        }

        /// <summary>How long frame <paramref name="index"/> shows, in seconds; 0.15 when the sheet gave none.</summary>
        public float Seconds(int index)
        {
            return _seconds != null && index >= 0 && index < _seconds.Length && _seconds[index] > 0f ? _seconds[index] : 0.15f;
        }
    }
}
