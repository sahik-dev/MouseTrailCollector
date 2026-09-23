namespace CharacterMovement
{
    /// <summary>
    /// Shared base for every <see cref="PlayerController"/> state.
    /// States hold the controller reference here instead of inheriting it from another concrete
    /// state, so an airborne or transient state is never mistaken for a ground locomotion state.
    /// </summary>
    public abstract class PlayerStateBase : State
    {
        protected readonly PlayerController _playerController;

        protected PlayerStateBase(PlayerController playerController)
        {
            _playerController = playerController;
        }
    }
}
