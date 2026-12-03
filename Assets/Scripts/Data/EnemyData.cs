using UnityEngine;

namespace Project.Data
{
    [CreateAssetMenu(fileName = "NewEnemy", menuName = "Project/Data/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [field: Header("Core Stats")]
        [field: SerializeField] public string EnemyName { get; private set; } = "Grunt";
        [field: SerializeField] public int MaxHealth { get; private set; } = 100;
        [field: SerializeField] public float MoveSpeed { get; private set; } = 3.5f;

        [field: Header("Combat")]
        [field: SerializeField] public int AttackDamage { get; private set; } = 25;

        [field: Header("Behavior")]
        [field: Tooltip("Dig through one blocking tile while chasing. Leave off for normal enemies.")]
        [field: SerializeField] public bool CanBurrow { get; private set; }
        [field: Tooltip("Dig the next ground tile toward the player, including the floor below. Surface crabs stay off.")]
        [field: SerializeField] public bool DigToPlayer { get; private set; }
        [field: Tooltip("Strikes required to clear one tile. Player mining uses 3.")]
        [field: SerializeField] public int BurrowHits { get; private set; } = 3;
        [field: Tooltip("Drop into a tunnel mouth while chasing. Off keeps the enemy on flat ground.")]
        [field: SerializeField] public bool CanEnterOpenings { get; private set; } = true;
        [field: Tooltip("Stay idle until the player has a clear line of sight. Cave goblins use this.")]
        [field: SerializeField] public bool SleepUntilSeen { get; private set; }
        [field: Tooltip("Seconds spent away from the player before this enemy returns to its pool. 0 keeps it out.")]
        [field: SerializeField] public float RecallAfter { get; private set; }

        [field: Header("Loot")]
        [field: Tooltip("Ore scored when this enemy is killed. Empty awards nothing.")]
        [field: SerializeField] public string ContainedOre { get; private set; }
    }
}
