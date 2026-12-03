using UnityEngine;
using Project.Architecture;

public class PlayerHurtState : PlayerState
{
    private const float Duration = 0.6f;
    private float _exitTime;

    public PlayerHurtState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _exitTime = Time.time + Duration;

        if (player.RB != null)
            player.RB.linearVelocity = new Vector2(0f, player.RB.linearVelocity.y);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (player.AttackInput)
        {
            stateMachine.ChangeState(player.AttackState);
            return;
        }

        if (Time.time < _exitTime)
            return;

        stateMachine.ChangeState(player.IsGrounded() ? player.StateForCurrentMove() : player.JumpState);
    }

    public override void PhysicsUpdate()
    {
        if (player.RB == null)
            return;

        player.RB.linearVelocity = new Vector2(0f, player.RB.linearVelocity.y);
    }
}
