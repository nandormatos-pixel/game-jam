using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    internal static class ExpeditionInteraction
    {
        private static int usedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => usedFrame = -1;

        internal static bool Take()
        {
            var action = InputSystem.actions?.FindAction("Player/Interact");
            bool pressed = action != null && action.enabled ? action.WasPressedThisFrame() :
                Keyboard.current?.eKey.wasPressedThisFrame == true;
            if (!pressed || usedFrame == Time.frameCount) return false;
            usedFrame = Time.frameCount;
            return true;
        }
    }
}
