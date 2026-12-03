using UnityEngine;
using Project.Architecture;

public class PlayerRunState : PlayerState
{
    public PlayerRunState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (TryActionTransitions())
            return;

        if (Mathf.Abs(player.InputX) <= 0.1f)
            stateMachine.ChangeState(player.IdleState);
        else if (!player.SprintInput)
            stateMachine.ChangeState(player.WalkState);
    }

    public override void PhysicsUpdate()
    {
        player.ApplyHorizontalMovement(1.6f);
    }
}
