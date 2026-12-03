using UnityEngine;
using Project.Architecture;

public class PlayerFallState : PlayerState
{
    public PlayerFallState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (player.TryDash())
            return;

        if (player.AttackInput)
        {
            stateMachine.ChangeState(player.AttackState);
            return;
        }

        if (player.MineInput)
        {
            stateMachine.ChangeState(player.MineState);
            return;
        }

        if (player.CanGrabClimb() && Mathf.Abs(player.InputY) > 0.5f && player.IsOnClimbable())
        {
            stateMachine.ChangeState(player.ClimbState);
            return;
        }

        if (player.CanExecuteJump())
        {
            stateMachine.ChangeState(player.JumpState);
            return;
        }

        if (player.CanWallSlide())
        {
            stateMachine.ChangeState(player.WallSlideState);
            return;
        }

        if (player.IsGrounded())
            stateMachine.ChangeState(player.StateForCurrentMove());
    }

    public override void PhysicsUpdate()
    {
        player.ApplyHorizontalMovement(1f);
    }
}
