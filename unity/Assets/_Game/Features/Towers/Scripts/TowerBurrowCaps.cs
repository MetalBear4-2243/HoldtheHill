using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Draws the burrow cap (a closed mound) over every burrowed tower and hides the ant under it,
    /// so "burrowed" reads as a picture and not only as a faded tint. One per level; it watches
    /// <see cref="TowerRegistry"/> and never touches the towers' own rules.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerBurrowCaps : MonoBehaviour
    {
        [Tooltip("The mound closing over the ant, played once.")]
        [SerializeField] private Sprite[] _in = new Sprite[0];

        [Tooltip("The closed mound, looped while the tower stays down.")]
        [SerializeField] private Sprite[] _idle = new Sprite[0];

        [Tooltip("The mound opening, played once when the tower comes back up.")]
        [SerializeField] private Sprite[] _out = new Sprite[0];

        [SerializeField, Min(0.01f)] private float _inOutFrameSeconds = 0.08f;
        [SerializeField, Min(0.01f)] private float _idleFrameSeconds = 0.5f;

        [Tooltip("World size of the cap against its art (a tower is drawn at 0.8).")]
        [SerializeField, Min(0.1f)] private float _scale = 0.8f;

        [SerializeField] private int _sortingOrder = 11;

        private sealed class Cap
        {
            public Tower Tower;
            public SpriteRenderer Renderer;
            public bool Down;
            public float Clock;
            public bool Leaving;
            public bool WasBuilding;
            public readonly List<SpriteRenderer> Hidden = new List<SpriteRenderer>();
        }

        private readonly List<Cap> _caps = new List<Cap>();
        private readonly List<SpriteRenderer> _scratch = new List<SpriteRenderer>();

        /// <summary>How many caps are showing (for tests).</summary>
        public int Showing
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _caps.Count; i++)
                {
                    if (_caps[i].Renderer.enabled)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        private void LateUpdate()
        {
            if (_idle.Length == 0)
            {
                return;
            }

            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower != null && tower.Burrowed && Find(tower) == null)
                {
                    _caps.Add(Make(tower));
                }
            }

            for (int i = _caps.Count - 1; i >= 0; i--)
            {
                Cap cap = _caps[i];
                if (cap.Tower == null)
                {
                    Destroy(cap.Renderer.gameObject);
                    _caps.RemoveAt(i);
                    continue;
                }

                Tick(cap);
            }
        }

        private Cap Find(Tower tower)
        {
            for (int i = 0; i < _caps.Count; i++)
            {
                if (_caps[i].Tower == tower)
                {
                    return _caps[i];
                }
            }
            return null;
        }

        private Cap Make(Tower tower)
        {
            var go = new GameObject("Burrow Cap");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = _sortingOrder;
            renderer.enabled = false;
            go.transform.localScale = Vector3.one * _scale;
            return new Cap { Tower = tower, Renderer = renderer, WasBuilding = tower.IsBuilding };
        }

        private void Tick(Cap cap)
        {
            // A tower burrowed while its mound goes up: the mound shows the ant when the build ends
            // (KingdomTowerMound, in Update), after the cap has already put the ant's other parts away.
            bool building = cap.Tower.IsBuilding;
            bool buildEnded = cap.WasBuilding && !building;
            cap.WasBuilding = building;

            bool burrowed = cap.Tower.Burrowed;
            if (burrowed && !cap.Down)
            {
                cap.Down = true;
                cap.Leaving = false;
                cap.Clock = 0f;
                cap.Renderer.enabled = true;
            }
            else if (!burrowed && cap.Down)
            {
                cap.Down = false;
                cap.Leaving = true;
                cap.Clock = 0f;
                ShowAnt(cap);
            }

            if (!cap.Renderer.enabled)
            {
                return;
            }

            cap.Renderer.transform.position = cap.Tower.transform.position;
            cap.Clock += Time.deltaTime;
            if (cap.Leaving)
            {
                int index = (int)(cap.Clock / _inOutFrameSeconds);
                if (index >= _out.Length)
                {
                    cap.Leaving = false;
                    cap.Renderer.enabled = false;
                    return;
                }

                cap.Renderer.sprite = _out[index];
                return;
            }

            float inSeconds = _in.Length * _inOutFrameSeconds;
            if (cap.Clock < inSeconds)
            {
                cap.Renderer.sprite = _in[Mathf.Min(_in.Length - 1, (int)(cap.Clock / _inOutFrameSeconds))];
                return;
            }

            // The mound is closed: the ant under it is put away (the cap is smaller than some ants), and
            // put away again if the build ended under the cap and switched the ant back on. HideAnt only
            // takes renderers that are on, so the unburrow shows exactly what was hidden.
            if (cap.Hidden.Count == 0 || buildEnded)
            {
                HideAnt(cap);
            }

            int idle = (int)((cap.Clock - inSeconds) / _idleFrameSeconds) % _idle.Length;
            cap.Renderer.sprite = _idle[idle];
        }

        private void HideAnt(Cap cap)
        {
            cap.Tower.GetComponentsInChildren(false, _scratch);
            for (int i = 0; i < _scratch.Count; i++)
            {
                if (_scratch[i].enabled)
                {
                    _scratch[i].enabled = false;
                    cap.Hidden.Add(_scratch[i]);
                }
            }

            _scratch.Clear();
        }

        private static void ShowAnt(Cap cap)
        {
            for (int i = 0; i < cap.Hidden.Count; i++)
            {
                if (cap.Hidden[i] != null)
                {
                    cap.Hidden[i].enabled = true;
                }
            }

            cap.Hidden.Clear();
        }

        private void OnDisable()
        {
            for (int i = 0; i < _caps.Count; i++)
            {
                ShowAnt(_caps[i]);
                if (_caps[i].Renderer != null)
                {
                    _caps[i].Renderer.enabled = false;
                }

                _caps[i].Down = false;
            }
        }
    }
}
