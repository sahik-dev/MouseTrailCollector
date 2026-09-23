namespace CharacterMovement
{
    /// <summary>
    /// How the sprint input is interpreted.
    /// </summary>
    public enum SprintActivationMode
    {
        /// <summary>Sprint only while the input is held. The common default for action games.</summary>
        Hold = 0,

        /// <summary>
        /// A press switches sprinting on and off. Releasing the movement input also ends it, so the
        /// character does not silently sprint again the next time the player moves.
        /// </summary>
        Toggle = 1
    }
}
