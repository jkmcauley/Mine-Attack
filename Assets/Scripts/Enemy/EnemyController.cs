using UnityEngine;
using UnityEngine.Tilemaps;
using Project.Architecture;
using Project.Data;
using Project.Managers;

public class EnemyController : MonoBehaviour, IDamageable
{
    const float BurrowPause = 0.45f;
    const float GapStepTime = 0.35f;

    [Header("Configuration")]
    [SerializeField] private EnemyData _enemyData;

    [Header("AI")]
    [SerializeField] private float _detectRange = 5f;
    [SerializeField] private float _attackRange = 1.15f;
    [SerializeField] private float _attackCooldown = 1.25f;
    [SerializeField] private float _patrolDistance = 3f;
    [SerializeField] private float _homeLeash;
    [SerializeField] private float _verticalLeeway = 1.4f;

    [Header("Probes")]
    [SerializeField] private Transform _frontFoot;
    [SerializeField] private Transform _chest;
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private LayerMask _obstacleMask;
    [SerializeField] private float _wallProbeDistance = 0.22f;
    [SerializeField] private float _ledgeProbeDistance = 0.5f;
    [SerializeField] private float _openingDrop = 2f;

    public Rigidbody2D RB { get; private set; }
    public Animator Anim { get; private set; }

    public EnemyIdleState IdleState { get; private set; }
    public EnemyMoveState MoveState { get; private set; }
    public EnemyAttackState AttackState { get; private set; }
    public EnemyHurtState HurtState { get; private set; }
    public EnemyDeathState DeathState { get; private set; }

    public bool IsDead { get; private set; }
    public int CurrentHealth { get; private set; }
    public int FacingDirection { get; private set; } = 1;
    public bool IsBurrowing => Time.time < _burrowUntil;
    public bool SleepsUntilSeen => _enemyData != null && _enemyData.SleepUntilSeen;
    public bool IsGoblinMiner => _enemyData != null
        && (_enemyData.EnemyName == "Goblin Miner" || _enemyData.EnemyName == "Skeleton Miner");
    public bool IsSkeletonMiner => _enemyData != null && _enemyData.EnemyName == "Skeleton Miner";
    public bool IsGolem =>
        (Anim != null && Anim.runtimeAnimatorController != null
            && Anim.runtimeAnimatorController.name.IndexOf("Golem", System.StringComparison.OrdinalIgnoreCase) >= 0)
        || NameHasGolem(transform);

    private StateMachine _stateMachine;
    private Collider2D _collider;
    private SpriteRenderer _sprite;
    private PlayerController _player;
    private float _currentSpeed;
    private float _patrolAnchorX;
    private float _homeX;
    private float _nextAttackTime;
    private bool _committedPatrol;
    private Vector2 _footPoint;
    private Vector2 _chestPoint;
    private Vector2 _shinPoint;
    private readonly ContactPoint2D[] _contacts = new ContactPoint2D[8];
    private float _burrowUntil;
    private float _stepUntil;
    private float _recallAt;
    private Tilemap _digMap;
    private Vector3Int _digCell;
    private int _digHits;
    private SlimeAcid _acidShot;
    private bool _touchingPlayer;
    private AudioSource _wormMove;

