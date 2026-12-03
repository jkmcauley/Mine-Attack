using UnityEngine;
using Project.Architecture;

public class PlayerIdleState : PlayerState
{
    public PlayerIdleState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        if (player.RB == null)
            return;

        player.RB.linearVelocity = new Vector2(0f, player.RB.linearVelocity.y);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (TryActionTransitions())
            return;

        if (Mathf.Abs(player.InputX) > 0.1f)
            stateMachine.ChangeState(player.SprintInput ? player.RunState : player.WalkState);
    }
}
