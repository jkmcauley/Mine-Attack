using UnityEngine;
using Project.Architecture;

public class PlayerWalkState : PlayerState
{
    public PlayerWalkState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (TryActionTransitions())
            return;

        if (Mathf.Abs(player.InputX) <= 0.1f)
            stateMachine.ChangeState(player.IdleState);
        else if (player.SprintInput)
            stateMachine.ChangeState(player.RunState);
    }

    public override void PhysicsUpdate()
    {
        player.ApplyHorizontalMovement(1f);
    }
}
