using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using FleuffStudios.Sandbox;
using Project.Architecture;
using Project.Configuration;
using Project.Managers;

public class PlayerController : MonoBehaviour
{
    [Header("Dependencies")]
    [Tooltip("The current movement configuration driving this character.")]
    [SerializeField] private PlayerMovementData _currentMovementData;
    [SerializeField] private GameObject _waterLeakPrefab;

    [Header("Environment Checks")]
    [SerializeField] private Transform _wallCheckPoint;
    [SerializeField] private LayerMask _groundLayer = 1 | (1 << 3);

    public GameObject WaterLeakPrefab => _waterLeakPrefab;

    public Rigidbody2D RB { get; private set; }
    public Animator Anim { get; private set; }

    public float InputX { get; protected set; }
    public float InputY { get; protected set; }
    public bool JumpInput { get; protected set; }
    public bool AttackInput { get; protected set; }
    public bool MineInput { get; protected set; }
    public bool MineHighInput { get; protected set; }
    public bool SprintInput { get; protected set; }
    public bool DashInput { get; protected set; }
    public float Facing { get; protected set; } = 1f;

    public float CoyoteTimer { get; private set; }
    public float JumpBufferTimer { get; private set; }
    public bool SuppressJumpImpulse { get; set; }
    public PlayerMovementData Data => _currentMovementData;

    public float JumpForce => _currentMovementData != null ? _currentMovementData.JumpForce : 0f;
    public float BaseSpeed => _currentMovementData != null ? _currentMovementData.BaseSpeed : 8f;

    public PlayerIdleState IdleState { get; private set; }
    public PlayerWalkState WalkState { get; private set; }
    public PlayerRunState RunState { get; private set; }
    public PlayerJumpState JumpState { get; private set; }
    public PlayerAttackState AttackState { get; private set; }
    public PlayerMineState MineState { get; private set; }
    public PlayerClimbState ClimbState { get; private set; }
    public PlayerHurtState HurtState { get; private set; }
    public PlayerDeathState DeathState { get; private set; }
    public PlayerFallState FallState { get; private set; }
    public PlayerDashState DashState { get; private set; }
    public PlayerWallSlideState WallSlideState { get; private set; }

    public bool IsDead { get; private set; }
    public bool HasSword
    {
        get => _hasSword;
        set
        {
            _hasSword = value;
            if (_hasSword)
                ApplyFireSwordClip();
        }
    }
    private bool _hasSword;
    private bool _fireSwordAttack;
    public bool HasMiningBoost { get; set; }
    public bool HasHealthBoost { get; set; }
    public bool ShopOpen { get; private set; }

