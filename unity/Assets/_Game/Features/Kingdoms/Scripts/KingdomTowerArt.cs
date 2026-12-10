using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One kingdom's tower art (or the plain brown set used before a kingdom is chosen): for each tower,
    /// the 64 px idle and attack loops at level 1 and its upgrade looks (path A: level 2 = A1, level 3 = A2,
    /// Nilly 12-06), the attack effect (a shot's travel loop and the impact), and the kingdom's mound that
    /// is built under every tower. Made by Tools > Hold the Hill > Kingdoms > Build Tower Art from the
    /// ant-kingdoms Aseprite set.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Kingdoms/Kingdom Tower Art", fileName = "TowerArt_")]
    public class KingdomTowerArt : ScriptableObject
    {
        /// <summary>One look of a tower: its idle loop and attack row.</summary>
        [Serializable]
        public class Look
        {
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
        }

        /// <summary>One tower's look in this kingdom.</summary>
        [Serializable]
        public class Entry
        {
            [Tooltip("The shop data of the tower this art is for.")]
            public TowerData Tower;

            [Tooltip("The art's class in the source set (tank, knight, monk, assassin, alchemist, sniper, cleric, artificer).")]
            public string ArtClass;

            [Tooltip("What this kingdom calls the tower, e.g. Ember Bulwark (Nilly 12-06: one name per kingdom and class). Empty in the plain set, where the tower keeps its own name.")]
            public string DisplayName;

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

            [Tooltip("The shop card picture: the 64 px idle loop's first frame (Nilly 12-06, until icons are found).")]
            public Sprite Card;

            [Tooltip("The upgrade looks: element 0 is level 2 (path A1), element 1 is level 3 (A2).")]
            public Look[] Upgrades = Array.Empty<Look>();

            [Tooltip("The attack effect's travel loop, drawn on the tower's shot (empty for melee).")]
            public Sprite[] Travel = Array.Empty<Sprite>();

            [Min(0.01f)] public float TravelFrameSeconds = 0.08f;

            [Tooltip("The attack effect's impact, played once where a hit lands.")]
            public Sprite[] Impact = Array.Empty<Sprite>();

            [Min(0.01f)] public float ImpactFrameSeconds = 0.08f;

            /// <summary>The idle and attack frames for a tower at <paramref name="level"/> (1 is the base).</summary>
            public void LookAt(int level, out Sprite[] idle, out float idleSeconds, out Sprite[] attack, out float attackSeconds, out int hitFrame)
            {
                int index = level - 2;
                if (Upgrades != null && Upgrades.Length > 0 && index >= 0)
                {
                    Look look = Upgrades[Math.Min(index, Upgrades.Length - 1)];
                    if (look != null && look.Idle != null && look.Idle.Length > 0)
                    {
                        idle = look.Idle;
                        idleSeconds = look.IdleFrameSeconds;
                        attack = look.Attack;
                        attackSeconds = look.AttackFrameSeconds;
                        hitFrame = look.HitFrame;
                        return;
                    }
                }

                idle = Idle;
                idleSeconds = IdleFrameSeconds;
                attack = Attack;
                attackSeconds = AttackFrameSeconds;
                hitFrame = HitFrame;
            }
        }

        [Tooltip("The KingdomCatalogue id, e.g. fire.")]
        [SerializeField] private string _kingdomId;

        [SerializeField] private List<Entry> _towers = new List<Entry>();

        [Header("Mound")]
        [Tooltip("The kingdom building its mound, from bare ground to the finished mound (plays once).")]
        [SerializeField] private Sprite[] _moundBuild = Array.Empty<Sprite>();

        [Tooltip("Seconds each build frame shows (the sheet's own times).")]
        [SerializeField] private float[] _moundBuildSeconds = Array.Empty<float>();

        [Tooltip("The finished mound's idle loop.")]
        [SerializeField] private Sprite[] _moundIdle = Array.Empty<Sprite>();

        [SerializeField, Min(0.01f)] private float _moundIdleFrameSeconds = 0.2f;

        public string KingdomId => _kingdomId;

        public IReadOnlyList<Entry> Towers => _towers;

        public IReadOnlyList<Sprite> MoundBuild => _moundBuild;

        public IReadOnlyList<Sprite> MoundIdle => _moundIdle;

        public float MoundIdleFrameSeconds => _moundIdleFrameSeconds;

        /// <summary>Seconds build frame <paramref name="frame"/> shows.</summary>
        public float MoundBuildFrameSeconds(int frame)
        {
            return _moundBuildSeconds != null && frame >= 0 && frame < _moundBuildSeconds.Length
                ? Mathf.Max(0.01f, _moundBuildSeconds[frame])
                : 0.1f;
        }

        /// <summary>How long the mound takes to build: the sum of its build frames.</summary>
        public float MoundBuildSeconds
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < (_moundBuild != null ? _moundBuild.Length : 0); i++)
                {
                    total += MoundBuildFrameSeconds(i);
                }

                return total;
            }
        }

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

        /// <summary>The art of class <paramref name="artClass"/> (tank, sniper, ...), or null when this set has none.</summary>
        public Entry FindClass(string artClass)
        {
            if (string.IsNullOrEmpty(artClass))
            {
                return null;
            }

            foreach (Entry entry in _towers)
            {
                if (entry != null && entry.ArtClass == artClass)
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

        /// <summary>Builder only: the mound's build frames (with their times) and idle loop.</summary>
        public void SetMoundForBuilder(Sprite[] build, float[] buildSeconds, Sprite[] idle, float idleFrameSeconds)
        {
            _moundBuild = build;
            _moundBuildSeconds = buildSeconds;
            _moundIdle = idle;
            _moundIdleFrameSeconds = idleFrameSeconds;
        }
#endif
    }
}
