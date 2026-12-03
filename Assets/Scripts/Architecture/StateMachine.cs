using UnityEngine;

namespace Project.Architecture
{
    // The StateMachine does not inherit from MonoBehaviour.
    // It is a pure C# class that will be instantiated by our main character controller.
    public class StateMachine
    {
        // The currently active state governing the entity
        public BaseState CurrentState { get; private set; }

        // This method is called once when the entity first spawns to give it an initial state
        public void Initialize(BaseState startingState)
        {
            if (startingState == null)
            {
                Debug.LogError("StateMachine: Attempted to initialize with a null state.");
                return;
            }

            CurrentState = startingState;
            CurrentState.Enter();
        }

        // This method handles the clean transition from one state to another
        public void ChangeState(BaseState newState)
        {
            if (newState == null)
            {
                Debug.LogError("StateMachine: Attempted to transition to a null state.");
                return;
            }

            // We clean up the old state before doing anything else
            CurrentState.Exit();

            // We swap the reference to the new state
            CurrentState = newState;

            // We set up the new state
            CurrentState.Enter();
        }

        public void LogicUpdate()
        {
            CurrentState?.LogicUpdate();
        }

        public void PhysicsUpdate()
        {
            CurrentState?.PhysicsUpdate();
        }
    }
}
