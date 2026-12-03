using UnityEngine;

namespace Project.Settings
{
    /// <summary>
    /// Per-level knobs. Early levels keep the easy numbers. Later levels raise slime count,
    /// shorten the powerup, and stretch pickup waits.
    /// </summary>
    [CreateAssetMenu(fileName = "Level", menuName = "Project/Settings/Level Difficulty")]
    public class LevelDifficulty : ScriptableObject
    {
        public static LevelDifficulty Current { get; private set; }

        [field: Header("Surface")]
        [field: SerializeField, Min(0)] public int SurfaceSlimes { get; private set; } = 1;
        [field: SerializeField, Min(0f)] public float SlimeRefill { get; private set; } = 22f;
        [field: Tooltip("Seconds between bats. The first one arrives a few seconds after play starts.")]
        [field: SerializeField, Min(1f)] public float BatInterval { get; private set; } = 60f;

        [field: Header("Powerup")]
        [field: SerializeField, Min(0.5f)] public float PowerupDuration { get; private set; } = 12f;
        [field: Tooltip("Seconds after play starts, then between star powerups.")]
        [field: SerializeField, Min(1f)] public float StarInterval { get; private set; } = 26f;

        [field: Header("Shield")]
        [field: SerializeField, Min(1)] public int ShieldHits { get; private set; } = 5;
        [field: Tooltip("Seconds after play starts, then between shield pickups.")]
        [field: SerializeField, Min(1f)] public float ShieldInterval { get; private set; } = 22f;

        [field: Header("Health")]
        [field: Tooltip("Seconds after play starts, then between health potions.")]
        [field: SerializeField, Min(1f)] public float PotionInterval { get; private set; } = 24f;

        [field: Header("Combat")]
        [field: Tooltip("Multiplies damage enemies and traps deal to the player.")]
        [field: SerializeField, Min(0.1f)] public float EnemyDamageScale { get; private set; } = 1f;
        [field: Tooltip("Multiplies enemy health. Kept for older data. Sword hits below decide how many swings an enemy lasts.")]
        [field: SerializeField, Min(0.1f)] public float EnemyHealthScale { get; private set; } = 1f;
        [field: Tooltip("Sword swings to defeat an enemy. A swing does 10.")]
        [field: SerializeField, Min(1)] public int SwordHits { get; private set; } = 3;
        [field: Tooltip("Sword swings before the moss giant opens its finisher. A swing does 10.")]
        [field: SerializeField, Min(1)] public int MossSwings { get; private set; } = 4;

        public static void Use(LevelDifficulty level)
        {
            Current = level;
        }

        public static int ScalePlayerDamage(int damage)
        {
            if (damage <= 0)
                return 0;

            if (damage >= 500)
                return damage;

            float scale = Current != null ? Current.EnemyDamageScale : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(damage * scale));
        }

        public static int ScaleEnemyHealth(int health)
        {
            if (health <= 0)
                return 0;

            int hits = Current != null ? Mathf.Max(1, Current.SwordHits) : 3;
            return hits * 10;
        }

        public static int MossHealth()
        {
            int swings = Current != null ? Mathf.Max(1, Current.MossSwings) : 6;
            return swings * 10;
        }
    }
}
