using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// A ring left where an enemy burst (the Bombardier Beetle): it grows out to the blast radius and
    /// fades, so the player sees what just stunned the towers. Made at run time in the enemy's own
    /// scene, so it unloads with the level. Only a picture.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyBurstRing : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Color _color;
        private float _radius;
        private float _seconds;
        private float _clock;

        /// <summary>
        /// Leaves a ring at <paramref name="at"/> growing to <paramref name="radius"/> world units over
        /// <paramref name="seconds"/>. <paramref name="ring"/> is a ring sprite one world unit across,
        /// drawn like <paramref name="like"/>. Does nothing outside Play mode or without a sprite.
        /// </summary>
        public static EnemyBurstRing Spawn(Sprite ring, SpriteRenderer like, Vector3 at, float radius, Color color, float seconds, Scene scene)
        {
            if (ring == null || !Application.isPlaying)
            {
                return null;
            }

            var holder = new GameObject("Enemy Burst Ring");
            if (scene.IsValid() && scene.isLoaded)
            {
                SceneManager.MoveGameObjectToScene(holder, scene);
            }
            holder.transform.position = at;

            var renderer = holder.AddComponent<SpriteRenderer>();
            renderer.sprite = ring;
            if (like != null)
            {
                renderer.sharedMaterial = like.sharedMaterial;
                renderer.sortingLayerID = like.sortingLayerID;
                renderer.sortingOrder = like.sortingOrder;
            }

            EnemyBurstRing burst = holder.AddComponent<EnemyBurstRing>();
            burst._renderer = renderer;
            burst._color = color;
            burst._radius = Mathf.Max(0.05f, radius);
            burst._seconds = Mathf.Max(0.05f, seconds);
            burst.Show(0f);
            return burst;
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            if (_clock >= _seconds)
            {
                Destroy(gameObject);
                return;
            }

            Show(_clock / _seconds);
        }

        private void Show(float t)
        {
            float diameter = Mathf.Lerp(0.3f, _radius * 2f, t);
            transform.localScale = new Vector3(diameter, diameter, 1f);
            Color color = _color;
            color.a *= 1f - t;
            _renderer.color = color;
        }
    }
}