    private void Awake()
    {
        RB = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        _sprite = GetComponentInChildren<SpriteRenderer>();
        Anim = GetComponentInChildren<Animator>();
        if (Anim != null)
        {
            Anim.speed = 1f;
            Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        if (_sprite != null && _sprite.flipX)
            FacingDirection = -1;

        if (_enemyData != null)
        {
            CurrentHealth = _enemyData.MaxHealth;
            _currentSpeed = _enemyData.MoveSpeed;
        }
        else
        {
            Debug.LogError($"No EnemyData assigned to {gameObject.name}!");
            CurrentHealth = 100;
            _currentSpeed = 3.5f;
        }

        MineableTiles.UseGroundLayer();
        EnsureMasks();
        ReleaseProbeColliders();
        IgnorePlayerBody();
        IgnoreChests();
        PrepareAcidShot();
        PrepareWormMove();

        _stateMachine = new StateMachine();
        IdleState = new EnemyIdleState(this, _stateMachine, "Idle");
        MoveState = new EnemyMoveState(this, _stateMachine, "Move");
        AttackState = new EnemyAttackState(this, _stateMachine, "Attack");
        HurtState = new EnemyHurtState(this, _stateMachine, "Hurt");
        DeathState = new EnemyDeathState(this, _stateMachine, "Death");
        _stateMachine.Initialize(IdleState);
    }

    private void OnEnable()
    {
        StopWormMove();
        _homeX = transform.position.x;
        _recallAt = Time.time + (_enemyData != null ? _enemyData.RecallAfter : 0f);
        if (_stateMachine == null)
            return;

        IsDead = false;
        _committedPatrol = false;
        _burrowUntil = 0f;
        _stepUntil = 0f;
        _digHits = 0;
        _nextAttackTime = 0f;
        _touchingPlayer = false;
        if (_enemyData != null)
            CurrentHealth = Project.Settings.LevelDifficulty.ScaleEnemyHealth(_enemyData.MaxHealth);

        if (_collider != null)
            _collider.enabled = true;

        if (RB != null)
        {
            RB.simulated = true;
            RB.linearVelocity = Vector2.zero;
        }

        _stateMachine.ChangeState(IdleState);
    }

    private void OnDisable()
    {
        StopWormMove();
    }

    private void Update()
    {
        if (GameManager.WaitingToStart)
            return;

        if (TryRecall())
            return;

        TouchSlime();
        UpdateWormMove();
        _stateMachine.LogicUpdate();
    }

    private void TouchSlime()
    {
        if (_acidShot == null || IsDead || _collider == null)
            return;

        PlayerController player = ResolvePlayer();
        Collider2D body = player != null ? player.GetComponent<Collider2D>() : null;
        bool touching = body != null && _collider.Distance(body).isOverlapped;
        if (touching && !_touchingPlayer && AudioManager.Instance != null)
            AudioManager.Instance.PlaySlime();

        _touchingPlayer = touching;
    }

    private bool TryRecall()
    {
        if (IsDead || _enemyData == null || _enemyData.RecallAfter <= 0f)
            return false;

        PlayerController player = ResolvePlayer();
        if (player != null && Vector2.Distance(player.transform.position, transform.position) <= _detectRange)
        {
            _recallAt = Time.time + _enemyData.RecallAfter;
            return false;
        }

        if (Time.time < _recallAt)
            return false;

        PooledObject pooled = GetComponent<PooledObject>();
        if (pooled == null || !pooled.IsSpawned)
            return false;

        pooled.ReturnToPool();
        return true;
    }

    private void FixedUpdate()
    {
        if (GameManager.WaitingToStart)
            return;

        _stateMachine.PhysicsUpdate();
    }

    public void TakeDamage(int damageAmount)
    {
        if (IsDead)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - damageAmount, 0);

        PlayerController attacker = ResolvePlayer();
        if (attacker != null && !BodyBlocked(attacker))
            FaceTarget();

        if (CurrentHealth <= 0)
            EnterDeath();
        else
            EnterHurt();
    }

    public void EnterHurt()
    {
        if (IsDead)
            return;

        _burrowUntil = 0f;
        _stepUntil = 0f;
        _stateMachine.ChangeState(HurtState);
    }

    public void EnterDeath()
    {
        if (IsDead)
            return;

        IsDead = true;
        StopWormMove();
        AwardContainedOre();
        _stateMachine.ChangeState(DeathState);
    }

    private void AwardContainedOre()
    {
        if (_enemyData == null || string.IsNullOrEmpty(_enemyData.ContainedOre))
            return;

        if (GameManager.Instance == null)
            return;

        int points = GameManager.PointsFor(_enemyData.ContainedOre);
        Vector3 at = _collider != null ? _collider.bounds.center : transform.position;
        GameManager.Instance.AddScore(points, at, _enemyData.ContainedOre);
    }

    public BaseStateEnemy StateAfterRecovery()
    {
        return HasTargetInDetectRange() ? MoveState : IdleState;
    }

    public bool HasTargetInDetectRange()
    {
        if (!TryGetSensedPlayer(out PlayerController player, out Vector2 delta))
            return false;

        if (_committedPatrol && !SleepsUntilSeen)
            return false;

        if (SleepsUntilSeen)
            return !LineToTargetBlocked(player);

        bool blocked = BodyBlocked(player);
        bool opening = OpeningToward(player, delta);
        bool canDig = _enemyData != null && (_enemyData.CanBurrow || _enemyData.DigToPlayer);
        return !blocked || opening || canDig;
    }

    public bool CanAttackTarget()
    {
        if (Time.time < _nextAttackTime || !FacingTarget())
            return false;

        PlayerController player = ResolvePlayer();
        if (player == null || BodyBlocked(player))
            return false;

        if (_acidShot != null)
        {
            Vector2 delta = player.transform.position - transform.position;
            return Mathf.Abs(delta.x) <= 12f && Mathf.Abs(delta.y) <= 4f;
        }

        return TargetInRange(_attackRange);
    }

