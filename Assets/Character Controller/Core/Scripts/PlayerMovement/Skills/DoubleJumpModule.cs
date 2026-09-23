using UnityEngine;

namespace CharacterMovement
{
    public class DoubleJumpModule : SkillModule
    {
        [Tooltip("Upward speed applied by each extra jump, in m/s.")]
        [SerializeField] private float doubleJumpForce = 8f;
        [Tooltip("How many extra mid-air jumps are granted between landings. 1 gives a classic double "
                 + "jump.")]
        [SerializeField] private int maxExtraJumps = 1;

        private int _remainingExtraJumps;
        private bool _canConsumeExtraJump;

        protected override void OnInitialize()
        {
            PlayerController.StateChanged += OnStateChanged;
        }

        protected override void OnCleanup()
        {
            if (!PlayerController)
                return;

            PlayerController.StateChanged -= OnStateChanged;
        }

        public override void FixedUpdateModule(float deltaTime)
        {
            if (!_canConsumeExtraJump
                || _remainingExtraJumps <= 0
                || !PlayerController.HasBufferedJumpIntent
                || PlayerController.IsGrounded()
                || PlayerController.IsCoyoteTimeActive)
            {
                return;
            }

            ConsumeExtraJump();
        }

        private void OnStateChanged(State previousState, State nextState)
        {
            if (nextState is IGroundLocomotionState)
            {
                _remainingExtraJumps = maxExtraJumps;
                _canConsumeExtraJump = false;
                return;
            }

            // Any airborne state arms the extra jump; landing in a ground state refills it.
            if (nextState is JumpingState || nextState is FallingState)
                _canConsumeExtraJump = true;
        }

        private void ConsumeExtraJump()
        {
            _remainingExtraJumps--;
            PlayerController.ClearBufferedInputs();

            Vector3 velocity = PlayerController.RigidBody.linearVelocity;
            velocity.y = Mathf.Max(0f, doubleJumpForce);
            PlayerController.RigidBody.linearVelocity = velocity;

            PlayerController.SwitchState(new JumpingState(PlayerController));
        }
    }
}
