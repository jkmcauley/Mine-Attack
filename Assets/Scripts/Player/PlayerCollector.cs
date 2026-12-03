using UnityEngine;

public class PlayerCollector : MonoBehaviour
{
    public const float StarDuration = 8f;
    const float StarScale = 1.2f;

    public static float PowerUntil { get; private set; }

    public static bool IsPowered => Time.time < PowerUntil;

    Transform _visual;
    SpriteRenderer _sprite;
    Vector3 _baseScale = Vector3.one;
    Color _baseColor = Color.white;
    bool _visualReady;

    public bool StarPowerActive => IsPowered;

    public static void GrantStarPower()
    {
        float duration = Project.Settings.LevelDifficulty.Current != null
            ? Project.Settings.LevelDifficulty.Current.PowerupDuration
            : StarDuration;
        PowerUntil = Time.time + duration;
        if (Project.Managers.AudioManager.Instance != null)
            Project.Managers.AudioManager.Instance.PlayPowerup(duration);
    }

    public void ApplyStarPower()
    {
        GrantStarPower();
        EnsureVisual();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Touch(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        Touch(other);
    }

    private static void Touch(Collider2D other)
    {
        if (other != null && other.TryGetComponent<ICollectable>(out ICollectable collectible))
            collectible.Collect();
    }

    private void LateUpdate()
    {
        EnsureVisual();
        if (_visual == null)
            return;

        bool powered = StarPowerActive;
        if (powered)
            BurnTouchingEnemies();

        float sign = _visual.localScale.x < 0f ? -1f : 1f;
        float size = powered ? StarScale : 1f;
        _visual.localScale = new Vector3(
            sign * _baseScale.x * size,
            _baseScale.y * size,
            _baseScale.z);

        if (_sprite == null)
            return;

        if (!powered)
        {
            _sprite.color = _baseColor;
            return;
        }

        float flash = Mathf.PingPong(Time.time * 6f, 1f);
        Color green = new Color(0.15f, 0.9f, 0.2f, 1f);
        Color bright = new Color(0.7f, 1f, 0.7f, 1f);
        _sprite.color = Color.Lerp(green, bright, flash);
    }

    private void BurnTouchingEnemies()
    {
        Collider2D body = SolidBody();
        Vector2 center = body != null ? body.bounds.center : (Vector2)transform.position;
        float reach = body != null ? Mathf.Max(body.bounds.extents.x, body.bounds.extents.y) + 0.2f : 0.9f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, reach);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            BatController bat = hit.GetComponentInParent<BatController>();
            if (bat != null)
            {
                bat.TakeDamage(999);
                continue;
            }

            EnemyController enemy = hit.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(999);
                continue;
            }

            ChestMimic chest = hit.GetComponentInParent<ChestMimic>();
            if (chest != null)
                chest.TakeDamage(999);
        }
    }

    private Collider2D SolidBody()
    {
        Collider2D[] bodies = GetComponents<Collider2D>();
        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] != null && !bodies[i].isTrigger)
                return bodies[i];
        }

        return bodies.Length > 0 ? bodies[0] : null;
    }

    private void EnsureVisual()
    {
        if (_visualReady)
            return;

        Animator anim = GetComponentInChildren<Animator>();
        _visual = anim != null ? anim.transform : transform;
        _sprite = _visual.GetComponent<SpriteRenderer>();
        if (_sprite == null)
            _sprite = GetComponentInChildren<SpriteRenderer>();

        _baseScale = _visual.localScale;
        _baseScale.x = Mathf.Abs(_baseScale.x);
        if (_sprite != null)
            _baseColor = _sprite.color;

        _visualReady = true;
    }
}
