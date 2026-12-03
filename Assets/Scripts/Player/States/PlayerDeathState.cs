using UnityEngine;
using Project.Architecture;
using Project.Managers;

public class PlayerDeathState : PlayerState
{
    private const float Duration = 0.7f;
    private float _exitTime;
    private bool _finished;

    public PlayerDeathState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _finished = false;
        _exitTime = Time.time + Duration;

        if (player.RB != null)
            player.RB.linearVelocity = Vector2.zero;
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (_finished || Time.time < _exitTime)
            return;

        _finished = true;
        if (GameManager.Instance != null)
            GameManager.Instance.ContinueAfterDeath();
        else
            player.gameObject.SetActive(false);
    }

    public override void PhysicsUpdate()
    {
        if (player.RB == null)
            return;

        player.RB.linearVelocity = Vector2.zero;
    }
}
