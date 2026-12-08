using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>
    /// One almanac entry: a tower or an enemy (bosses are enemies with <see cref="IsBoss"/> set).
    /// A tower entry reads its name, icon, cost and description from its <see cref="TowerData"/>, so
    /// the shop and the almanac never disagree; fill a field here only to show something different.
    /// Enemy stats are copied from the prefab by Build Almanac, because the enemy class keeps damage
    /// and speed private; rerun it after rebalancing an enemy.
    /// </summary>
    [CreateAssetMenu(fileName = "New Almanac Entry", menuName = "Hold the Hill/Almanac Entry")]
    public class AlmanacEntry : ScriptableObject
    {
        [SerializeField] private AlmanacCategory _category;

        [Tooltip("Listed after the other enemies, with a Boss tag.")]
        [SerializeField] private bool _isBoss;

        [Header("Shown")]
        [Tooltip("Leave empty on a tower to use its TowerData name.")]
        [SerializeField] private string _displayName;

        [Tooltip("Leave empty on a tower to use its TowerData icon.")]
        [SerializeField] private Sprite _icon;

        [Tooltip("What it does in play. Leave empty on a tower to use its TowerData description.")]
        [TextArea(2, 5)]
        [SerializeField] private string _description;

        [Tooltip("Who this bug is, in its own voice or ours. Not shown while empty.")]
        [TextArea(3, 10)]
        [SerializeField] private string _personality;

        [Header("Tower")]
        [SerializeField] private TowerData _tower;

        [Header("Enemy (copied from the prefab by Build Almanac)")]
        [SerializeField] private GameObject _enemyPrefab;
        [SerializeField] private double _health;
        [SerializeField] private int _damage;
        [SerializeField] private float _speed;

        public AlmanacCategory Category => _category;
        public bool IsBoss => _isBoss;
        public string Personality => _personality;

        public string DisplayName => FirstFilled(_displayName, _tower != null ? _tower.towerName : null, name);

        public Sprite Icon => _icon != null ? _icon : (_tower != null ? _tower.towerIcon : null);

        public string Description => FirstFilled(_description, _tower != null ? _tower.towerDescription : null, string.Empty);

        /// <summary>The numbers line: cost for a tower, health, damage and speed for an enemy.</summary>
        public string StatsLine
        {
            get
            {
                if (_category == AlmanacCategory.Tower)
                {
                    return _tower != null ? AlmanacText.TowerStats(_tower.honeydewCost) : string.Empty;
                }

                return _enemyPrefab != null ? AlmanacText.EnemyStats(_health, _damage, _speed) : string.Empty;
            }
        }

        private static string FirstFilled(string first, string second, string fallback)
        {
            if (!string.IsNullOrWhiteSpace(first))
            {
                return first.Trim();
            }

            return !string.IsNullOrWhiteSpace(second) ? second.Trim() : fallback;
        }
    }
}
