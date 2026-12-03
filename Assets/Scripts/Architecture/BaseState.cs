using UnityEngine;

namespace Project.Architecture
{
    public abstract class BaseState
    {
        // A protected string to help us debug which state is currently active
        protected string stateName;

        // The constructor forces us to assign a name when creating the state
        public BaseState(string name)
        {
            stateName = name;
        }

        // Called exactly once when transitioning into this state
        public virtual void Enter()
        {
        }

        // Called every frame. This replaces the standard MonoBehaviour Update()
        public virtual void LogicUpdate() { }

        // Called every physics step. This replaces the standard MonoBehaviour FixedUpdate()
        public virtual void PhysicsUpdate() { }

        // Called exactly once when transitioning out of this state
        public virtual void Exit()
        {
        }
    }
}
