using UnityEngine;

namespace Project.Settings
{
    [CreateAssetMenu(fileName = "DifficultyConfig", menuName = "Project/Settings/Difficulty Configuration")]
    public class DifficultyConfiguration : ScriptableObject
    {
        [field: SerializeField, Range(0.5f, 3.0f)] public float EnemyHealthMultiplier { get; private set; } = 1.0f;
        [field: SerializeField, Range(0.5f, 3.0f)] public float EnemyDamageMultiplier { get; private set; } = 1.0f;
        [field: SerializeField] public bool FriendlyFireEnabled { get; private set; } = false;
    }
}
