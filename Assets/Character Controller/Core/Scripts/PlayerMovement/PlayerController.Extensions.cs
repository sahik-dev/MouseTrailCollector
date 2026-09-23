using System.Collections.Generic;
using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private readonly List<ICharacterMovementModifier> _movementModifiers = new List<ICharacterMovementModifier>(4);
        private CharacterMovementModifiers _activeModifiers = CharacterMovementModifiers.Unrestricted;

        /// <summary>
        /// The combined speed scale from <see cref="SpeedMultiplier"/> and every registered modifier.
        /// This is what locomotion actually uses.
        /// </summary>
        public float EffectiveSpeedMultiplier => Mathf.Max(0f, SpeedMultiplier) * _activeModifiers.SpeedMultiplier;

        /// <summary>Every capability currently denied by at least one registered modifier.</summary>
        public MovementCapability BlockedCapabilities => _activeModifiers.BlockedCapabilities;

        /// <summary>How many modifiers are currently registered. Useful for debug overlays and tests.</summary>
        public int MovementModifierCount => _movementModifiers.Count;

        /// <summary>True when nothing is blocking horizontal locomotion.</summary>
        public bool CanMove => _movementEnabled && IsCapabilityAllowed(MovementCapability.Move);

        /// <summary>True when the character is allowed to raise its speed target to sprint speed.</summary>
        public bool CanSprint => CanMove && IsCapabilityAllowed(MovementCapability.Sprint);

        /// <summary>True when camera look is allowed.</summary>
        public bool CanLook => _lookEnabled && IsCapabilityAllowed(MovementCapability.Look);

        /// <summary>
        /// True when the sprint input is held and sprinting is currently permitted.
        /// Locomotion states use this rather than reading the raw input, so a gameplay system that
        /// blocks <see cref="MovementCapability.Sprint"/> takes effect everywhere at once.
        /// </summary>
        public bool IsSprintRequested => CanSprint && IsSprintInputActive;

        /// <summary>True when the walk modifier is held and walking is possible.</summary>
        public bool IsWalkRequested => CanMove && InputSource.IsWalking;

        /// <summary>
        /// True when a dash may start: movement is allowed, dashing is not blocked, and the
        /// cooldown has elapsed.
        /// </summary>
        public bool CanStartDash()
        {
            return CanMove
                && IsCapabilityAllowed(MovementCapability.Dash)
                && DashCooldown <= 0f;
        }

        /// <summary>
        /// Registers a modifier. Safe to call more than once with the same instance; it is only added
        /// once. Modifiers combine multiplicatively for speed and by union for blocked capabilities,
        /// so registration order does not affect the result.
        /// </summary>
        public void AddMovementModifier(ICharacterMovementModifier modifier)
        {
            if (modifier == null || _movementModifiers.Contains(modifier))
                return;

            _movementModifiers.Add(modifier);
            EvaluateMovementModifiers();
        }

        /// <summary>Unregisters a modifier. Its restrictions stop applying immediately.</summary>
        public void RemoveMovementModifier(ICharacterMovementModifier modifier)
        {
            if (modifier == null || !_movementModifiers.Remove(modifier))
                return;

            EvaluateMovementModifiers();
        }

        /// <summary>
        /// Creates and registers a <see cref="MovementModifierHandle"/> for the common case where a
        /// system only needs to hold a restriction open. Release it with
        /// <see cref="RemoveMovementModifier"/>.
        /// </summary>
        public MovementModifierHandle CreateMovementModifier(string label = null)
        {
            MovementModifierHandle handle = new MovementModifierHandle { Label = label };
            AddMovementModifier(handle);
            return handle;
        }

        /// <summary>Removes every registered modifier. Mainly useful when pooling characters.</summary>
        public void ClearMovementModifiers()
        {
            if (_movementModifiers.Count == 0)
                return;

            _movementModifiers.Clear();
            EvaluateMovementModifiers();
        }

        /// <summary>True when every capability in <paramref name="capability"/> is currently allowed.</summary>
        public bool IsCapabilityAllowed(MovementCapability capability)
        {
            return _activeModifiers.IsAllowed(capability);
        }

        /// <summary>
        /// Abilities switched off in the inspector, expressed as capability flags.
        /// </summary>
        /// <remarks>
        /// Design-time toggles and runtime modifiers go through the same gate, so a system asking
        /// "can this character sprint?" gets one answer whether sprinting was disabled on the
        /// prefab or denied by a status effect this frame.
        /// </remarks>
        public MovementCapability DisabledAbilities
        {
            get
            {
                MovementCapability disabled = MovementCapability.None;
                if (!AllowSprint) disabled |= MovementCapability.Sprint;
                if (!AllowJump) disabled |= MovementCapability.Jump;
                if (!AllowCrouch) disabled |= MovementCapability.Crouch;
                if (!AllowProne) disabled |= MovementCapability.Prone;
                if (!AllowDash) disabled |= MovementCapability.Dash;
                if (!AllowSlide) disabled |= MovementCapability.Slide;
                if (!AllowVault) disabled |= MovementCapability.Vault;
                return disabled;
            }
        }

        /// <summary>
        /// Recombines every registered modifier. Called automatically before states run each update
        /// and each physics step, so it rarely needs to be called by hand.
        /// </summary>
        public void EvaluateMovementModifiers()
        {
            CharacterMovementModifiers combined = CharacterMovementModifiers.Unrestricted;
            combined.Block(DisabledAbilities);

            // Walk backwards so a modifier whose component was destroyed can be dropped in the same
            // pass. Leaving it registered would freeze the character at whatever it last asked for.
            for (int i = _movementModifiers.Count - 1; i >= 0; i--)
            {
                ICharacterMovementModifier modifier = _movementModifiers[i];
                if (modifier == null || (modifier is Object unityModifier && !unityModifier))
                {
                    _movementModifiers.RemoveAt(i);
                    continue;
                }

                modifier.ApplyMovementModifiers(ref combined);
            }

            _activeModifiers = combined;
        }
    }
}
