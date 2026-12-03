using UnityEngine;

namespace Project.Configuration
{
    [CreateAssetMenu(fileName = "NewMovementConfig", menuName = "Project/Configuration/Movement Data")]
    public class PlayerMovementData : ScriptableObject
    {
        [Header("Walking Settings")]
        [field: SerializeField, Range(1f, 20f)] public float BaseSpeed { get; private set; } = 8f;
        [field: SerializeField, Range(1f, 50f)] public float Acceleration { get; private set; } = 25f;

        [Header("Airborne Settings")]
        [field: SerializeField, Range(5f, 30f)] public float JumpForce { get; private set; } = 15f;
        [field: SerializeField, Range(0f, 5f)] public float GravityMultiplier { get; private set; } = 2.5f;
        [field: SerializeField, Range(0f, 5f)] public float BaseGravity { get; private set; } = 2f;
        [field: SerializeField, Range(0f, 0.5f)] public float CoyoteTime { get; private set; } = 0.15f;
        [field: SerializeField, Range(0f, 0.5f)] public float JumpBufferTime { get; private set; } = 0.1f;

        [Header("Special Abilities")]
        [field: SerializeField] public bool CanDash { get; private set; } = true;
        [field: SerializeField, Range(10f, 50f)] public float DashVelocity { get; private set; } = 25f;
        [field: SerializeField, Range(10f, 50f)] public float DashSpeed { get; private set; } = 25f;
        [field: SerializeField, Range(0.05f, 1f)] public float DashDuration { get; private set; } = 0.2f;
        [field: SerializeField, Range(0.5f, 10f)] public float WallSlideSpeed { get; private set; } = 2f;
        [field: SerializeField] public Vector2 WallJumpForce { get; private set; } = new Vector2(8f, 20f);
    }
}
