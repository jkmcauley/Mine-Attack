using UnityEngine;
using Project.Architecture;
using Project.Managers;

public class EnemyAttackState : BaseStateEnemy
{
    private const float Duration = 0.55f;
    private const float HitTime = 0.28f;
    private const float SkeletonSwingDelay = 0.5f;
    private float _exitTime;
    private float _hitTime;
    private float _swingTime;
    private bool _hitApplied;
    private bool _swingPlayed;

    public EnemyAttackState(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _hitApplied = false;
        _swingPlayed = false;
        _hitTime = Time.time + HitTime;
        _swingTime = Time.time + SkeletonSwingDelay;
        _exitTime = Time.time + Duration;
        enemy.CommitAttackCooldown();
        enemy.FaceTarget();
        enemy.StopHorizontal();
        if (AudioManager.Instance == null || enemy.IsGolem || enemy.IsSkeletonMiner)
            return;

        if (enemy.IsGoblinMiner)
            AudioManager.Instance.PlaySwordSwing();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (!_swingPlayed && enemy.IsSkeletonMiner && Time.time >= _swingTime)
        {
            _swingPlayed = true;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySwordSwing();
        }

        if (!_hitApplied && Time.time >= _hitTime)
        {
            _hitApplied = true;
            if (enemy.IsGolem && AudioManager.Instance != null)
                AudioManager.Instance.PlayPunch();
            enemy.DealAttackDamage();
        }

        if (Time.time < _exitTime)
            return;

        stateMachine.ChangeState(enemy.StateAfterRecovery());
    }

    public override void PhysicsUpdate()
    {
        enemy.StopHorizontal();
    }
}
