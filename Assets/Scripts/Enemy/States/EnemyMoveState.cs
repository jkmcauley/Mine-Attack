using UnityEngine;
using Project.Architecture;

public class EnemyMoveState : BaseStateEnemy
{
    private bool _chasing;
    private float _stalled;

    public EnemyMoveState(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _stalled = 0f;
        _chasing = enemy.HasTargetInDetectRange();
        if (!_chasing)
            enemy.BeginPatrolLeg();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (enemy.IsDead)
            return;

        if (enemy.SleepsUntilSeen && !enemy.HasTargetInDetectRange())
        {
            enemy.StopHorizontal();
            stateMachine.ChangeState(enemy.IdleState);
            return;
        }

        if (enemy.HasTargetInDetectRange())
        {
            _chasing = true;
            if (enemy.SleepsUntilSeen)
                enemy.ReleasePatrolCommitment();

            if (TryCombatTransitions())
                return;

            if (enemy.DigsToPlayer())
            {
                if (enemy.TryBurrow() || enemy.WaitingForGap() || !enemy.IsGrounded())
                    return;
            }

            if (enemy.SleepsUntilSeen && enemy.TryClimbOut())
                return;

            if (!enemy.CanAdvance())
            {
                if (enemy.TryBurrow() || enemy.WaitingForGap())
                    return;

                if (enemy.SleepsUntilSeen)
                {
                    enemy.FaceTarget();
                    enemy.StopHorizontal();
                    return;
                }

                enemy.PatrolAway();
                _chasing = false;
                stateMachine.ChangeState(enemy.IdleState);
                return;
            }

            enemy.FaceTarget();
            return;
        }

        if (TryCombatTransitions())
            return;

        if (_chasing)
        {
            _chasing = false;
            enemy.BeginPatrolLeg();
        }

        if (enemy.WallAhead() && (enemy.TryBurrow() || enemy.WaitingForGap()))
            return;

        bool stalled = enemy.IsGrounded()
            && enemy.RB != null
            && Mathf.Abs(enemy.RB.linearVelocity.x) < 0.05f;
        _stalled = stalled ? _stalled + Time.deltaTime : 0f;

        if (enemy.WallAhead() || enemy.LedgeAhead() || enemy.ReachedPatrolEnd() || _stalled > 0.25f)
        {
            _stalled = 0f;
            enemy.ReleasePatrolCommitment();
            enemy.FlipFacing();
            enemy.BeginPatrolLeg();
            stateMachine.ChangeState(enemy.IdleState);
        }
    }

    public override void PhysicsUpdate()
    {
        if (!enemy.IsGrounded())
        {
            if (enemy.DigsToPlayer())
                enemy.StopHorizontal();
            else
                enemy.ApplyHorizontalMovement();
            return;
        }

        bool hold = enemy.IsBurrowing || enemy.WaitingForGap() || (_chasing && !enemy.CanAdvance());
        if (hold)
        {
            enemy.StopHorizontal();
            return;
        }

        if (!_chasing && (enemy.WallAhead() || enemy.LedgeAhead()))
        {
            enemy.StopHorizontal();
            return;
        }

        enemy.ApplyHorizontalMovement();
    }
}