    private StateMachine _stateMachine;
    private Collider2D _collider;
    private Tilemap[] _tilemaps;
    private Tilemap _water;
    private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];
    private readonly List<Collider2D> _climbIgnored = new List<Collider2D>();
    private Vector2 _savedCapsuleSize;
    private bool _climbPassage;
    private float _moveLockedUntil;
    private float _wallRegrabTime;
    private Vector3 _spawnPosition;

    protected virtual void Awake()
    {
        Application.runInBackground = true;
        _spawnPosition = transform.position;
        RB = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        Anim = GetComponentInChildren<Animator>();
        if (Anim != null)
        {
            Anim.speed = 1f;
            Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Sprite-only clips get treated as finished after a one-shot jump, and the
            // run sprite never advances until the Game view is clicked.
            var sampling = typeof(Animator).GetProperty(
                "allowConstantClipSamplingOptimization",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (sampling != null && sampling.CanWrite)
                sampling.SetValue(Anim, false);
        }

        _stateMachine = new StateMachine();

        IdleState = new PlayerIdleState(this, _stateMachine, "Idle");
        WalkState = new PlayerWalkState(this, _stateMachine, "Walk");
        RunState = new PlayerRunState(this, _stateMachine, "Run");
        JumpState = new PlayerJumpState(this, _stateMachine, "Jump");
        AttackState = new PlayerAttackState(this, _stateMachine, "Attack");
        MineState = new PlayerMineState(this, _stateMachine, "Mine");
        ClimbState = new PlayerClimbState(this, _stateMachine, "Climb");
        HurtState = new PlayerHurtState(this, _stateMachine, "Hurt");
        DeathState = new PlayerDeathState(this, _stateMachine, "Death");
        FallState = new PlayerFallState(this, _stateMachine, "Jump");
        DashState = new PlayerDashState(this, _stateMachine, "Run");
        WallSlideState = new PlayerWallSlideState(this, _stateMachine, "Jump");

        _stateMachine.Initialize(IdleState);
    }

private void Update()
        {
            if (GameManager.WaitingToStart)
                return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                ClearShopInput();
                return;
            }

        if (ShopOpen)
            ClearShopInput();
        else
            ReadInput();

        UpdateAdvancedTimers();
        _stateMachine.LogicUpdate();
        CheckWater();
    }

    private void FixedUpdate()
    {
        _stateMachine.PhysicsUpdate();
        if (ShopOpen && RB != null)
            RB.linearVelocity = Vector2.zero;
        else
            CatchFastFall();
    }

    private void CatchFastFall()
    {
        if (RB == null || _collider == null || RB.linearVelocity.y > -8f)
            return;

        float drop = -RB.linearVelocity.y * Time.fixedDeltaTime;
        Vector2 origin = _collider.bounds.center;
        float distance = _collider.bounds.extents.y + drop + 0.08f;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, distance);
        if (hit.collider == null || hit.collider == _collider || hit.collider.isTrigger)
            return;

        float feetY = _collider.bounds.min.y;
        float surfaceY = hit.point.y;
        if (feetY - drop > surfaceY + 0.05f)
            return;

        RB.position += new Vector2(0f, surfaceY - feetY + 0.02f);
        RB.linearVelocity = new Vector2(RB.linearVelocity.x, 0f);
    }

    protected virtual void ReadInput() { }

    private void ClearShopInput()
    {
        InputX = 0f;
        InputY = 0f;
        JumpInput = false;
        AttackInput = false;
        MineInput = false;
        MineHighInput = false;
        SprintInput = false;
        DashInput = false;
        if (RB != null)
            RB.linearVelocity = Vector2.zero;
    }

    void ApplyFireSwordClip()
    {
        if (_fireSwordAttack || Anim == null || Anim.runtimeAnimatorController == null)
            return;

        AnimationClip attack = null;
        AnimationClip sword = null;
        AnimationClip[] clips = Anim.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip == null)
                continue;
            if (clip.name == "MineWorkerSwordAttack")
                sword = clip;
            else if (clip.name == "MineWorkerAttack2")
                attack = clip;
        }

        if (attack == null || sword == null)
            return;

        AnimatorOverrideController swap = new AnimatorOverrideController(Anim.runtimeAnimatorController);
        swap[attack] = sword;
        Anim.runtimeAnimatorController = swap;
        _fireSwordAttack = true;
    }

    public void EnterHurt()
    {
        if (IsDead)
            return;

        BaseState current = _stateMachine.CurrentState;
        if (current == AttackState || current == HurtState)
            return;

        _stateMachine.ChangeState(HurtState);
    }

    public void EnterDeath()
    {
        if (IsDead)
            return;

        IsDead = true;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPlayerHurt();
        _stateMachine.ChangeState(DeathState);
    }

    public void Respawn()
    {
        IsDead = false;
        SetClimbPassage(false);
        transform.position = _spawnPosition;
        if (RB != null)
        {
            RB.position = _spawnPosition;
            RB.linearVelocity = Vector2.zero;
        }

        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null)
            health.Revive();

        if (IdleState != null)
            _stateMachine.ChangeState(IdleState);
    }

    void CheckWater()
    {
        if (IsDead || _collider == null)
            return;

        if (_water == null)
            _water = FindWater();
        if (_water == null)
            return;

        Bounds bounds = _collider.bounds;
        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, 0f);
        if (!InWater(feet) && !InWater(feet + Vector3.down * 0.12f) && !InWater(bounds.center))
            return;

        PlayerHealth health = GetComponent<PlayerHealth>();
        if (health != null)
            health.LoseLife();
    }

    bool InWater(Vector3 world)
    {
        FleuffSandboxTile tile = _water.GetTile<FleuffSandboxTile>(_water.WorldToCell(world));
        return tile != null && tile.type == FleuffSandboxTile.TileType.Water;
    }

    static Tilemap FindWater()
    {
        Tilemap[] maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] != null && maps[i].name == "Water")
                return maps[i];
        }

        return null;
    }

    public bool IsGrounded()
    {
        if (RB != null)
        {
            int count = RB.GetContacts(_contacts);
            for (int i = 0; i < count; i++)
            {
                if (_contacts[i].normal.y > 0.4f)
                    return true;
            }
        }

        if (_collider == null)
            return false;

        Vector2 origin = _collider.bounds.center;
        float distance = _collider.bounds.extents.y + 0.3f;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, distance);
        return hit.collider != null && hit.collider != _collider;
    }

    private void UpdateAdvancedTimers()
    {
        if (Data == null)
            return;

        if (IsGrounded())
            CoyoteTimer = Data.CoyoteTime;
        else
            CoyoteTimer -= Time.deltaTime;

        if (JumpInput)
            JumpBufferTimer = Data.JumpBufferTime;
        else
            JumpBufferTimer -= Time.deltaTime;
    }

    public bool CanExecuteJump()
    {
        return CoyoteTimer > 0f && JumpBufferTimer > 0f;
    }

    public void ConsumeJump()
    {
        CoyoteTimer = 0f;
        JumpBufferTimer = 0f;
    }

    public bool IsTouchingWall()
    {
        Vector2 origin = _wallCheckPoint != null ? (Vector2)_wallCheckPoint.position : WallProbeOrigin();
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, 0.2f, _groundLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.isTrigger || hit == _collider)
                continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            return true;
        }

        return false;
    }

    public bool CanWallSlide()
    {
        if (Time.time < _wallRegrabTime)
            return false;
        if (IsGrounded() || !IsTouchingWall() || Mathf.Abs(InputX) < 0.1f)
            return false;
        if (RB != null && RB.linearVelocity.y > 0.1f)
            return false;

        return true;
    }

    public void SuppressWallGrab(float duration)
    {
        _wallRegrabTime = Time.time + duration;
    }

    public virtual void CheckIfShouldFlip(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f)
            return;

        Facing = Mathf.Sign(direction);
    }

    public void LockMovement(float duration)
    {
        _moveLockedUntil = Time.time + duration;
    }

    public bool TryDash()
    {
        if (!DashInput || IsDead || Data == null || !Data.CanDash || RB == null || DashState == null)
            return false;

        BaseState current = _stateMachine.CurrentState;
        bool canLeave =
            current == IdleState || current == WalkState || current == RunState ||
            current == JumpState || current == FallState || current == WallSlideState;
        if (!canLeave)
            return false;

        _stateMachine.ChangeState(DashState);
        return true;
    }

    private Vector2 WallProbeOrigin()
    {
        if (_collider != null)
        {
            Bounds bounds = _collider.bounds;
            return (Vector2)bounds.center + Vector2.right * WallProbeDirection() * (bounds.extents.x + 0.08f);
        }

        return RB != null ? RB.position + Vector2.right * WallProbeDirection() * 0.4f : (Vector2)transform.position;
    }

    private float WallProbeDirection()
    {
        if (Mathf.Abs(InputX) > 0.1f)
            return Mathf.Sign(InputX);

        return Mathf.Sign(Facing);
    }

    public PlayerState StateForCurrentMove()
    {
        if (Mathf.Abs(InputX) <= 0.1f)
            return IdleState;

        return SprintInput ? RunState : WalkState;
    }

    public void ApplyHorizontalMovement(float speedMultiplier)
    {
        if (_currentMovementData == null || RB == null || Time.time < _moveLockedUntil)
            return;

        float targetSpeed = InputX * _currentMovementData.BaseSpeed * speedMultiplier;
        float speedDifference = targetSpeed - RB.linearVelocity.x;
        float movementForce = speedDifference * _currentMovementData.Acceleration;
        RB.AddForce(Vector2.right * (movementForce * RB.mass));
    }

    public float ClimbLockedUntil { get; private set; }

    public bool CanGrabClimb()
    {
        return Time.time >= ClimbLockedUntil;
    }

    public void ReleaseClimb()
    {
        ClimbLockedUntil = Time.time + 0.5f;
    }

    public bool TryFindLedge(int direction, out float standX, out float surfaceY)
    {
        standX = 0f;
        surfaceY = 0f;
        if (direction == 0 || !TryGetClimbableCell(out Tilemap ladderMap, out Vector3Int ladderCell))
            return false;

        if (_tilemaps == null || _tilemaps.Length == 0)
            return false;

        float cellHeight = ladderMap.layoutGrid != null ? ladderMap.layoutGrid.cellSize.y : 1f;
        Collider2D body = GetComponent<Collider2D>();
        float feetY = body != null ? body.bounds.min.y : RB.position.y;
        float best = float.MaxValue;
        bool found = false;

        for (int rise = -1; rise <= 1; rise++)
        {
            Vector3Int cell = new Vector3Int(ladderCell.x + direction, ladderCell.y + rise, 0);
            if (!SolidCell(cell) || SolidCell(cell + Vector3Int.up))
                continue;

            Vector3 center = ladderMap.GetCellCenterWorld(cell);
            float top = center.y + cellHeight * 0.5f;
            float distance = Mathf.Abs(top - feetY);
            if (distance > cellHeight + 0.35f || distance >= best)
                continue;

            best = distance;
            standX = center.x;
            surfaceY = top;
            found = true;
        }

        return found;
    }

    private bool SolidCell(Vector3Int cell)
    {
        for (int i = 0; i < _tilemaps.Length; i++)
        {
            Tilemap map = _tilemaps[i];
            if (map == null || map.GetComponent<TilemapCollider2D>() == null)
                continue;
            if (map.GetTile(cell) == null || FleuffSandbox.IsClimbable(map, cell))
                continue;

            if (map.GetColliderType(cell) == Tile.ColliderType.None)
                continue;

            return true;
        }

        return false;
    }

    public bool IsOnClimbable()
    {
        return TryGetClimbableCell(out _, out _);
    }

    public void SetClimbPassage(bool climbing)
    {
        Collider2D body = GetComponent<Collider2D>();
        CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
        if (body == null || climbing == _climbPassage)
            return;

        _climbPassage = climbing;

        // Ladders have no colliders. Leaving the ground colliders on stops a downward climb from falling through the floor.
        if (climbing)
            return;

        for (int i = 0; i < _climbIgnored.Count; i++)
        {
            if (_climbIgnored[i] != null)
                Physics2D.IgnoreCollision(body, _climbIgnored[i], false);
        }

        _climbIgnored.Clear();
        if (capsule != null && _savedCapsuleSize.y > 0f)
            capsule.size = _savedCapsuleSize;
    }

    public void SnapToClimbable()
    {
        if (RB == null || !TryGetClimbableCell(out Tilemap map, out Vector3Int cell))
            return;

        Vector3 center = map.GetCellCenterWorld(cell);
        Collider2D body = GetComponent<Collider2D>();
        float bodyX = body != null ? body.bounds.center.x : RB.position.x;
        RB.position = new Vector2(RB.position.x + (center.x - bodyX), RB.position.y);
    }

    public bool TryGetClimbableCell(out Tilemap map, out Vector3Int cell)
    {
        map = null;
        cell = default;

        if (_tilemaps == null || _tilemaps.Length == 0)
            _tilemaps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);

        Vector3[] points =
        {
            transform.position,
            transform.position + Vector3.up * 0.6f,
            transform.position + Vector3.down * 0.85f
        };

        for (int i = 0; i < _tilemaps.Length; i++)
        {
            Tilemap candidateMap = _tilemaps[i];
            if (candidateMap == null)
                continue;

            for (int p = 0; p < points.Length; p++)
            {
                Vector3Int candidate = candidateMap.WorldToCell(points[p]);
                if (!FleuffSandbox.IsClimbable(candidateMap, candidate))
                    continue;

                map = candidateMap;
                cell = candidate;
                return true;
            }
        }

        return false;
    }

    public void ChangeMovementProfile(PlayerMovementData newProfile)
    {
        _currentMovementData = newProfile;
    }

    public void SetShopOpen(bool open)
    {
        ShopOpen = open;
        if (open)
            ClearShopInput();
    }
}
