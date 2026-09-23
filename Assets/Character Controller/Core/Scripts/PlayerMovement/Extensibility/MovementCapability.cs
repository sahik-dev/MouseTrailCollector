using System;

namespace CharacterMovement
{
    /// <summary>
    /// The individual locomotion abilities an external system can deny.
    /// </summary>
    /// <remarks>
    /// Gameplay systems never edit the controller to restrict movement. They contribute an
    /// <see cref="ICharacterMovementModifier"/> that blocks the capabilities they care about, and the
    /// controller combines every contribution before acting on input.
    /// </remarks>
    [Flags]
    public enum MovementCapability
    {
        None = 0,

        /// <summary>Horizontal locomotion from player input.</summary>
        Move = 1 << 0,

        /// <summary>Raising the movement target to sprint speed.</summary>
        Sprint = 1 << 1,

        /// <summary>Starting a new jump, including buffered and coyote-time jumps.</summary>
        Jump = 1 << 2,

        /// <summary>Entering the crouch stance.</summary>
        Crouch = 1 << 3,

        /// <summary>Entering the prone stance.</summary>
        Prone = 1 << 4,

        /// <summary>Starting a slide.</summary>
        Slide = 1 << 5,

        /// <summary>Starting a dash.</summary>
        Dash = 1 << 6,

        /// <summary>Starting a vault over an obstacle.</summary>
        Vault = 1 << 7,

        /// <summary>Camera look input, for systems that own the view.</summary>
        Look = 1 << 8,

        All = Move | Sprint | Jump | Crouch | Prone | Slide | Dash | Vault | Look
    }
}
