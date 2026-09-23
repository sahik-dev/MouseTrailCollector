using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement
{
    public abstract class InputMode
    {
        public abstract string ModeName { get; }

        public virtual bool SuspendsCoreMovement => false;

        protected InputActionAsset[] InputAssets { get; private set; }

        internal void Activate(InputActionAsset[] assets)
        {
            InputAssets = assets;
            OnActivate();
        }

        internal void Deactivate()
        {
            OnDeactivate();
        }

        protected virtual void OnActivate() { }
        protected virtual void OnDeactivate() { }

        protected InputActionMap FindMap(string mapName)
        {
            if (InputAssets == null)
                return null;

            foreach (InputActionAsset asset in InputAssets)
            {
                InputActionMap map = asset?.FindActionMap(mapName, throwIfNotFound: false);
                if (map != null)
                    return map;
            }

            Debug.LogWarning($"[{GetType().Name}] Action map '{mapName}' not found.");
            return null;
        }
    }
}
