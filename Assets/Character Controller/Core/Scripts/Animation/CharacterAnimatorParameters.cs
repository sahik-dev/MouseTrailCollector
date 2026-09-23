using UnityEngine;

namespace CharacterMovement
{
    [CreateAssetMenu(menuName = "Character Controller/Core/Animator Parameters", fileName = "CharacterAnimatorParameters")]
    public class CharacterAnimatorParameters : ScriptableObject
    {
        [Header("Float Parameters")]
        [SerializeField] private string speed = "Speed";
        [SerializeField] private string planarSpeed = "PlanarSpeed";
        [SerializeField]
        [Tooltip("Planar speed as 0-1 of the character's top speed. Convenient as the blend "
                 + "parameter of an idle/walk/run/sprint blend tree.")]
        private string normalizedSpeed = "NormalizedSpeed";
        [SerializeField] private string forward = "Forward";
        [Tooltip("Float parameter receiving sideways move input, -1 to 1.")]
        [SerializeField] private string strafe = "Strafe";

        [Header("Bool Parameters")]
        [Tooltip("Bool parameter set while the character is on the ground.")]
        [SerializeField] private string isGrounded = "IsGrounded";
        [Tooltip("Bool parameter set while the character is falling.")]
        [SerializeField] private string isFalling = "IsFalling";
        [Tooltip("Bool parameter set while the character is rising from a jump.")]
        [SerializeField] private string isJumping = "IsJumping";
        [Tooltip("Bool parameter set while sprinting.")]
        [SerializeField] private string isSprinting = "IsSprinting";
        [Tooltip("Bool parameter set while in the crouch stance.")]
        [SerializeField] private string isCrouching = "IsCrouching";
        [Tooltip("Bool parameter set while in the prone stance.")]
        [SerializeField] private string isProne = "IsProne";
        [Tooltip("Bool parameter set while sliding.")]
        [SerializeField] private string isSliding = "IsSliding";

        [Header("Int Parameters")]
        [Tooltip("Int parameter receiving the PlayerStance value (0 standing, 1 crouching, 2 prone).")]
        [SerializeField] private string stance = "Stance";
        [Tooltip("Int parameter receiving the CharacterAnimationState value.")]
        [SerializeField] private string movementState = "MovementState";

        [Header("Trigger Parameters")]
        [Tooltip("Trigger fired when a jump launches.")]
        [SerializeField] private string jumpStarted = "JumpStarted";
        [Tooltip("Trigger fired on touchdown.")]
        [SerializeField] private string landed = "Landed";
        [Tooltip("Trigger fired when a slide begins.")]
        [SerializeField] private string slideStarted = "SlideStarted";
        [Tooltip("Trigger fired when a slide ends.")]
        [SerializeField] private string slideEnded = "SlideEnded";
        [Tooltip("Trigger fired when a vault begins.")]
        [SerializeField] private string vaultStarted = "VaultStarted";
        [Tooltip("Trigger fired when a vault ends.")]
        [SerializeField] private string vaultEnded = "VaultEnded";
        [Tooltip("Trigger fired when an add-on module reports a mantle starting.")]
        [SerializeField] private string mantleStarted = "MantleStarted";
        [Tooltip("Trigger fired when an add-on module reports a mantle ending.")]
        [SerializeField] private string mantleEnded = "MantleEnded";

        public string Speed => speed;
        public string PlanarSpeed => planarSpeed;
        public string NormalizedSpeed => normalizedSpeed;
        public string Forward => forward;
        public string Strafe => strafe;
        public string IsGrounded => isGrounded;
        public string IsFalling => isFalling;
        public string IsJumping => isJumping;
        public string IsSprinting => isSprinting;
        public string IsCrouching => isCrouching;
        public string IsProne => isProne;
        public string IsSliding => isSliding;
        public string Stance => stance;
        public string MovementState => movementState;
        public string JumpStarted => jumpStarted;
        public string Landed => landed;
        public string SlideStarted => slideStarted;
        public string SlideEnded => slideEnded;
        public string VaultStarted => vaultStarted;
        public string VaultEnded => vaultEnded;
        public string MantleStarted => mantleStarted;
        public string MantleEnded => mantleEnded;
    }
}
