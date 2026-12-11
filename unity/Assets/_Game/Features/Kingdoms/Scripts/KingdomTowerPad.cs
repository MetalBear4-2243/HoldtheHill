using System;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The base pad under a placed tower (F7, 12-08): an ant-built crater in the kingdom's own material, so a
    /// tower never reads as decor on the ground. Shows the pad of the kingdom whose art the towers wear (the
    /// siege's defender kingdom, else the chosen one, else the plain set's). Set up by Build Beta Art.
    /// </summary>
    [DisallowMultipleComponent]
    public class KingdomTowerPad : MonoBehaviour
    {
        /// <summary>The pad tag of the plain brown set (no kingdom chosen).</summary>
        public const string PlainId = "plain";

        /// <summary>One kingdom's pad picture.</summary>
        [Serializable]
        public class Entry
        {
            public string KingdomId;
            public Sprite Sprite;
        }

        [Tooltip("The renderer under the tower that draws the pad.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("One pad per kingdom, plus 'plain' for the brown set.")]
        [SerializeField] private Entry[] _pads = Array.Empty<Entry>();

        /// <summary>The kingdom whose pad shows now: the siege defender's, else the chosen kingdom's, else plain.</summary>
        public static string KingdomInUse =>
            KingdomTowerLook.DefenderOverrideOn ? KingdomTowerLook.DefenderOverrideId
            : ColonyGrowth.HasChosen ? ColonyGrowth.Chosen
            : PlainId;

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
        }

        private void HandleKingdomChosen(string id)
        {
            Refresh();
        }

        /// <summary>Shows the pad of <see cref="KingdomInUse"/> (the plain pad when that kingdom has none).</summary>
        public void Refresh()
        {
            if (_renderer == null)
            {
                return;
            }

            Sprite pad = Find(KingdomInUse) ?? Find(PlainId);
            _renderer.sprite = pad;
            _renderer.enabled = pad != null;
        }

        /// <summary>The pad drawn for <paramref name="kingdomId"/>, or null.</summary>
        public Sprite Find(string kingdomId)
        {
            if (_pads == null || string.IsNullOrEmpty(kingdomId))
            {
                return null;
            }

            foreach (Entry entry in _pads)
            {
                if (entry != null && entry.Sprite != null && string.Equals(entry.KingdomId, kingdomId, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Sprite;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>For the builder.</summary>
        public void SetForBuilder(SpriteRenderer renderer, Entry[] pads)
        {
            _renderer = renderer;
            _pads = pads;
        }
#endif
    }
}