    public void CommitAttackCooldown()
    {
        _nextAttackTime = Time.time + _attackCooldown;
    }

    public void FaceTarget()
    {
        PlayerController player = ResolvePlayer();
        if (player == null)
            return;

        float delta = player.transform.position.x - transform.position.x;
        if (Mathf.Abs(delta) > 0.05f)
            SetFacing(delta > 0f ? 1 : -1);
    }

    public void FlipFacing()
    {
        SetFacing(-FacingDirection);
    }

    public void BeginPatrolLeg()
    {
        _patrolAnchorX = transform.position.x;
    }

    public bool ReachedPatrolEnd()
    {
        return Mathf.Abs(transform.position.x - _patrolAnchorX) >= _patrolDistance;
    }

    public bool WallAhead()
    {
        if (PressedIntoWall(FacingDirection))
            return true;

        if (!OnFooting())
            return false;

        PlaceProbes(FacingDirection);
        return WallInDirection(FacingDirection);
    }

    public bool LedgeAhead()
    {
        if (!OnFooting())
            return false;

        PlaceProbes(FacingDirection);
        return !HitMask(_footPoint, Vector2.down, _ledgeProbeDistance, _groundMask);
    }

    public bool OpeningAhead()
    {
        return OpeningInDirection(FacingDirection);
    }

    public bool CanAdvance()
    {
        if (WallAhead() || PastHomeLeash())
            return false;

        if (!LedgeAhead())
            return true;

        return EntersOpenings && OpeningAhead() && OpeningLeadsToPlayer();
    }

    private bool PastHomeLeash()
    {
        if (_homeLeash <= 0f)
            return false;

        float nextX = transform.position.x + FacingDirection * 0.25f;
        return Mathf.Abs(nextX - _homeX) > _homeLeash;
    }

    public bool WaitingForGap()
    {
        return Time.time < _stepUntil;
    }

    public bool TryBurrow()
    {
        if (_enemyData == null || (!_enemyData.CanBurrow && !_enemyData.DigToPlayer))
            return false;

        if (Time.time < _burrowUntil)
            return true;

        if (!TrySelectBurrowCell(out Tilemap map, out Vector3Int cell))
            return false;

        if (map != _digMap || cell != _digCell)
        {
            MineableTiles.RestoreColor(_digMap, _digCell);
            MineableTiles.RestoreColor(_digMap, _digCell + Vector3Int.up);
            _digMap = map;
            _digCell = cell;
            _digHits = 0;
        }

        _digHits++;
        _burrowUntil = Time.time + BurrowPause;
        int hitsNeeded = Mathf.Max(1, _enemyData.BurrowHits);
        float worn = _digHits / (float)hitsNeeded;
        if (_digHits >= hitsNeeded)
        {
            bool dropThrough = DigsOneCell(map, cell);
            MineableTiles.Clear(map, cell);
            if (!dropThrough)
                MineableTiles.Clear(map, cell + Vector3Int.up);
            if (_enemyData.DigToPlayer)
            {
                DrainBrokenFloor(map, cell);
                if (!dropThrough)
                    DrainBrokenFloor(map, cell + Vector3Int.up);
            }
            _digHits = 0;
            _digMap = null;
            if (dropThrough)
            {
                _burrowUntil = Time.time + 0.12f;
                _stepUntil = Time.time + 0.05f;
                DropIntoHole(map, cell);
            }
            else
            {
                _stepUntil = Time.time + GapStepTime;
            }

            return true;
        }

        MineableTiles.Wear(map, cell, worn);
        if (!DigsOneCell(map, cell))
            MineableTiles.Wear(map, cell + Vector3Int.up, worn);
        return true;
    }

    public void PatrolAway()
    {
        _committedPatrol = true;
        _burrowUntil = 0f;
        _stepUntil = 0f;
        MineableTiles.RestoreColor(_digMap, _digCell);
        MineableTiles.RestoreColor(_digMap, _digCell + Vector3Int.up);
        _digHits = 0;
        _digMap = null;
        FlipFacing();
        BeginPatrolLeg();
    }

    public void ReleasePatrolCommitment()
    {
        _committedPatrol = false;
    }

    public void ApplyHorizontalMovement()
    {
        float speed = _currentSpeed * FacingDirection;
        if (RB != null)
        {
            RB.linearVelocity = new Vector2(speed, RB.linearVelocity.y);
            return;
        }

        transform.position += Vector3.right * (speed * Time.fixedDeltaTime);
    }

