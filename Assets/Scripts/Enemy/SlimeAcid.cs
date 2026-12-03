using UnityEngine;
using Project.Managers;

public class SlimeAcid : MonoBehaviour
{
    [SerializeField] private float _speed = 3.5f;
    [SerializeField] private float _life = 6f;
    [SerializeField] private int _damage = 12;

    private Rigidbody2D _body;
    private Collider2D _hit;
    private int _direction = 1;
    private float _dieAt;
    private bool _launched;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        if (_body == null)
            _body = gameObject.AddComponent<Rigidbody2D>();

        _body.bodyType = RigidbodyType2D.Kinematic;
        _body.gravityScale = 0f;
        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _body.constraints = RigidbodyConstraints2D.FreezeRotation;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;

        _hit = GetComponent<Collider2D>();
        if (_hit == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.28f;
            _hit = circle;
        }

        _hit.isTrigger = true;
        _hit.enabled = false;
        _body.simulated = false;
    }

    public void Launch(int direction, int damage, Collider2D ignore)
    {
        _direction = direction >= 0 ? 1 : -1;
        if (damage > 0)
            _damage = damage;

        _launched = true;
        _dieAt = Time.time + _life;
        transform.SetParent(null, true);
        _hit.enabled = true;
        _body.simulated = true;

        if (ignore != null && _hit != null)
        {
            Collider2D[] owner = ignore.GetComponents<Collider2D>();
            for (int i = 0; i < owner.Length; i++)
            {
                if (owner[i] != null && !owner[i].isTrigger)
                    Physics2D.IgnoreCollision(_hit, owner[i], true);
            }
        }

        _body.linearVelocity = new Vector2(_speed * _direction, 0f);
    }

    private void FixedUpdate()
    {
        if (_body == null || !_launched)
            return;

        if (GameManager.WaitingToStart)
        {
            _body.linearVelocity = Vector2.zero;
            return;
        }

        _body.linearVelocity = new Vector2(_speed * _direction, 0f);
    }

    private void Update()
    {
        if (GameManager.WaitingToStart)
            return;

        if (_launched && Time.time >= _dieAt)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_launched || other == null)
            return;

        if (other.GetComponentInParent<EnemyController>() != null || other.GetComponentInParent<SlimeAcid>() != null)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
        {
            player.TakeDamage(_damage);
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
            Destroy(gameObject);
    }
}
