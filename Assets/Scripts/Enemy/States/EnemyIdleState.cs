using UnityEngine;
using Project.Architecture;

public class EnemyIdleState : BaseStateEnemy
{
    private const float Pause = 0.8f;
    private float _resumeTime;

    public EnemyIdleState(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _resumeTime = Time.time + Pause;
        enemy.StopHorizontal();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (enemy.HasTargetInDetectRange())
        {
            enemy.FaceTarget();
            if (TryCombatTransitions())
                return;

            stateMachine.ChangeState(enemy.MoveState);
            return;
        }

        if (enemy.SleepsUntilSeen)
        {
            enemy.StopHorizontal();
            return;
        }

        if (TryCombatTransitions())
            return;

        if (Time.time < _resumeTime)
            return;

        stateMachine.ChangeState(enemy.MoveState);
    }
}