    public void StopHorizontal()
    {
        if (RB == null)
            return;

        RB.linearVelocity = new Vector2(0f, RB.linearVelocity.y);
    }

    public void ApplyHurtKnockback()
    {
        if (RB == null)
            return;

        float away = -FacingDirection;
        PlayerController player = ResolvePlayer();
        if (player != null)
        {
            float delta = transform.position.x - player.transform.position.x;
            if (Mathf.Abs(delta) > 0.05f)
                away = Mathf.Sign(delta);
        }

        RB.linearVelocity = new Vector2(away * 3.5f, RB.linearVelocity.y);
    }

    public void DealAttackDamage()
    {
        if (_acidShot != null)
        {
            FireAcid();
            return;
        }

        if (_enemyData == null)
            return;

        if (!TargetInRange(_attackRange))
            return;

        PlayerController sensed = ResolvePlayer();
        if (sensed == null || BodyBlocked(sensed))
            return;

        if (PlayerCollector.IsPowered)
        {
            TakeDamage(999);
            return;
        }

        PlayerHealth player = sensed.GetComponentInParent<PlayerHealth>();
        if (player != null)
            player.TakeDamage(_enemyData.AttackDamage);
    }

    public void DisableCombatBody()
    {
        StopHorizontal();
        if (_collider != null)
            _collider.enabled = false;

        if (RB != null)
        {
            RB.linearVelocity = Vector2.zero;
            RB.simulated = false;
        }
    }

    private void PrepareWormMove()
    {
        if (_enemyData == null || !_enemyData.DigToPlayer)
            return;

        _wormMove = gameObject.AddComponent<AudioSource>();
        _wormMove.playOnAwake = false;
        _wormMove.loop = true;
        _wormMove.spatialBlend = 0f;
    }

    private void UpdateWormMove()
    {
        if (_wormMove == null)
            return;

        if (!IsDead && HasTargetInDetectRange() && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWormMove(_wormMove);
            return;
        }

        StopWormMove();
    }

    private void StopWormMove()
    {
        if (_wormMove != null && _wormMove.isPlaying)
            _wormMove.Stop();
    }

    public bool DigsToPlayer()
    {
        if (_enemyData == null || !_enemyData.DigToPlayer || _collider == null)
            return false;

        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        float dy = player.transform.position.y - _collider.bounds.center.y;
        return Mathf.Abs(dy) > 0.75f;
    }

    private void DrainBrokenFloor(Tilemap map, Vector3Int cell)
    {
        PlayerController player = ResolvePlayer();
        if (player == null)
            return;

        WaterPoolDrain.TryStart(player, map, cell);
    }

    private void DropIntoHole(Tilemap map, Vector3Int cell)
    {
        if (map == null || _collider == null)
            return;

        Vector3 center = map.GetCellCenterWorld(cell);
        float cellBottom = center.y - map.cellSize.y * 0.5f;
        float feetLift = transform.position.y - _collider.bounds.min.y;
        Vector2 target = new Vector2(center.x, cellBottom + feetLift + 0.04f);
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        if (RB != null)
        {
            RB.position = target;
            RB.linearVelocity = Vector2.zero;
        }

        Physics2D.SyncTransforms();
    }

    private bool EntersOpenings => _enemyData == null || _enemyData.CanEnterOpenings;

    private bool DigsOneCell(Tilemap map, Vector3Int cell)
    {
        if (_enemyData == null || !_enemyData.DigToPlayer || map == null || _collider == null)
            return false;

        return map.GetCellCenterWorld(cell).y < _collider.bounds.min.y - 0.05f;
    }

    private bool OpeningLeadsToPlayer()
    {
        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        Vector2 delta = player.transform.position - transform.position;
        bool facingPlayer = Mathf.Abs(delta.x) <= 0.05f || Mathf.Sign(delta.x) == FacingDirection;
        bool playerNotAbove = delta.y <= 0.35f;
        return facingPlayer && playerNotAbove;
    }

    public bool IsGrounded()
    {
        return OnFooting();
    }

    private bool OnFooting()
    {
        Vector2 origin;
        if (_collider != null)
        {
            Bounds bounds = _collider.bounds;
            origin = new Vector2(bounds.center.x, bounds.min.y + 0.12f);
        }
        else
        {
            origin = (Vector2)transform.position + Vector2.down * 0.45f;
        }

        return HitMask(origin, Vector2.down, _ledgeProbeDistance, _groundMask);
    }

