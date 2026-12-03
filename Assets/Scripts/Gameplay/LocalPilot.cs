using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    // Only the chosen seats survive scene loads. Gameplay state lives on each submarine.
    internal static class CrewSetup
    {
        internal static int First = -1, Second = -1;
        internal static void Select(int first, int second) { First = first; Second = second; }
        internal static Gamepad Device(int id)
        {
            foreach (var pad in Gamepad.all) if (pad.deviceId == id) return pad;
            return null;
        }
    }

    [DefaultExecutionOrder(-50)]
    public sealed class LocalPilot : MonoBehaviour
    {
        internal int Seat, DeviceId = -1;
        internal LocalPilot Partner;
        [SerializeField, Min(.5f)] private float rescueDistance = 2.25f;
        internal PlayerHealth Health;
        internal SubmarineGathering Tools;
        internal bool UsingPad => DeviceId >= 0;
        internal Gamepad Pad => CrewSetup.Device(DeviceId);
        internal bool InventoryHeld => UsingPad ? Pad?.buttonNorth.isPressed == true : Keyboard.current?.tabKey.isPressed == true;
        internal string UseLabel => UsingPad ? "A" : "E";
        private int usedFrame = -1;
        internal bool TakeUse()
        {
            if (usedFrame == Time.frameCount || !(UsingPad ? Pad?.buttonSouth.wasPressedThisFrame == true :
                Keyboard.current?.eKey.wasPressedThisFrame == true)) return false;
            usedFrame = Time.frameCount;
            return true;
        }

        private void Awake() => Health = GetComponent<PlayerHealth>();
        private void Update()
        {
            if (Partner != null && Health.IsAlive && !Partner.Health.IsAlive && Time.timeScale > 0f &&
                (transform.position - Partner.transform.position).sqrMagnitude < rescueDistance * rescueDistance && GetComponent<PlayerController>().enabled && TakeUse()) Partner.Health.Revive();
            if (Seat == 1 && (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                Mouse.current?.leftButton.wasPressedThisFrame == true))
            {
                AssignDevice(-1);
                return;
            }
            if (UsingPad && Pad == null && Seat == 1) AssignDevice(-1);
            if (Pad != null) return;
            foreach (var pad in Gamepad.all)
            {
                if (Partner != null && (pad.deviceId == Partner.DeviceId ||
                    (Seat == 1 && Partner.Pad == null))) continue;
                if (Seat == 2 || pad.leftStick.ReadValue().sqrMagnitude > .04f ||
                    pad.rightStick.ReadValue().sqrMagnitude > .04f || pad.rightTrigger.isPressed ||
                    pad.buttonSouth.wasPressedThisFrame || pad.dpad.ReadValue().sqrMagnitude > .25f || pad.buttonNorth.wasPressedThisFrame)
                {
                    AssignDevice(pad.deviceId);
                    break;
                }
            }
        }

        private void AssignDevice(int id)
        {
            DeviceId = id;
            if (Seat == 2) CrewSetup.Second = id;
            else CrewSetup.First = id;
        }
        private void OnGUI()
        {
            if (Partner != null && !Health.IsAlive && Time.timeScale > 0)
                GUI.Box(new Rect(Seat == 1 ? 12 : Screen.width - 245, Screen.height * .65f, 232, 30),
                    $"J{Seat} averiado · Rescate [{Partner.UseLabel}]");
            if (UsingPad && Pad == null)
                GUI.Box(new Rect(12, Screen.height / 2 + Seat * 30, 360, 28), $"J{Seat} · Conecta un mando");
        }
    }
}
