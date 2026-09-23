using UnityEngine;
using UnityEngine.InputSystem;

namespace CharacterMovement
{
    public abstract class InputExtensionModule : MonoBehaviour
    {
        protected InputActionAsset[] InputAssets { get; private set; }

        internal void EnableActions(InputActionAsset[] assets)
        {
            InputAssets = assets;
            OnActionsEnabled();
        }

        internal void DisableActions()
        {
            OnActionsDisabled();
        }

        internal void Suspend()
        {
            OnActionsSuspended();
        }

        internal void Resume()
        {
            OnActionsResumed();
        }

        protected InputActionMap FindMap(string mapName)
        {
            if (InputAssets == null)
                return null;

            InputActionMap firstMatch = null;
            int matchCount = 0;

            foreach (InputActionAsset asset in InputAssets)
            {
                InputActionMap map = asset?.FindActionMap(mapName, throwIfNotFound: false);
                if (map == null)
                    continue;

                matchCount++;
                if (firstMatch == null)
                {
                    firstMatch = map;
                    continue;
                }

                if (matchCount == 2)
                    Debug.LogWarning($"[{GetType().Name}] Multiple action maps named '{mapName}' were found. Using the first match.");
            }

            if (firstMatch == null)
                Debug.LogWarning($"[{GetType().Name}] Action map '{mapName}' not found.");

            return firstMatch;
        }

        protected abstract void OnActionsEnabled();
        protected abstract void OnActionsDisabled();
        protected virtual void OnActionsSuspended() { }
        protected virtual void OnActionsResumed() { }
    }
}
