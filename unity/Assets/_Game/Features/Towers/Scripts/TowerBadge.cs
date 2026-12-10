using System.Collections.Generic;
using HoldTheHill.Core;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A small coloured pip beside a tower while another tower helps it (a scaffold, a hearth, a mark's
    /// order), so the help is visible on the helped tower and not by its colour alone: each kind sits
    /// in its own place. Made on the tower the first time; hidden again when its time runs out.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerBadge : MonoBehaviour
    {
        private const string NamePrefix = "Badge ";
        private static readonly Dictionary<string, string> s_names = new Dictionary<string, string>();

        private float _left;

        /// <summary>Shows the <paramref name="kind"/> pip on <paramref name="tower"/> for <paramref name="seconds"/> more.</summary>
        public static void Show(Tower tower, string kind, Color colour, Vector2 offset, float seconds)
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
                go.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = SpriteUtil.Square;
                renderer.color = colour;
                renderer.sortingOrder = 30;
                badge = go.AddComponent<TowerBadge>();
            }

            badge._left = Mathf.Max(badge._left, seconds);
            if (!badge.gameObject.activeSelf)
            {
                badge.gameObject.SetActive(true);
            }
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
