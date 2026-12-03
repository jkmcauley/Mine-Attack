using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Project.Architecture;
using Project.Managers;

/// <summary>
/// Surface flyer. Does not use the ground walk or burrow states.
/// </summary>
public class BatController : MonoBehaviour, IDamageable
{
    [SerializeField] private float _speed = 3.5f;
    [SerializeField] private int _maxHealth = 20;
    [SerializeField] private float _attackRange = 1.15f;
    [SerializeField] private int _attackDamage = 10;
    [SerializeField] private float _attackCooldown = 1.2f;
    [SerializeField] private float _deathDelay = 1.25f;

    private int _health;
    private bool _dead;
    private float _nextAttack;
    private float _dieAt;
    private float _fallVelocity;
    private bool _landed;
    private bool _chirping;
    private const int DrawOrder = 8;
    private const float ChirpNear = 8f;
    private const float ChirpFar = 10f;

    private SpriteRenderer _sprite;
    private Animator _anim;
    private Collider2D _collider;
    private Rigidbody2D _body;
    private AudioSource _chirp;
    private PlayerController _player;
    private Tilemap[] _maps;
    private float _nextMapRefresh;
    private readonly List<Vector3Int> _frontier = new List<Vector3Int>(256);
    private readonly Dictionary<Vector3Int, Vector3Int> _cameFrom = new Dictionary<Vector3Int, Vector3Int>(256);
    private readonly Dictionary<Vector3Int, int> _steps = new Dictionary<Vector3Int, int>(256);

    private void Awake()
    {
        _sprite = GetComponentInChildren<SpriteRenderer>();
        _anim = GetComponentInChildren<Animator>();
        _collider = GetComponent<Collider2D>();
        _body = GetComponent<Rigidbody2D>();
        if (_sprite != null)
            _sprite.sortingOrder = DrawOrder;

        _chirp = gameObject.AddComponent<AudioSource>();
        _chirp.playOnAwake = false;
        _chirp.loop = true;
        _chirp.spatialBlend = 0f;
        Hover();
    }

    private void OnEnable()
    {
        _dead = false;
        _health = Project.Settings.LevelDifficulty.ScaleEnemyHealth(_maxHealth);
        _nextAttack = 0f;
        _dieAt = 0f;
        _fallVelocity = 0f;
        _landed = false;
        _chirping = false;
        if (_chirp != null)
        {
            _chirp.pitch = Random.Range(0.94f, 1.06f);
            _chirp.Stop();
        }
        Hover();

        if (_anim != null)
            _anim.Play("Move", 0, 0f);
    }

    private void OnDisable()
    {
        StopChirp();
    }

    private void Update()
    {
        if (GameManager.WaitingToStart)
            return;

        if (_dead)
        {
            StopChirp();
            StepFall();
            if (_landed && Time.time >= _dieAt)
                FinishDeath();
            return;
        }

        if (_player == null || !_player.isActiveAndEnabled)
            _player = Object.FindAnyObjectByType<PlayerController>();

        if (_player == null)
        {
            StopChirp();
            return;
        }

        Vector2 playerPos = _player.transform.position;
        Vector2 toPlayer = playerPos - (Vector2)transform.position;
        Vector2 waypoint = NextOpenPoint(transform.position, playerPos);
        float gap = toPlayer.magnitude;
        if (gap > 0.7f && gap < 1.8f && LineIsOpen(transform.position, playerPos))
            waypoint = playerPos;

        Vector2 toWay = waypoint - (Vector2)transform.position;
        if (gap > 0.7f && toWay.sqrMagnitude > 0.0001f)
        {
            float step = _speed * Time.deltaTime;
            transform.position += (Vector3)(toWay.sqrMagnitude <= step * step ? toWay : toWay.normalized * step);
        }

        if (_sprite != null && Mathf.Abs(toPlayer.x) > 0.05f)
            _sprite.flipX = toPlayer.x < 0f;

        UpdateChirp(gap);

        if (toPlayer.magnitude > _attackRange || Time.time < _nextAttack || !LineIsOpen(transform.position, playerPos))
            return;

        _nextAttack = Time.time + _attackCooldown;
        if (PlayerCollector.IsPowered)
        {
            TakeDamage(999);
            return;
        }

        PlayerHealth health = _player.GetComponent<PlayerHealth>();
        if (health != null)
            health.TakeDamage(_attackDamage);
    }

