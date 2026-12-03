using UnityEngine;
using Project.Architecture;

public class EnemyDeathState : BaseStateEnemy
{
    private const float Duration = 0.7f;
    private float _exitTime;
    private bool _finished;

    public EnemyDeathState(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        _finished = false;
        _exitTime = Time.time + Duration;
        enemy.DisableCombatBody();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (_finished || Time.time < _exitTime)
            return;

        _finished = true;
        PooledObject pooled = enemy.GetComponent<PooledObject>();
        if (pooled != null && pooled.IsSpawned)
            pooled.ReturnToPool();
        else
            Object.Destroy(enemy.gameObject);
    }
}
