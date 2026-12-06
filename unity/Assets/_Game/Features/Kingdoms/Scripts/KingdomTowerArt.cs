using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One kingdom's tower art: for each tower it has art for, the 64 px idle and attack loops drawn on
    /// the map and the 32 px picture on the shop card. A tower with no entry keeps the prefab's own art.
    /// Made by Tools > Hold the Hill > Kingdoms > Build Tower Art from the ant-kingdoms Aseprite set.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Kingdoms/Kingdom Tower Art", fileName = "TowerArt_")]
    public class KingdomTowerArt : ScriptableObject
    {
        /// <summary>One tower's look in this kingdom.</summary>
        [Serializable]
        public class Entry
        {
            [Tooltip("The shop data of the tower this art is for.")]
            public TowerData Tower;

            [Tooltip("The art's class in the source set (tank, knight, monk, assassin, alchemist, sniper, cleric, artificer).")]
            public string ArtClass;

            [Tooltip("The 64 px idle loop, in order.")]
            public Sprite[] Idle = Array.Empty<Sprite>();

            [Tooltip("Seconds each idle frame shows.")]
            [Min(0.01f)] public float IdleFrameSeconds = 0.16f;

            [Tooltip("The 64 px attack row, in order.")]
            public Sprite[] Attack = Array.Empty<Sprite>();

            [Tooltip("Seconds each attack frame shows (the row's average; the sheet's own times are uneven).")]
            [Min(0.01f)] public float AttackFrameSeconds = 0.1f;

            [Tooltip("The attack frame where the blow lands (0 is the first).")]
            [Min(0)] public int HitFrame = 2;

            [Tooltip("The 32 px picture for the shop card (the idle loop's first frame).")]
            public Sprite Card;
        }

        [Tooltip("The KingdomCatalogue id, e.g. fire.")]
        [SerializeField] private string _kingdomId;

        [SerializeField] private List<Entry> _towers = new List<Entry>();

        public string KingdomId => _kingdomId;

        public IReadOnlyList<Entry> Towers => _towers;

        /// <summary>The art for <paramref name="tower"/>, or null when this kingdom has none for it.</summary>
        public Entry Find(TowerData tower)
        {
            if (tower == null)
            {
                return null;
            }

            foreach (Entry entry in _towers)
            {
                if (entry != null && entry.Tower == tower)
                {
                    return entry;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Builder only: the kingdom id and every tower's art.</summary>
        public void SetForBuilder(string kingdomId, List<Entry> towers)
        {
            _kingdomId = kingdomId;
            _towers = towers;
        }
#endif
    }
}
