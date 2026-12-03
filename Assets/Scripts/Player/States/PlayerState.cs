using UnityEngine;
using Project.Architecture;

public abstract class PlayerState : BaseState
{
    protected PlayerController player;
    protected StateMachine stateMachine;

    public PlayerState(PlayerController player, StateMachine stateMachine, string animBoolName) : base(animBoolName)
    {
        this.player = player;
        this.stateMachine = stateMachine;
    }

    public override void Enter()
    {
        base.Enter();
        SetAnimation(true);
    }

    public override void Exit()
    {
        base.Exit();
        SetAnimation(false);
    }

    protected bool TryActionTransitions()
    {
        if (player.AttackInput)
        {
            stateMachine.ChangeState(player.AttackState);
            return true;
        }

        if (player.MineInput)
        {
            stateMachine.ChangeState(player.MineState);
            return true;
        }

        if (player.CanGrabClimb() && Mathf.Abs(player.InputY) > 0.5f && player.IsOnClimbable())
        {
            stateMachine.ChangeState(player.ClimbState);
            return true;
        }

        if (player.TryDash())
            return true;

        if (player.CanExecuteJump())
        {
            stateMachine.ChangeState(player.JumpState);
            return true;
        }

        if (player.CanWallSlide())
        {
            stateMachine.ChangeState(player.WallSlideState);
            return true;
        }

        return false;
    }

    private void SetAnimation(bool active)
    {
        if (player.Anim == null || string.IsNullOrEmpty(stateName))
            return;

        if (player.Anim.speed != 1f)
            player.Anim.speed = 1f;

        bool hasParameter = false;
        foreach (var parameter in player.Anim.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Bool && parameter.name == stateName)
            {
                hasParameter = true;
                break;
            }
        }

        if (!hasParameter)
            return;

        if (!active)
        {
            player.Anim.SetBool(stateName, false);
            return;
        }

        foreach (var parameter in player.Anim.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Bool)
                continue;

            player.Anim.SetBool(parameter.name, parameter.name == stateName);
        }
    }
}