    private bool OpeningInDirection(int direction)
    {
        PlaceProbes(direction);
        if (WallInDirection(direction))
            return false;

        if (HitMask(_footPoint, Vector2.down, _ledgeProbeDistance, _groundMask))
            return false;

        return HitMask(_footPoint, Vector2.down, _openingDrop, _groundMask);
    }

    private bool OpeningToward(PlayerController player, Vector2 delta)
    {
        if (Mathf.Abs(delta.x) <= 0.35f && delta.y < -0.2f)
            return OpeningInDirection(1) || OpeningInDirection(-1);

        int direction = delta.x >= 0f ? 1 : -1;
        return OpeningInDirection(direction);
    }

    private bool TryGetSensedPlayer(out PlayerController player, out Vector2 delta)
    {
        player = ResolvePlayer();
        delta = Vector2.zero;
        if (player == null)
            return false;

        delta = player.transform.position - transform.position;
        float reach = SleepsUntilSeen ? Mathf.Max(_detectRange, 9f) : _detectRange;
        if (Mathf.Abs(delta.x) > reach)
            return false;

        float yLimit = delta.y < 0f ? Mathf.Max(_verticalLeeway, _openingDrop + 0.25f) : _verticalLeeway;
        if (_enemyData != null && _enemyData.DigToPlayer)
            yLimit = Mathf.Max(yLimit, 6f);
        if (SleepsUntilSeen)
            yLimit = Mathf.Max(yLimit, 8f);
        return Mathf.Abs(delta.y) <= yLimit;
    }

    private bool TargetInRange(float range)
    {
        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        if (BodyGap(player, out float gapX, out float gapY))
            return gapX <= 0.4f && gapY <= 0.8f;

        Vector2 delta = player.transform.position - transform.position;
        if (Mathf.Abs(delta.y) > Mathf.Max(_verticalLeeway, 2.4f))
            return false;

        return Mathf.Abs(delta.x) <= range;
    }

    private bool BodyGap(PlayerController player, out float gapX, out float gapY)
    {
        gapX = 0f;
        gapY = 0f;
        if (!TryCombinedBounds(GetComponents<Collider2D>(), out Bounds mine))
            return false;
        if (!TryCombinedBounds(player.GetComponentsInChildren<Collider2D>(), out Bounds theirs))
            return false;

        gapX = mine.min.x > theirs.max.x ? mine.min.x - theirs.max.x
            : theirs.min.x > mine.max.x ? theirs.min.x - mine.max.x
            : 0f;
        gapY = mine.min.y > theirs.max.y ? mine.min.y - theirs.max.y
            : theirs.min.y > mine.max.y ? theirs.min.y - mine.max.y
            : 0f;
        return true;
    }

