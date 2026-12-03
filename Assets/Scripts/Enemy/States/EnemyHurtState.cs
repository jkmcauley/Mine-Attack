using UnityEngine;
using Project.Architecture;

public class EnemyHurtState : BaseStateEnemy
{
    private const float Duration = 0.45f;
    private float _exitTime;

    public EnemyHurtState(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _exitTime = Time.time + Duration;
        enemy.ApplyHurtKnockback();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (Time.time < _exitTime)
            return;

        stateMachine.ChangeState(enemy.StateAfterRecovery());
    }
}