    private void UpdateChirp(float gap)
    {
        if (_chirp == null || AudioManager.Instance == null)
            return;

        bool near = _chirping ? gap <= ChirpFar : gap <= ChirpNear;
        if (!near)
        {
            StopChirp();
            return;
        }

        AudioManager.Instance.PlayBatChirp(_chirp);
        float closeness = 1f - Mathf.Clamp01(gap / ChirpFar);
        _chirp.volume = Mathf.Lerp(0.22f, 0.55f, closeness);
        _chirping = true;
    }

    private void StopChirp()
    {
        _chirping = false;
        if (_chirp != null && _chirp.isPlaying)
            _chirp.Stop();
    }

    public void TakeDamage(int damageAmount)
    {
        if (_dead)
            return;

        _health -= damageAmount;
        if (_health > 0)
        {
            if (_anim != null)
                _anim.Play("Hurt", 0, 0f);
            return;
        }

        _dead = true;
        _dieAt = Time.time + _deathDelay;
        Fall();

        if (_anim != null)
        {
            _anim.Play("Death", 0, 0f);
            _anim.Update(0f);
        }
    }

    private Vector2 NextOpenPoint(Vector2 from, Vector2 target)
    {
        RefreshMaps();
        Tilemap grid = Grid();
        if (grid == null)
            return target;

        Vector3Int start = grid.WorldToCell(from);
        Vector3Int goal = grid.WorldToCell(target);
        if (start == goal)
            return Blocks(start) ? from : target;

        if (!TryNextCell(start, goal, out Vector3Int next) || Blocks(next))
            return from;

        return grid.GetCellCenterWorld(next);
    }

    private bool TryNextCell(Vector3Int start, Vector3Int goal, out Vector3Int next)
    {
        next = start;
        _frontier.Clear();
        _cameFrom.Clear();
        _steps.Clear();
        Seed(goal);
        Seed(goal + Vector3Int.left);
        Seed(goal + Vector3Int.right);
        Seed(goal + Vector3Int.up);
        Seed(goal + Vector3Int.down);

        for (int n = 0; n < 800 && _frontier.Count > 0; n++)
        {
            int pick = 0;
            int best = Rank(_frontier[0], start);
            for (int i = 1; i < _frontier.Count; i++)
            {
                int rank = Rank(_frontier[i], start);
                if (rank < best)
                {
                    best = rank;
                    pick = i;
                }
            }

            Vector3Int cell = _frontier[pick];
            _frontier.RemoveAt(pick);
            if (cell == start)
            {
                if (_cameFrom[start] == start)
                    return false;

                next = _cameFrom[start];
                return next != start;
            }

            Link(cell, cell + Vector3Int.left);
            Link(cell, cell + Vector3Int.right);
            Link(cell, cell + Vector3Int.up);
            Link(cell, cell + Vector3Int.down);
        }

        return false;
    }

    private void Seed(Vector3Int cell)
    {
        if (_cameFrom.ContainsKey(cell) || Blocks(cell))
            return;

        _cameFrom[cell] = cell;
        _steps[cell] = 0;
        _frontier.Add(cell);
    }

    private void Link(Vector3Int from, Vector3Int to)
    {
        if (Blocks(to))
            return;

        int steps = _steps[from] + 1;
        if (_steps.TryGetValue(to, out int known) && known <= steps)
            return;

        _steps[to] = steps;
        _cameFrom[to] = from;
        if (!_frontier.Contains(to))
            _frontier.Add(to);
    }

    private int Rank(Vector3Int cell, Vector3Int bat)
    {
        _steps.TryGetValue(cell, out int steps);
        return steps + Mathf.Abs(cell.x - bat.x) + Mathf.Abs(cell.y - bat.y);
    }

