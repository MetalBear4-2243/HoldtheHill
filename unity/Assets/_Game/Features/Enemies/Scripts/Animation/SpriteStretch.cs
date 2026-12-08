using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Lays a child sprite (a square or ring one world unit across) out in world space, whatever
    /// scale its parent has: a line between two points (the toad's tongue, the beetle's charge
    /// path) or a ring of a given radius around a point (a blast radius, a target mark).
    /// The parent must not be turned; an enemy's root never is (only its Body turns).
    /// </summary>
    public static class SpriteStretch
    {
        /// <summary>Stretches <paramref name="line"/> from <paramref name="from"/> to <paramref name="to"/>, <paramref name="width"/> world units wide.</summary>
        public static void Between(Transform line, Vector3 from, Vector3 to, float width)
        {
            Vector3 along = to - from;
            along.z = 0f;
            float length = along.magnitude;

            Vector3 middle = (from + to) * 0.5f;
            middle.z = line.position.z;
            line.position = middle;
            line.rotation = Quaternion.Euler(0f, 0f, length > 0.0001f ? Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg : 0f);
            SetWorldScale(line, Mathf.Max(0.01f, length), width);
        }

        /// <summary>Puts <paramref name="ring"/> at <paramref name="centre"/> with a world radius of <paramref name="radius"/>.</summary>
        public static void Around(Transform ring, Vector3 centre, float radius)
        {
            centre.z = ring.position.z;
            ring.position = centre;
            ring.rotation = Quaternion.identity;
            SetWorldScale(ring, radius * 2f, radius * 2f);
        }

        /// <summary>Puts <paramref name="sheet"/> at <paramref name="centre"/>, <paramref name="width"/> by <paramref name="height"/> world units.</summary>
        public static void Cover(Transform sheet, Vector3 centre, float width, float height)
        {
            centre.z = sheet.position.z;
            sheet.position = centre;
            sheet.rotation = Quaternion.identity;
            SetWorldScale(sheet, width, height);
        }

        private static void SetWorldScale(Transform child, float x, float y)
        {
            Vector3 parent = child.parent != null ? child.parent.lossyScale : Vector3.one;
            // A tiled sprite (the charge-line and tongue tiles) is laid out, not stretched: its size
            // is the world size and its own scale only undoes the parents'.
            if (child.TryGetComponent(out SpriteRenderer renderer) && renderer.drawMode == SpriteDrawMode.Tiled)
            {
                renderer.size = new Vector2(x, y);
                child.localScale = new Vector3(1f / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), 1f / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
                return;
            }

            child.localScale = new Vector3(x / Mathf.Max(0.0001f, Mathf.Abs(parent.x)), y / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
        }
    }
}
