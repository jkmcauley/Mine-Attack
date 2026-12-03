using UnityEngine;
using UnityEngine.Tilemaps;
using Project.Architecture;
using Project.Managers;

/// <summary>
/// Sits still like a treasure chest. Bites only when the player is beside it and no wall is in the way.
/// </summary>
public class ChestMimic : MonoBehaviour, IDamageable
{
    [SerializeField] private int _health = 30;
    [SerializeField] private int _damage = 12;
    [SerializeField] private float _biteRange = 1.45f;
    [SerializeField] private float _verticalLeeway = 1.1f;
    [SerializeField] private float _cooldown = 1.35f;
    [SerializeField] private LayerMask _blockMask;

    private Animator _anim;
    private SpriteRenderer _sprite;
    private Collider2D _body;
    private int _hp;
    private bool _dead;
    private bool _biting;
    private bool _hurt;
    private float _hitAt;
    private float _recoverAt;
    private float _nextBite;

    private void Awake()
    {
        _anim = GetComponentInChildren<Animator>();
        _sprite = GetComponentInChildren<SpriteRenderer>();
        _body = GetComponent<Collider2D>();
        _hp = Project.Settings.LevelDifficulty.ScaleEnemyHealth(_health);

        if (_blockMask.value == 0)
        {
            int ground = LayerMask.NameToLayer("Ground");
            _blockMask = ground >= 0 ? (1 << ground) | 1 : Physics2D.DefaultRaycastLayers;
        }

        if (_anim != null)
        {
            _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _anim.Play("Idle", 0, 0f);
        }

        IgnoreEnemies();
    }

    private void IgnoreEnemies()
    {
        if (_body == null)
            return;

        EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null)
                continue;

            Collider2D[] bodies = enemies[i].GetComponents<Collider2D>();
            for (int c = 0; c < bodies.Length; c++)
            {
                if (bodies[c] != null && !bodies[c].isTrigger)
                    Physics2D.IgnoreCollision(_body, bodies[c], true);
            }
        }
    }

    private void Update()
    {
        if (GameManager.WaitingToStart || _dead)
            return;

        if (_hurt)
        {
            if (Time.time < _recoverAt)
                return;

            _hurt = false;
            Play("Idle");
            return;
        }

        if (_biting)
        {
            if (Time.time >= _hitAt)
            {
                _hitAt = float.PositiveInfinity;
                Bite();
            }

            if (Time.time < _recoverAt)
                return;

            _biting = false;
            Play("Idle");
            return;
        }

        if (Time.time < _nextBite)
            return;

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null || !InReach(player) || Blocked(player))
            return;

        Face(player);
        _biting = true;
        _hitAt = Time.time + 0.28f;
        _recoverAt = Time.time + 0.55f;
        _nextBite = Time.time + _cooldown;
        Play("Attack");
    }

    public void TakeDamage(int damageAmount)
    {
        if (_dead)
            return;

        _hp -= damageAmount;
        if (_hp <= 0)
        {
            _dead = true;
            _biting = false;
            Play("Death");
            if (_body != null)
                _body.enabled = false;
            Destroy(gameObject, 0.75f);
            return;
        }

        _hurt = true;
        _biting = false;
        _recoverAt = Time.time + 0.4f;
        Play("Hurt");
    }

    private void Bite()
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null || !InReach(player) || Blocked(player))
            return;

        if (PlayerCollector.IsPowered)
        {
            TakeDamage(999);
            return;
        }

        PlayerHealth health = player.GetComponentInParent<PlayerHealth>();
        if (health != null)
            health.TakeDamage(_damage);
    }

    private bool InReach(PlayerController player)
    {
        Collider2D playerBody = player.GetComponentInChildren<Collider2D>();
        if (_body != null && playerBody != null)
        {
            Bounds mine = _body.bounds;
            Bounds theirs = playerBody.bounds;
            float gapX = mine.min.x > theirs.max.x ? mine.min.x - theirs.max.x
                : theirs.min.x > mine.max.x ? theirs.min.x - mine.max.x
                : 0f;
            float gapY = mine.min.y > theirs.max.y ? mine.min.y - theirs.max.y
                : theirs.min.y > mine.max.y ? theirs.min.y - mine.max.y
                : 0f;
            return gapX <= 0.45f && gapY <= 0.8f;
        }

        Vector2 delta = player.transform.position - transform.position;
        return Mathf.Abs(delta.x) <= _biteRange && Mathf.Abs(delta.y) <= Mathf.Max(_verticalLeeway, 2.4f);
    }

    private bool Blocked(PlayerController player)
    {
        Vector2 origin = _body != null ? (Vector2)_body.bounds.center : (Vector2)transform.position;
        Collider2D playerBody = player.GetComponentInChildren<Collider2D>();
        float targetX = playerBody != null ? playerBody.bounds.center.x : player.transform.position.x;
        float distance = Mathf.Abs(targetX - origin.x);
        if (distance <= 0.05f)
            return false;

        Vector2 aim = targetX >= origin.x ? Vector2.right : Vector2.left;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, aim, distance, _blockMask);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger)
                continue;
            if (col.transform == transform || col.transform.IsChildOf(transform))
                continue;
            if (col.GetComponentInParent<PlayerController>() != null)
                continue;
            if (col.GetComponent<TilemapCollider2D>() == null
                && col.GetComponent<Tilemap>() == null
                && col.GetComponent<CompositeCollider2D>() == null)
                continue;

            return true;
        }

        return false;
    }

    private void Face(PlayerController player)
    {
        if (_sprite == null)
            return;

        _sprite.flipX = player.transform.position.x < transform.position.x;
    }

    private void Play(string stateName)
    {
        if (_anim == null || !_anim.HasState(0, Animator.StringToHash(stateName)))
            return;

        _anim.Play(stateName, 0, 0f);
    }
}