    private bool LineIsOpen(Vector2 from, Vector2 to)
    {
        RefreshMaps();
        float distance = Vector2.Distance(from, to);
        int samples = Mathf.Max(1, Mathf.CeilToInt(distance / 0.45f));
        for (int i = 1; i < samples; i++)
        {
            if (Blocks(Vector2.Lerp(from, to, i / (float)samples)))
                return false;
        }

        return true;
    }

    private bool Blocks(Vector2 world)
    {
        Tilemap grid = Grid();
        return grid != null && Blocks(grid.WorldToCell(world));
    }

    private bool Blocks(Vector3Int cell)
    {
        if (_maps == null)
            return false;

        for (int i = 0; i < _maps.Length; i++)
        {
            Tilemap map = _maps[i];
            if (map == null || map.GetComponent<TilemapCollider2D>() == null)
                continue;
            if (map.HasTile(cell) && map.GetColliderType(cell) != Tile.ColliderType.None)
                return true;
        }

        return false;
    }

    private Tilemap Grid()
    {
        if (_maps == null)
            return null;

        for (int i = 0; i < _maps.Length; i++)
        {
            if (_maps[i] != null)
                return _maps[i];
        }

        return null;
    }

    private void RefreshMaps()
    {
        if (_maps != null && Time.time < _nextMapRefresh)
            return;

        _maps = Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None);
        _nextMapRefresh = Time.time + 0.5f;
    }

    private void Hover()
    {
        if (_collider != null)
        {
            _collider.enabled = true;
            _collider.isTrigger = true;
        }

        if (_body == null)
            return;

        _body.linearVelocity = Vector2.zero;
        _body.angularVelocity = 0f;
        _body.gravityScale = 0f;
        _body.bodyType = RigidbodyType2D.Kinematic;
    }

    private void Fall()
    {
        _fallVelocity = 0f;
        _landed = false;

        if (_collider != null)
        {
            _collider.enabled = true;
            _collider.isTrigger = true;
        }

        if (_body == null)
            return;

        // Stay kinematic. A solid body overlapping the tiles gets thrown out of view.
        _body.linearVelocity = Vector2.zero;
        _body.angularVelocity = 0f;
        _body.bodyType = RigidbodyType2D.Kinematic;
        _body.gravityScale = 1f;
    }

    private void StepFall()
    {
        if (_landed)
            return;

        float gravity = _body != null ? _body.gravityScale : 1f;
        _fallVelocity += Physics2D.gravity.y * gravity * Time.deltaTime;

        float drop = _fallVelocity * Time.deltaTime;
        if (TryGround(drop, out float surfaceY))
        {
            float feet = _collider != null ? _collider.bounds.min.y : transform.position.y;
            transform.position += Vector3.up * (surfaceY - feet + 0.02f);
            _fallVelocity = 0f;
            _landed = true;
            if (Time.time + 0.45f > _dieAt)
                _dieAt = Time.time + 0.45f;
            return;
        }

        transform.position += new Vector3(0f, drop, 0f);
    }

    private bool TryGround(float drop, out float surfaceY)
    {
        surfaceY = 0f;
        Vector2 origin = _collider != null ? (Vector2)_collider.bounds.center : (Vector2)transform.position;
        float reach = (_collider != null ? _collider.bounds.extents.y : 0.4f) + Mathf.Abs(drop) + 0.08f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, reach);
        float best = float.MinValue;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;
            if (hit == null || hit.isTrigger || hit == _collider || hit.transform == transform)
                continue;

            if (hits[i].point.y > best)
            {
                best = hits[i].point.y;
                found = true;
            }
        }

        if (!found)
            return false;

        float feet = _collider != null ? _collider.bounds.min.y : transform.position.y;
        if (feet + drop > best + 0.02f)
            return false;

        surfaceY = best;
        return true;
    }

    private void FinishDeath()
    {
        PooledObject pooled = GetComponent<PooledObject>();
        if (pooled != null)
            pooled.ReturnToPool();
        else
            Destroy(gameObject);
    }
}
