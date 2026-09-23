using UnityEngine;

namespace CharacterMovement
{
    public abstract class SkillModule : MonoBehaviour
    {
        protected PlayerController PlayerController { get; private set; }

        internal void Initialize(PlayerController controller)
        {
            PlayerController = controller;
            OnInitialize();
        }

        internal void Cleanup()
        {
            OnCleanup();
        }

        protected virtual void OnInitialize() { }
        protected virtual void OnCleanup() { }
        public virtual void UpdateModule(float deltaTime) { }
        public virtual void FixedUpdateModule(float deltaTime) { }
    }
}
