using System.Collections.Generic;
using HoldTheHill.Core;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A small coloured pip beside a tower while another tower helps it (a scaffold, a hearth, a mark's
    /// order), so the help is visible on the helped tower and not by its colour alone: each kind has its
    /// own place and its own shape (a hearth's diamond, a scaffold's plank, a mark's cross), on a dark
    /// backing so it reads on any ground. Made on the tower the first time; hidden again when its time runs out.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerBadge : MonoBehaviour
    {
        /// <summary>The pip's outline. Three kinds of help, three shapes.</summary>
        public enum Shape
        {
            /// <summary>A square on its corner (the Hearth Drummer's ember).</summary>
            Diamond,
            /// <summary>A wide flat bar (the Mallet Drummer's scaffold plank).</summary>
            Plank,
            /// <summary>Two crossed bars (the Gas Sapper's mark).</summary>
            Cross,
        }

        /// <summary>The pip's longest side in world units (a tower is 1 wide).</summary>
        public const float Size = 0.26f;

        /// <summary>How much wider than the pip its dark backing is, on every side.</summary>
        public const float Rim = 0.04f;

        private const string NamePrefix = "Badge ";
        private static readonly Color Backing = new Color(0.09f, 0.07f, 0.06f, 1f);
        private static readonly Dictionary<string, string> s_names = new Dictionary<string, string>();

        private float _left;

        /// <summary>Shows the <paramref name="kind"/> pip on <paramref name="tower"/> for <paramref name="seconds"/> more.</summary>
        public static void Show(Tower tower, string kind, Color colour, Vector2 offset, float seconds, Shape shape = Shape.Diamond)
        {
            if (tower == null || seconds <= 0f)
            {
                return;
            }

            if (!s_names.TryGetValue(kind, out string name))
            {
                name = NamePrefix + kind;
                s_names[kind] = name;
            }

            Transform holder = tower.transform.Find(name);
            TowerBadge badge = holder != null ? holder.GetComponent<TowerBadge>() : null;
            if (badge == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(tower.transform, false);
                go.transform.localPosition = offset;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, shape == Shape.Diamond ? 45f : 0f);
                foreach (Vector2 bar in BarsOf(shape))
                {
                    AddBar(go.transform, bar + new Vector2(Rim * 2f, Rim * 2f), Backing, 30);
                }

                foreach (Vector2 bar in BarsOf(shape))
                {
                    AddBar(go.transform, bar, colour, 31);
                }

                badge = go.AddComponent<TowerBadge>();
            }

            badge._left = Mathf.Max(badge._left, seconds);
            if (!badge.gameObject.activeSelf)
            {
                badge.gameObject.SetActive(true);
            }
        }

        /// <summary>The bars (width, height) a shape is drawn with, all centred on the pip.</summary>
        /// <summary>
        /// The same pip, drawn as a small picture (the Mallet Drummer's scaffold frame) instead of plain bars.
        /// </summary>
        public static void Show(Tower tower, string kind, Sprite picture, Vector2 offset, float seconds)
        {
            if (tower == null || picture == null || seconds <= 0f)
            {
                return;
            }

            if (!s_names.TryGetValue(kind, out string name))
            {
                name = NamePrefix + kind;
                s_names[kind] = name;
            }

            Transform holder = tower.transform.Find(name);
            TowerBadge badge = holder != null ? holder.GetComponent<TowerBadge>() : null;
            if (badge == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(tower.transform, false);
                go.transform.localPosition = offset;
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = picture;
                renderer.sortingOrder = 31;
                badge = go.AddComponent<TowerBadge>();
            }

            badge._left = Mathf.Max(badge._left, seconds);
            if (!badge.gameObject.activeSelf)
            {
                badge.gameObject.SetActive(true);
            }
        }

        public static Vector2[] BarsOf(Shape shape)
        {
            switch (shape)
            {
                case Shape.Plank:
                    return new[] { new Vector2(Size * 1.25f, Size * 0.5f) };
                case Shape.Cross:
                    return new[] { new Vector2(Size * 1.15f, Size * 0.36f), new Vector2(Size * 0.36f, Size * 1.15f) };
                default:
                    // Turned 45 degrees by the holder: its points are Size * 1.13 apart.
                    return new[] { new Vector2(Size * 0.8f, Size * 0.8f) };
            }
        }

        private static void AddBar(Transform parent, Vector2 size, Color colour, int order)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteUtil.Square;
            renderer.color = colour;
            renderer.sortingOrder = order;
        }

        /// <summary>True while <paramref name="tower"/> shows the <paramref name="kind"/> pip.</summary>
        public static bool IsShown(Tower tower, string kind)
        {
            Transform holder = tower != null ? tower.transform.Find(NamePrefix + kind) : null;
            return holder != null && holder.gameObject.activeSelf;
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            if (_left <= 0f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
