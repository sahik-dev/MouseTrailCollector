namespace CharacterMovement
{
    /// <summary>
    /// The controller's locomotion state, as seen from outside.
    /// </summary>
    /// <remarks>
    /// This is the stable contract other systems should read and switch on. The internal
    /// <see cref="State"/> classes are an implementation detail and may change between versions;
    /// this enum will not. Read it from <see cref="PlayerController.MovementState"/> and subscribe to
    /// <see cref="PlayerController.MovementStateChanged"/>.
    /// <para>
    /// Deliberately limited to locomotion. Combat, aiming, casting and similar gameplay states belong
    /// to the systems that own them, not to the character motor.
    /// </para>
    /// </remarks>
    public enum LocomotionState
    {
        /// <summary>No controller state is active yet (before the first frame).</summary>
        None = 0,

        /// <summary>Grounded and not moving.</summary>
        Idle = 1,

        /// <summary>Grounded and moving at walk speed.</summary>
        Walking = 2,

        /// <summary>Grounded and moving at the default run speed.</summary>
        Running = 3,

        /// <summary>Grounded and moving at sprint speed.</summary>
        Sprinting = 4,

        /// <summary>Grounded in the crouch stance.</summary>
        Crouching = 5,

        /// <summary>Grounded in the prone stance.</summary>
        Prone = 6,

        /// <summary>Airborne and moving upward after a jump.</summary>
        Jumping = 7,

        /// <summary>Airborne and moving downward.</summary>
        Falling = 8,

        /// <summary>Sliding, either an input slide or an involuntary steep-slope slide.</summary>
        Sliding = 9,

        /// <summary>Performing a dash.</summary>
        Dashing = 10,

        /// <summary>Traversing an obstacle with a vault.</summary>
        Vaulting = 11,

        /// <summary>A state supplied by an add-on module rather than by Basic.</summary>
        Custom = 12
    }
}
