using UnityEngine;
using Project.Architecture;

public class PlayerWallSlideState : PlayerState
{
    public PlayerWallSlideState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();

        if (player.RB == null)
            return;

        // Halt any existing vertical momentum to catch onto the wall.
        player.RB.linearVelocity = new Vector2(player.RB.linearVelocity.x, 0f);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (player.TryDash())
            return;

        // A buffered jump kicks diagonally off the wall.
        if (player.JumpBufferTimer > 0f)
        {
            player.ConsumeJump();
            ExecuteWallJump();
            stateMachine.ChangeState(player.JumpState);
            return;
        }

        if (player.IsGrounded())
            stateMachine.ChangeState(player.StateForCurrentMove());
        else if (Mathf.Abs(player.InputX) < 0.1f || !player.IsTouchingWall())
            stateMachine.ChangeState(player.FallState);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (player.RB == null)
            return;

        float slideSpeed = player.Data != null ? player.Data.WallSlideSpeed : 2f;
        player.RB.linearVelocity = new Vector2(0f, -slideSpeed);
    }

    private void ExecuteWallJump()
    {
        if (player.RB == null)
            return;

        float wallDirection = Mathf.Abs(player.InputX) > 0.1f ? Mathf.Sign(player.InputX) : player.Facing;
        float kickDirection = -wallDirection;
        bool holdingWall = Mathf.Abs(player.InputX) > 0.1f && Mathf.Sign(player.InputX) == wallDirection;
        Vector2 force = player.Data != null ? player.Data.WallJumpForce : new Vector2(8f, 20f);
        float outward = holdingWall ? force.x * 0.45f : force.x;
        player.RB.linearVelocity = new Vector2(outward * kickDirection, force.y);
        if (!holdingWall)
            player.CheckIfShouldFlip(kickDirection);
        player.SuppressJumpImpulse = true;
        player.LockMovement(holdingWall ? 0.06f : 0.15f);
        player.SuppressWallGrab(0.18f);
    }
}
