using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// The accumulator every registered <see cref="ICharacterMovementModifier"/> writes into.
    /// </summary>
    /// <remarks>
    /// Speed contributions multiply and capability blocks combine, so the result does not depend on
    /// the order modifiers were registered in. Modifiers can only restrict movement: there is no way
    /// to re-allow something another modifier blocked, which keeps the combined result predictable
    /// when several unrelated systems are active at once.
    /// </remarks>
    public struct CharacterMovementModifiers
    {
        private float _speedMultiplier;
        private MovementCapability _blockedCapabilities;

        private CharacterMovementModifiers(float speedMultiplier, MovementCapability blockedCapabilities)
        {
            _speedMultiplier = speedMultiplier;
            _blockedCapabilities = blockedCapabilities;
        }

        /// <summary>An unrestricted result: full speed, nothing blocked.</summary>
        public static CharacterMovementModifiers Unrestricted =>
            new CharacterMovementModifiers(1f, MovementCapability.None);

        /// <summary>The combined speed scale, where 1 is the controller's configured speed.</summary>
        public float SpeedMultiplier => _speedMultiplier;

        /// <summary>Every capability at least one modifier denied.</summary>
        public MovementCapability BlockedCapabilities => _blockedCapabilities;

        /// <summary>Scales the movement speed. Negative values are treated as zero.</summary>
        public void MultiplySpeed(float multiplier)
        {
            _speedMultiplier *= Mathf.Max(0f, multiplier);
        }

        /// <summary>Denies one or more capabilities for as long as this modifier is registered.</summary>
        public void Block(MovementCapability capabilities)
        {
            _blockedCapabilities |= capabilities;
        }

        /// <summary>True when every capability in <paramref name="capabilities"/> is still allowed.</summary>
        public bool IsAllowed(MovementCapability capabilities)
        {
            return (_blockedCapabilities & capabilities) == MovementCapability.None;
        }
    }

    /// <summary>
    /// Lets a gameplay system influence locomotion without modifying the controller.
    /// </summary>
    /// <remarks>
    /// Register with <see cref="PlayerController.AddMovementModifier"/>. The controller re-evaluates
    /// every registered modifier once per update and once per physics step, so implementations should
    /// be cheap and side-effect free — read your own state, write to the accumulator, return.
    /// <para>
    /// For the common case of a value some other code toggles, use
    /// <see cref="PlayerController.CreateMovementModifier"/> to get a ready-made
    /// <see cref="MovementModifierHandle"/> instead of implementing this interface.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // An RPG stamina component denying sprint while exhausted.
    /// public class StaminaSprintGate : MonoBehaviour, ICharacterMovementModifier
    /// {
    ///     [SerializeField] private PlayerController controller;
    ///     [SerializeField] private Stamina stamina;
    ///
    ///     private void OnEnable() =&gt; controller.AddMovementModifier(this);
    ///     private void OnDisable() =&gt; controller.RemoveMovementModifier(this);
    ///
    ///     public void ApplyMovementModifiers(ref CharacterMovementModifiers modifiers)
    ///     {
    ///         if (stamina.Current &lt;= 0f)
    ///             modifiers.Block(MovementCapability.Sprint);
    ///     }
    /// }
    /// </code>
    /// </example>
    public interface ICharacterMovementModifier
    {
        /// <summary>Contributes this system's restrictions to the combined result.</summary>
        void ApplyMovementModifiers(ref CharacterMovementModifiers modifiers);
    }
}
