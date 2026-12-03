using UnityEngine;
using Project.Architecture;
using Project.Managers;
using Project.Settings;

public class PlayerAttackState : PlayerState
{
    private const float Duration = 0.75f;
    private const float HitTime = 0.3f;
    private const float SwingSoundDelay = 0.5f;
    private const int Damage = 10;
    private float _exitTime;
    private float _hitTime;
    private float _swingSoundTime;
    private bool _hitApplied;
    private bool _swingSoundPlayed;

    public PlayerAttackState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _hitApplied = false;
        _swingSoundPlayed = false;
        _hitTime = Time.time + HitTime;
        _swingSoundTime = Time.time + SwingSoundDelay;
        _exitTime = Time.time + Duration;
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (!_swingSoundPlayed && Time.time >= _swingSoundTime)
        {
            _swingSoundPlayed = true;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySwordSwing();
        }

        if (!_hitApplied && Time.time >= _hitTime)
        {
            _hitApplied = true;
            Strike();
        }

        if (Time.time < _exitTime)
            return;

        stateMachine.ChangeState(player.IsGrounded() ? player.StateForCurrentMove() : player.JumpState);
    }

    private void Strike()
    {
        Transform sprite = player.Anim != null ? player.Anim.transform : player.transform;
        int facing = sprite.localScale.x < 0f ? -1 : 1;
        Vector2 point = (Vector2)sprite.position + Vector2.right * facing * 0.55f + Vector2.up * 0.45f;
        if (StrikeAt(point, new Vector2(1.9f, 3.2f)))
            return;

        Vector2 overhead = (Vector2)sprite.position + Vector2.up * 1.7f;
        StrikeAt(overhead, new Vector2(1.6f, 2.2f));
    }

    private bool StrikeAt(Vector2 point, Vector2 size)
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(point, size, 0f);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.GetComponentInParent<PlayerController>() != null)
                continue;

            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target == null)
                continue;

            target.TakeDamage(StrikeDamage(hit));
            return true;
        }

        return false;
    }

    private int StrikeDamage(Component hit)
    {
        if (PlayerCollector.IsPowered)
            return 999;

        if (!player.HasSword)
            return Damage;

        if (hit.GetComponentInParent<MossGiant>() != null)
            return DamageForHits(LevelDifficulty.MossHealth(), 3);

        EnemyController enemy = hit.GetComponentInParent<EnemyController>();
        if (enemy != null && enemy.IsGoblinMiner)
            return DamageForHits(LevelDifficulty.ScaleEnemyHealth(Damage), 2);

        return LevelDifficulty.ScaleEnemyHealth(Damage);
    }

    static int DamageForHits(int health, int hits)
    {
        health = Mathf.Max(1, health);
        hits = Mathf.Max(1, hits);
        if (hits == 1)
            return health;

        int damage = Mathf.CeilToInt(health / (float)hits);
        if (damage * (hits - 1) >= health)
            damage = Mathf.Max(1, (health - 1) / (hits - 1));

        return Mathf.Max(1, damage);
    }
}
