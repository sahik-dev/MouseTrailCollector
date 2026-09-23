using System;
using UnityEngine;

namespace CharacterMovement
{
    /// <summary>
    /// Everything the character motor needs to know about player intent.
    /// </summary>
    /// <remarks>
    /// Locomotion reads intent through this interface and never touches key bindings or the Input
    /// System directly, so a project can drive the same controller from an AI brain, a replay, a
    /// network stream, or its own input stack by supplying a different implementation to
    /// <see cref="PlayerController.SetInputSource"/>.
    /// <para>
    /// The shipped implementation is <see cref="InputHandler"/>, which binds these values to a Unity
    /// Input System action map.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Driving the controller from code instead of from a device.
    /// public sealed class ScriptedInput : MonoBehaviour, ICharacterInputSource
    /// {
    ///     public Vector2 MoveDirection { get; set; }
    ///     public bool IsMoving =&gt; MoveDirection.sqrMagnitude &gt; 0.0001f;
    ///     public bool IsSprinting { get; set; }
    ///     public bool IsWalking =&gt; false;
    ///     public bool IsCrouching { get; set; }
    ///     public bool IsProne =&gt; false;
    ///
    ///     public event Action JumpPerformed;
    ///     public event Action DashPerformed;
    ///     public event Action CrouchPerformed;
    ///     public event Action PronePerformed;
    ///
    ///     public void Jump() =&gt; JumpPerformed?.Invoke();
    /// }
    /// </code>
    /// </example>
    public interface ICharacterInputSource
    {
        /// <summary>Planar movement intent, where y is forward. Magnitudes above 1 are clamped.</summary>
        Vector2 MoveDirection { get; }

        /// <summary>True while <see cref="MoveDirection"/> is non-zero.</summary>
        bool IsMoving { get; }

        /// <summary>True while the sprint modifier is held.</summary>
        bool IsSprinting { get; }

        /// <summary>True while the walk modifier is held.</summary>
        bool IsWalking { get; }

        /// <summary>True while the crouch input is held.</summary>
        bool IsCrouching { get; }

        /// <summary>True while prone is toggled on.</summary>
        bool IsProne { get; }

        /// <summary>
        /// True while the jump input is held down. Drives variable jump height; an implementation
        /// that only pulses <see cref="JumpPerformed"/> can return false and jumps stay full height.
        /// </summary>
        bool IsJumpHeld { get; }

        /// <summary>Raised once when the jump input is pressed.</summary>
        event Action JumpPerformed;

        /// <summary>Raised once when the dash input is pressed.</summary>
        event Action DashPerformed;

        /// <summary>Raised once when the crouch input is pressed.</summary>
        event Action CrouchPerformed;

        /// <summary>Raised once when the prone input is pressed.</summary>
        event Action PronePerformed;
    }
}
