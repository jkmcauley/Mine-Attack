using UnityEngine;
using Project.Architecture;

public abstract class BaseStateEnemy : BaseState
{
    protected EnemyController enemy;
    protected StateMachine stateMachine;

    public BaseStateEnemy(EnemyController enemy, StateMachine stateMachine, string animBoolName)
        : base(animBoolName)
    {
        this.enemy = enemy;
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

    protected bool TryCombatTransitions()
    {
        if (enemy.IsDead)
            return true;

        if (enemy.CanAttackTarget())
        {
            stateMachine.ChangeState(enemy.AttackState);
            return true;
        }

        return false;
    }

    private void SetAnimation(bool active)
    {
        Animator anim = enemy.Anim;
        if (anim == null || string.IsNullOrEmpty(stateName))
            return;

        if (anim.speed != 1f)
            anim.speed = 1f;

        if (active)
        {
            int hash = Animator.StringToHash(stateName);
            if (anim.HasState(0, hash))
                anim.Play(hash, 0, 0f);
        }

        bool hasParameter = false;
        foreach (var parameter in anim.parameters)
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
            anim.SetBool(stateName, false);
            return;
        }

        foreach (var parameter in anim.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Bool)
                continue;

            anim.SetBool(parameter.name, parameter.name == stateName);
        }
    }
}
