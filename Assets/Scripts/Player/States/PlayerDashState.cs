using UnityEngine;
using Project.Architecture;

public class PlayerDashState : PlayerState
{
    private float _dashTimer;
    private float _dashDirection;

    public PlayerDashState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();

        _dashDirection = Mathf.Abs(player.InputX) > 0.1f ? Mathf.Sign(player.InputX) : player.Facing;
        _dashTimer = player.Data != null ? player.Data.DashDuration : 0.2f;

        if (player.RB == null)
            return;

        player.RB.gravityScale = 0f;
        float speed = player.Data != null ? player.Data.DashSpeed : 25f;
        player.RB.linearVelocity = new Vector2(speed * _dashDirection, 0f);
        player.CheckIfShouldFlip(_dashDirection);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        _dashTimer -= Time.deltaTime;
        if (_dashTimer > 0f)
            return;

        if (player.IsGrounded())
            stateMachine.ChangeState(player.StateForCurrentMove());
        else
            stateMachine.ChangeState(player.FallState);
    }

    public override void Exit()
    {
        base.Exit();

        if (player.RB == null)
            return;

        player.RB.gravityScale = player.Data != null ? player.Data.BaseGravity : 2f;
        player.RB.linearVelocity = new Vector2(0f, player.RB.linearVelocity.y);
    }
}
