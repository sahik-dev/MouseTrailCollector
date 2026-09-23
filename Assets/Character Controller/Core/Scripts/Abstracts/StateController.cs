using System;
using UnityEngine;

namespace CharacterMovement
{
    public abstract class StateController : MonoBehaviour
    {
        private State _currentState;
        public State CurrentState => _currentState;

        public event Action<State, State> StateChanged;

        public void SwitchState(State newState)
        {
            var previous = _currentState;
            _currentState?.Exit();
            _currentState = newState;
            _currentState?.Enter();
            StateChanged?.Invoke(previous, _currentState);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            PreStateUpdate(deltaTime);
            _currentState?.UpdateState(deltaTime);
            CustomUpdate(deltaTime);
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            PreStateFixedUpdate(deltaTime);
            _currentState?.FixedUpdateState(deltaTime);
            CustomFixedUpdate(deltaTime);
        }

        public abstract void Move(Vector3 moveDirection, float deltaTime, float additionalSpeed = 0);

        /// <summary>Runs before the active state's update, for data states are about to read.</summary>
        protected virtual void PreStateUpdate(float deltaTime) { }

        /// <summary>Runs before the active state's fixed update, for data states are about to read.</summary>
        protected virtual void PreStateFixedUpdate(float deltaTime) { }

        protected abstract void CustomUpdate(float deltaTime);
        protected abstract void CustomFixedUpdate(float deltaTime);
    }
}
