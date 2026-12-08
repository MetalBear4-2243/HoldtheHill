using System;
using HoldTheHill.Core.Settings;
using Nilly.GameUiKit;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Life in the nest (calm): walks the nest's ants (<see cref="NestAnt"/>) and turns the lantern flames and the
    /// Queen's breath (<see cref="NestFlipbook"/>), all on unscaled time, so they live on while the game is paused.
    /// With Reduced motion on, everything stops where it is (a still frame) and goes on from there when it is
    /// turned off again. The Home builder makes this on "Nest World/Ambience" and fills its lists.
    /// </summary>
    /// <remarks>
    /// Reduced motion comes from Bootstrap's settings (<see cref="GameSettingsBridge.Current"/>), which may load
    /// after Home when Play is pressed in Home: until it appears, and whenever it changes, this links again from
    /// Update (a comparison per frame), then follows the model's <c>Changed</c>. The room paintings' flipbooks
    /// are ticked only while their room screen is open. Nothing is allocated per frame.
    /// </remarks>
    public class NestAmbience : MonoBehaviour
    {
        /// <summary>How many ants live in the nest.</summary>
        public const int AntCount = 8;

        /// <summary>Seconds for one loop of a lantern's flicker (slow: no flashing).</summary>
        public const float LanternPeriod = 3f;

        /// <summary>Seconds for one breath of the Queen.</summary>
        public const float QueenBreathPeriod = 2.5f;

        [Tooltip("The nest's ants.")]
        [SerializeField] private NestAnt[] _ants = new NestAnt[0];

        [Tooltip("The lantern flames and the Queen's breath, in the nest picture and in the room paintings.")]
        [SerializeField] private NestFlipbook[] _flipbooks = new NestFlipbook[0];

        private GameSettingsBridge _linkedBridge;
        private SettingsModel _model;
        private Action _onSettingsChanged;
        private bool _still;

        /// <summary>True while Reduced motion holds everything still.</summary>
        public bool IsStill => _still;

        /// <summary>True while linked to Bootstrap's settings.</summary>
        public bool IsLinked => _model != null;

        /// <summary>How many ants this drives.</summary>
        public int Ants => _ants.Length;

        /// <summary>One of the ants.</summary>
        public NestAnt GetAnt(int index) => _ants[index];

        /// <summary>How many flipbooks this drives.</summary>
        public int Flipbooks => _flipbooks.Length;

        /// <summary>One of the flipbooks.</summary>
        public NestFlipbook GetFlipbook(int index) => _flipbooks[index];

        private void Awake()
        {
            _onSettingsChanged = OnSettingsChanged;
        }

        private void OnDisable()
        {
            Unlink();
        }

        private void Update()
        {
            // Unity's == : a destroyed bridge equals null, so a gone Bootstrap also leads to Relink.
            if (_model == null || _linkedBridge == null || _linkedBridge != GameSettingsBridge.Current)
            {
                Relink();
            }
            if (_still)
            {
                return;
            }

            float seconds = Time.unscaledDeltaTime;
            for (int i = 0; i < _ants.Length; i++)
            {
                if (_ants[i] != null)
                {
                    _ants[i].Tick(seconds);
                }
            }
            for (int i = 0; i < _flipbooks.Length; i++)
            {
                if (_flipbooks[i] != null && _flipbooks[i].isActiveAndEnabled)
                {
                    _flipbooks[i].Tick(seconds);
                }
            }
        }

        private void Relink()
        {
            Unlink();
            GameSettingsBridge bridge = GameSettingsBridge.Current;
            if (bridge == null || bridge.Host == null)
            {
                return;
            }
            _linkedBridge = bridge;
            _model = bridge.Host.Model;
            _model.Changed += _onSettingsChanged;
            OnSettingsChanged();
        }

        private void Unlink()
        {
            if (_model != null)
            {
                _model.Changed -= _onSettingsChanged;
                _model = null;
            }
            _linkedBridge = null;
        }

        private void OnSettingsChanged()
        {
            _still = _model != null && _model.ReducedMotion;
        }
    }
}
