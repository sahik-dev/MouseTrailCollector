using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// A ready-made <see cref="ICharacterMovementModifier"/> whose values you set directly.
    /// </summary>
    /// <remarks>
    /// Use this when a system just needs to hold a restriction open for a while — a status effect, an
    /// equipment weight penalty, a cutscene lock — and does not need to recompute anything per frame.
    /// Get one from <see cref="PlayerController.CreateMovementModifier"/> and release it with
    /// <see cref="PlayerController.RemoveMovementModifier"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// _heavyArmor = controller.CreateMovementModifier();
    /// _heavyArmor.SpeedMultiplier = 0.75f;
    /// _heavyArmor.BlockedCapabilities = MovementCapability.Sprint;
    /// // later
    /// controller.RemoveMovementModifier(_heavyArmor);
    /// </code>
    /// </example>
    public sealed class MovementModifierHandle : ICharacterMovementModifier
    {
        private float _speedMultiplier = 1f;

        /// <summary>Speed scale contributed by this handle. Clamped to zero or above.</summary>
        public float SpeedMultiplier
        {
            get => _speedMultiplier;
            set => _speedMultiplier = Mathf.Max(0f, value);
        }

        /// <summary>Capabilities this handle denies while it is registered.</summary>
        public MovementCapability BlockedCapabilities { get; set; } = MovementCapability.None;

        /// <summary>An optional label that shows up in the controller's debug overlay.</summary>
        public string Label { get; set; }

        /// <summary>Restores the handle to "no restrictions" without unregistering it.</summary>
        public void Clear()
        {
            _speedMultiplier = 1f;
            BlockedCapabilities = MovementCapability.None;
        }

        public void ApplyMovementModifiers(ref CharacterMovementModifiers modifiers)
        {
            modifiers.MultiplySpeed(_speedMultiplier);
            modifiers.Block(BlockedCapabilities);
        }
    }
}