    private static bool TryCombinedBounds(Collider2D[] cols, out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        for (int i = 0; i < cols.Length; i++)
        {
            Collider2D col = cols[i];
            if (col == null || !col.enabled || col.isTrigger)
                continue;

            if (!any)
            {
                bounds = col.bounds;
                any = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        return any;
    }

    private bool FacingTarget()
    {
        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        float delta = player.transform.position.x - transform.position.x;
        if (Mathf.Abs(delta) <= 0.05f)
            return true;

        return (delta > 0f ? 1 : -1) == FacingDirection;
    }

    private bool OpenAbove(float x, float headY)
    {
        return !HitMask(new Vector2(x, headY + 0.05f), Vector2.up, 1.05f, _obstacleMask);
    }

    public bool TryClimbOut()
    {
        if (!SleepsUntilSeen || _collider == null)
            return false;

        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        Bounds bounds = _collider.bounds;
        float above = player.transform.position.y - bounds.max.y;
        if (above < 0.75f)
            return false;

        if (Time.time < _stepUntil)
            return OpenAbove(bounds.center.x, bounds.max.y);

        float side = player.transform.position.x - bounds.center.x;
        float step = Mathf.Abs(side) < 0.35f ? 0f : Mathf.Sign(side) * 0.45f;
        float climbX = bounds.center.x;
        if (OpenAbove(bounds.center.x + step, bounds.max.y))
            climbX = bounds.center.x + step;
        else if (!OpenAbove(bounds.center.x, bounds.max.y))
            return false;

        float feetLift = transform.position.y - bounds.min.y;
        Vector2 target = new Vector2(climbX, bounds.min.y + 1f + feetLift);
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        if (RB != null)
        {
            RB.position = target;
            RB.linearVelocity = Vector2.zero;
        }

        Physics2D.SyncTransforms();
        _stepUntil = Time.time + 0.2f;
        return true;
    }

    private bool LineToTargetBlocked(PlayerController player)
    {
        if (_collider == null)
            return BodyBlocked(player);

        Bounds body = _collider.bounds;
        Vector2 aim = player.transform.position;
        Collider2D playerBody = player.GetComponent<Collider2D>();
        if (playerBody != null)
            aim.y = Mathf.Lerp(playerBody.bounds.min.y, playerBody.bounds.max.y, 0.6f);

        Vector2 hip = new Vector2(body.center.x, body.min.y + 0.35f);
        Vector2 chest = new Vector2(body.center.x, Mathf.Lerp(body.min.y, body.max.y, 0.65f));
        Vector2 head = new Vector2(body.center.x, body.max.y - 0.08f);
        return RayHitsSolid(hip, aim) && RayHitsSolid(chest, aim) && RayHitsSolid(head, aim);
    }

    private bool RayHitsSolid(Vector2 origin, Vector2 target)
    {
        Vector2 delta = target - origin;
        float distance = delta.magnitude - 0.35f;
        if (distance <= 0.05f)
            return false;

        return HitMask(origin, delta.normalized, distance, _obstacleMask);
    }

    private bool BodyBlocked(PlayerController player)
    {
        Vector2 origin;
        Bounds body = default;
        if (_collider != null)
        {
            body = _collider.bounds;
            origin = new Vector2(body.center.x, Mathf.Lerp(body.min.y, body.max.y, 0.65f));
        }
        else
        {
            origin = transform.position;
        }

        float distance = Mathf.Abs(player.transform.position.x - origin.x);
        if (distance <= 0.05f)
            return false;

        float direction = player.transform.position.x >= origin.x ? 1f : -1f;
        Vector2 aim = Vector2.right * direction;
        if (_collider == null)
            return HitMask(origin, aim, distance, _obstacleMask);

        Vector2 hip = new Vector2(origin.x, body.min.y + 0.35f);
        Vector2 head = new Vector2(origin.x, body.max.y - 0.08f);
        bool hipBlocked = HitMask(hip, aim, distance, _obstacleMask);
        bool chestBlocked = HitMask(origin, aim, distance, _obstacleMask);
        bool headBlocked = HitMask(head, aim, distance, _obstacleMask);
        return hipBlocked && chestBlocked && headBlocked;
    }

    private bool TrySelectBurrowCell(out Tilemap map, out Vector3Int cell)
    {
        map = null;
        cell = default;
        if (_enemyData != null && _enemyData.DigToPlayer && TryPlayerBurrowCell(out map, out cell))
            return true;

        if (_enemyData == null || !_enemyData.CanBurrow)
            return false;

        PlaceProbes(FacingDirection);

        if (_collider != null)
        {
            Bounds bounds = _collider.bounds;
            float front = bounds.center.x + FacingDirection * (bounds.extents.x + 0.12f);
            if (MineableTiles.TryAt(new Vector2(front, bounds.min.y + 0.15f), out map, out cell))
                return true;

            if (MineableTiles.TryAt(new Vector2(front, bounds.center.y), out map, out cell))
                return true;
        }

        Vector2 wallPoint = _chestPoint + Vector2.right * FacingDirection * (_wallProbeDistance * 0.5f);
        if (MineableTiles.TryAt(wallPoint, out map, out cell))
            return true;

        Vector2 aheadFoot = _footPoint + Vector2.right * FacingDirection * 0.15f;
        return MineableTiles.TryAt(aheadFoot, out map, out cell);
    }

    private bool TryPlayerBurrowCell(out Tilemap map, out Vector3Int cell)
    {
        map = null;
        cell = default;
        if (!OnFooting() || _collider == null)
            return false;

        PlayerController player = ResolvePlayer();
        if (player == null)
            return false;

        Bounds bounds = _collider.bounds;
        Vector2 playerPos = player.transform.position;
        if (playerPos.y < bounds.min.y - 0.75f)
        {
            Vector2 under = new Vector2(bounds.center.x, bounds.min.y);
            for (float drop = 0.15f; drop <= 1.25f; drop += 0.35f)
            {
                if (SolidMineable(under + Vector2.down * drop, out map, out cell))
                    return true;
            }
        }

        if (playerPos.y > bounds.max.y + 0.4f)
        {
            Vector2 above = new Vector2(bounds.center.x, bounds.max.y);
            for (float rise = 0.15f; rise <= 1.25f; rise += 0.35f)
            {
                if (SolidMineable(above + Vector2.up * rise, out map, out cell))
                    return true;
            }
        }

        float dx = playerPos.x - bounds.center.x;
        if (Mathf.Abs(dx) < 0.2f)
            return false;

        float dir = Mathf.Sign(dx);
        Vector2 front = new Vector2(bounds.center.x + dir * (bounds.extents.x + 0.25f), bounds.min.y + 0.2f);
        return SolidMineable(front, out map, out cell);
    }

    private static bool SolidMineable(Vector2 world, out Tilemap map, out Vector3Int cell)
    {
        if (!MineableTiles.TryAt(world, out map, out cell))
            return false;

        if (map.GetColliderType(cell) == Tile.ColliderType.None)
        {
            map = null;
            cell = default;
            return false;
        }

        return true;
    }

    private PlayerController ResolvePlayer()
    {
        if (_player == null || !_player.isActiveAndEnabled)
            _player = Object.FindAnyObjectByType<PlayerController>();

        return _player;
    }

    private void SetFacing(int direction)
    {
        int facing = direction >= 0 ? 1 : -1;
        if (facing == FacingDirection)
            return;

        FacingDirection = facing;
        if (_sprite != null)
            _sprite.flipX = FacingDirection < 0;

        PlaceAcidMouth();
    }

    private void PlaceAcidMouth()
    {
        if (_acidShot == null)
            return;

        Vector3 local = _acidShot.transform.localPosition;
        float reach = Mathf.Abs(local.x);
        if (reach < 0.05f)
            reach = 0.7f;
        local.x = reach * FacingDirection;
        _acidShot.transform.localPosition = local;
    }

    private void PrepareAcidShot()
    {
        Transform child = transform.Find("SlimeAcid");
        if (child == null)
            return;

        _acidShot = child.GetComponent<SlimeAcid>();
        if (_acidShot == null)
            _acidShot = child.gameObject.AddComponent<SlimeAcid>();

        if (child.GetComponent<Rigidbody2D>() == null)
            child.gameObject.AddComponent<Rigidbody2D>();
        if (child.GetComponent<Collider2D>() == null)
        {
            CircleCollider2D circle = child.gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.28f;
            circle.isTrigger = true;
            circle.enabled = false;
        }

        Rigidbody2D body = child.GetComponent<Rigidbody2D>();
        if (body != null)
            body.simulated = false;

        child.gameObject.SetActive(true);
        PlaceAcidMouth();
    }

    private void FireAcid()
    {
        if (_acidShot == null)
            return;

        Vector3 local = _acidShot.transform.localPosition;
        if (Mathf.Abs(local.x) < 0.05f)
            local.x = 0.7f;
        local.x = Mathf.Abs(local.x) * FacingDirection;
        Vector3 spawn = transform.TransformPoint(local);
        if (_collider != null)
            spawn.y = _collider.bounds.min.y + 0.35f;

        SlimeAcid shot = Instantiate(_acidShot, spawn, Quaternion.identity);
        shot.gameObject.SetActive(true);
        int damage = _enemyData != null ? _enemyData.AttackDamage : 12;
        shot.Launch(FacingDirection, damage, _collider);
    }

    private void EnsureMasks()
    {
        int ground = LayerMask.NameToLayer("Ground");
        if (_groundMask.value == 0)
            _groundMask = ground >= 0 ? 1 << ground : Physics2D.DefaultRaycastLayers;

        if (_obstacleMask.value == 0)
            _obstacleMask = _groundMask;
    }

    private void ReleaseProbeColliders()
    {
        ReleaseProbe(_frontFoot);
        ReleaseProbe(_chest);
        ReleaseProbe(transform.Find("FrontFootProbe"));
        ReleaseProbe(transform.Find("ChestProbe"));
    }

    private bool PressedIntoWall(int direction)
    {
        if (RB == null)
            return false;

        int count = RB.GetContacts(_contacts);
        int dir = direction >= 0 ? 1 : -1;
        for (int i = 0; i < count; i++)
        {
            if (!BlocksMovement(_contacts[i].collider))
                continue;

            float push = _contacts[i].normal.x;
            if (dir > 0 && push < -0.35f)
                return true;
            if (dir < 0 && push > 0.35f)
                return true;
        }

        return false;
    }

    private bool WallInDirection(int direction)
    {
        int dir = direction >= 0 ? 1 : -1;
        float reach = BodyReach();
        LayerMask mask = WallMask();
        Vector2 aim = Vector2.right * dir;
        return HitMask(_chestPoint, aim, reach, mask) || HitMask(_shinPoint, aim, reach, mask);
    }

    private float BodyReach()
    {
        float half = _collider != null ? _collider.bounds.extents.x : 0.4f;
        return half + Mathf.Max(0.2f, _wallProbeDistance);
    }

    private LayerMask WallMask()
    {
        return _obstacleMask.value | 1;
    }

    private static bool BlocksMovement(Collider2D col)
    {
        if (col == null || col.isTrigger)
            return false;
        if (col.GetComponentInParent<PlayerController>() != null)
            return false;
        if (col.GetComponentInParent<ChestMimic>() != null)
            return false;
        if (col.GetComponentInParent<EnemyController>() != null)
            return false;
        if (col.GetComponentInParent<BatController>() != null)
            return false;

        return true;
    }

    private void IgnoreChests()
    {
        if (_collider == null)
            return;

        ChestMimic[] chests = Object.FindObjectsByType<ChestMimic>(FindObjectsSortMode.None);
        Collider2D[] mine = GetComponents<Collider2D>();
        for (int i = 0; i < chests.Length; i++)
        {
            if (chests[i] == null)
                continue;

            IgnoreBetween(mine, chests[i].GetComponents<Collider2D>());
        }
    }

    private void IgnorePlayerBody()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        IgnoreBetween(GetComponents<Collider2D>(), player.GetComponentsInChildren<Collider2D>());
    }

    private static void IgnoreBetween(Collider2D[] a, Collider2D[] b)
    {
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] == null || a[i].isTrigger)
                continue;

