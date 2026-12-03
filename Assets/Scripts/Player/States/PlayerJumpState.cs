using UnityEngine;
using Project.Architecture;

public class PlayerJumpState : PlayerState
{
    private bool _hasLeftGround;
    private bool _wentUp;
    private float _enterTime;

    public PlayerJumpState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _hasLeftGround = false;
        _wentUp = false;
        _enterTime = Time.time;

        if (player.SuppressJumpImpulse)
        {
            player.SuppressJumpImpulse = false;
            return;
        }

        if (player.RB == null || (!player.CanExecuteJump() && !player.JumpInput))
            return;

        float jumpSpeed = player.JumpForce > 0f ? player.JumpForce : 12f;
        player.RB.linearVelocity = new Vector2(player.RB.linearVelocity.x, jumpSpeed);
        player.ConsumeJump();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (!player.IsGrounded())
            _hasLeftGround = true;
        if (player.RB != null && player.RB.linearVelocity.y > 1f)
            _wentUp = true;

        if (player.TryDash())
            return;

        if (player.CanGrabClimb() && Mathf.Abs(player.InputY) > 0.5f && player.IsOnClimbable())
        {
            stateMachine.ChangeState(player.ClimbState);
            return;
        }

        if (player.CanWallSlide())
        {
            stateMachine.ChangeState(player.WallSlideState);
            return;
        }

        bool wasAirborne = _hasLeftGround || _wentUp;
        bool comingDown = player.RB == null || player.RB.linearVelocity.y <= 0.1f;
        if (player.AttackInput)
            stateMachine.ChangeState(player.AttackState);
        else if (player.MineInput)
            stateMachine.ChangeState(player.MineState);
        else if (wasAirborne && comingDown && player.IsGrounded() && Time.time > _enterTime + 0.12f)
            stateMachine.ChangeState(player.StateForCurrentMove());
    }

    public override void PhysicsUpdate()
    {
        player.ApplyHorizontalMovement(1f);
    }
}