            for (int j = 0; j < b.Length; j++)
            {
                if (b[j] != null && !b[j].isTrigger)
                    Physics2D.IgnoreCollision(a[i], b[j], true);
            }
        }
    }

    private static void ReleaseProbe(Transform probe)
    {
        if (probe == null)
            return;

        BoxCollider2D[] boxes = probe.GetComponents<BoxCollider2D>();
        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] != null)
                Destroy(boxes[i]);
        }
    }

    private void PlaceProbes(int direction)
    {
        int dir = direction >= 0 ? 1 : -1;
        Vector2 center;
        Vector2 extents;
        float feetY;
        if (_collider != null)
        {
            Bounds bounds = _collider.bounds;
            center = bounds.center;
            extents = bounds.extents;
            feetY = bounds.min.y + 0.05f;
        }
        else
        {
            center = transform.position;
            extents = new Vector2(0.4f, 0.5f);
            feetY = center.y - extents.y;
        }

        float top = center.y + extents.y;
        _footPoint = new Vector2(center.x + dir * Mathf.Max(0.02f, extents.x - 0.06f), feetY);
        _shinPoint = new Vector2(center.x, Mathf.Lerp(feetY, top, 0.28f));
        _chestPoint = new Vector2(center.x, Mathf.Lerp(feetY, top, 0.62f));
    }

    private bool HitMask(Vector2 origin, Vector2 direction, float distance, LayerMask mask)
    {
        if (distance <= 0f)
            return false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, distance, mask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (!BlocksMovement(col))
                continue;

            return true;
        }

        return false;
    }

    static bool NameHasGolem(Transform node)
    {
        while (node != null)
        {
            if (node.name.IndexOf("Golem", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            node = node.parent;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (_collider == null)
            _collider = GetComponent<Collider2D>();

        int dir = FacingDirection >= 0 ? 1 : -1;
        Vector2 center = _collider != null ? (Vector2)_collider.bounds.center : (Vector2)transform.position;
        Vector2 extents = _collider != null ? (Vector2)_collider.bounds.extents : new Vector2(0.4f, 0.5f);
        float feetY = _collider != null ? _collider.bounds.min.y + 0.05f : center.y - extents.y;
        float top = center.y + extents.y;
        float reach = extents.x + Mathf.Max(0.2f, _wallProbeDistance);
        Vector3 foot = new Vector3(center.x + dir * Mathf.Max(0.02f, extents.x - 0.06f), feetY, 0f);
        Vector3 shin = new Vector3(center.x, Mathf.Lerp(feetY, top, 0.28f), 0f);
        Vector3 chest = new Vector3(center.x, Mathf.Lerp(feetY, top, 0.62f), 0f);

        Gizmos.color = new Color(1f, 0.85f, 0.2f);
        Gizmos.DrawLine(chest, chest + Vector3.right * dir * reach);
        Gizmos.DrawLine(shin, shin + Vector3.right * dir * reach);
        Gizmos.color = new Color(0.3f, 0.85f, 1f);
        Gizmos.DrawLine(foot, foot + Vector3.down * _ledgeProbeDistance);
        Gizmos.color = new Color(0.4f, 0.9f, 0.45f);
        Gizmos.DrawLine(foot, foot + Vector3.down * _openingDrop);
    }
}
