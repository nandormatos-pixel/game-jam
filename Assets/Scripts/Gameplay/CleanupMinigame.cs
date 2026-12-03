using System;
using System.Collections;
using OceanDungeon.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ODS14.Gameplay
{
    internal sealed class CleanupMinigame : MonoBehaviour
    {
        private const int CodeLength = 6;
        private const float CodeTime = 5f;
        private static readonly Key[] Digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] Keypad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        private static readonly float[] ValveCenters = { .30f, .69f, .46f };
        private static readonly float[] ValveWidths = { .20f, .15f, .11f };
        private static readonly Color Navy = new(.025f, .075f, .12f);
        private static readonly Color Muted = new(.68f, .80f, .86f);
        private static readonly Color Aqua = new(.40f, .90f, .96f);
        private static readonly Color Amber = new(1f, .72f, .36f);
        private static readonly Color Green = new(.41f, .92f, .64f);

        internal static CleanupMinigame Active;
        private LocalPilot pilot;
        private PlayerController owner;
        private int selectedDigit;
        private float nextDigit;
        private bool PadMode => pilot?.UsingPad == true;
        private float Limit => PadMode ? 18f : CodeTime;
        private CleanupTask task;
        private Scene level;
        private Behaviour[] suspended;
        private Action onSuccess;
        private float previousTimeScale;
        private float valveStarted;
        private double codeDeadline;
        private int step;
        private string code;
        private string feedback;
        private Phase phase;
        private bool closing, filling;
        private GUIStyle heading, copy, cell;

        private enum Phase { Playing, Retry, Complete }

        private bool IsRescue => task is CleanupTask.RescueFish or CleanupTask.RescueDolphin or CleanupTask.RescueTurtle;
        private float ValvePosition => Mathf.PingPong((Time.unscaledTime - valveStarted) * (.58f + step * .14f), 1f);

        public static void Open(CleanupTask taskType, Scene levelScene, GameMenu menu,
            PlayerController controller, PlayerCombat combat, Action completed)
        {
            if (Active != null) return;
            var session = new GameObject("Minijuego").AddComponent<CleanupMinigame>();
            Active = session;
            session.owner = controller;
            session.pilot = controller.Pilot;
            controller.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            session.task = taskType;
            session.level = levelScene;
            session.onSuccess = completed;
            session.suspended = Array.FindAll(new Behaviour[] { menu, controller, combat }, behaviour => behaviour != null && behaviour.enabled);
            session.previousTimeScale = Time.timeScale;
            foreach (var behaviour in session.suspended)
                behaviour.enabled = false;
            if (session.pilot?.Partner == null) Time.timeScale = 0f;
            session.Begin();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (closing) return;
            if (owner == null || !owner.GetComponent<PlayerHealth>().IsAlive) { StartCoroutine(Close(false)); return; }
            var pad = pilot?.Pad;
            if (PadMode && pad == null || !PadMode && keyboard == null) return;
            bool confirm = PadMode ? pad.buttonSouth.wasPressedThisFrame : keyboard.spaceKey.wasPressedThisFrame;

            if (PadMode ? pad.buttonEast.wasPressedThisFrame : keyboard.escapeKey.wasPressedThisFrame)
            {
                StartCoroutine(Close(false));
                return;
            }

            if (phase == Phase.Retry)
            {
                if (pilot?.TakeUse() ?? ExpeditionInteraction.Take())
                    Begin();
                return;
            }

            if (task == CleanupTask.Sonar)
            {
                bool left = PadMode ? pad.dpad.left.wasPressedThisFrame : keyboard.leftArrowKey.wasPressedThisFrame;
                bool right = PadMode ? pad.dpad.right.wasPressedThisFrame : keyboard.rightArrowKey.wasPressedThisFrame;
                if (left || right)
                {
                    if (left == (step != 1)) { if (++step == 3) Complete(); }
                    else step = 0;
                }
                return;
            }
            if (task == CleanupTask.Filter)
            {
                if (confirm)
                {
                    valveStarted = Time.unscaledTime;
                    filling = true;
                }
                if (filling && (PadMode ? pad.buttonSouth.wasReleasedThisFrame : keyboard.spaceKey.wasReleasedThisFrame))
                {
                    filling = false;
                    float held = Time.unscaledTime - valveStarted;
                    if (held >= .7f && held <= 1.3f) Complete();
                    else feedback = "Ajusta la presión";
                }
                return;
            }
            if (IsRescue)
            {
                if (Time.unscaledTimeAsDouble >= codeDeadline)
                {
                    phase = Phase.Retry;
                    return;
                }
                if (PadMode)
                {
                    Vector2 direction = pad.dpad.ReadValue() + pad.leftStick.ReadValue();
                    int move = Mathf.Abs(direction.x) > .5f ? (direction.x > 0 ? 1 : -1) : 0;
                    if (move == 0) nextDigit = 0;
                    else if (Time.unscaledTime >= nextDigit)
                    {
                        selectedDigit = (selectedDigit + move + 10) % 10;
                        nextDigit = Time.unscaledTime + .15f;
                    }
                    if (confirm) EnterDigit(selectedDigit);
                    if (pad.buttonWest.wasPressedThisFrame) step = Mathf.Max(0, step - 1);
                    return;
                }
                for (int digit = 0; digit < Digits.Length; digit++)
                {
                    if (!keyboard[Digits[digit]].wasPressedThisFrame && !keyboard[Keypad[digit]].wasPressedThisFrame)
                        continue;
                    EnterDigit(digit);
                    break;
                }
            }
            else if (confirm)
            {
                SealValve();
            }
        }

        private void Begin()
        {
            phase = Phase.Playing;
            feedback = null;
            step = 0;
            valveStarted = Time.unscaledTime;
            if (!IsRescue) return;

            code = UnityEngine.Random.Range(0, (int)Mathf.Pow(10, CodeLength)).ToString($"D{CodeLength}");
            codeDeadline = Time.unscaledTimeAsDouble + Limit;
        }

        private void EnterDigit(int digit)
        {
            if (digit != code[step] - '0')
            {
                step = 0;
                feedback = "Código incorrecto";
                return;
            }
            feedback = null;
            if (++step == CodeLength) Complete();
        }

        private void SealValve()
        {
            float distance = Mathf.Abs(ValvePosition - ValveCenters[step]);
            if (distance <= ValveWidths[step] * .5f)
            {
                step++;
                feedback = null;
                valveStarted = Time.unscaledTime;
                if (step == ValveCenters.Length) Complete();
            }
            else
            {
                feedback = "Fuera de zona";
            }
        }

        private void Complete()
        {
            phase = Phase.Complete;
            StartCoroutine(Close(true));
        }

        private IEnumerator Close(bool success)
        {
            closing = true;
            // Keep the pause menu disabled until the Escape press has been consumed.
            if (success) yield return new WaitForSecondsRealtime(.35f);
            else yield return null;
            if (success && owner != null && owner.GetComponent<PlayerHealth>().IsAlive) onSuccess?.Invoke();

            RestoreLevel();
            Destroy(gameObject);
        }

        internal void Abandon()
        {
            closing = true;
            StopAllCoroutines();
            if (suspended != null) RestoreLevel();
            Destroy(gameObject);
        }
        private void OnDestroy()
        {
            if (suspended != null && level.isLoaded) RestoreLevel();
        }

        private void RestoreLevel()
        {
            if (pilot?.Partner == null) Time.timeScale = previousTimeScale;
            foreach (var behaviour in suspended)
            {
                if (behaviour is PlayerCombat combat) combat.SuppressUntilRelease();
                if (behaviour != null) behaviour.enabled = true;
            }
            suspended = null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            heading ??= MakeStyle(24, FontStyle.Bold, Color.white);
            copy ??= MakeStyle(14, FontStyle.Normal, Muted);
            cell ??= MakeStyle(20, FontStyle.Bold, Navy);

            int oldDepth = GUI.depth;
            GUI.depth = -100;
            const float width = 490f;
            const float height = 240f;
            float scale = Mathf.Min(pilot?.Partner == null ? 1.12f : .85f, Mathf.Min(Screen.width * .92f / width, Screen.height * .76f / height));
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - width * scale) / 2, pilot?.Partner == null ? (Screen.height - height * scale) / 2 : Screen.height - height * scale - 12),
                Quaternion.identity, new Vector3(scale, scale, 1));
            ExpeditionUiArt.Plate(new Rect(0, 0, width, height));
            ExpeditionUiArt.Icon(new Rect(34, 26, 42, 38), IsRescue ? InterfaceIcon.Fish : InterfaceIcon.Valve);
            GUI.Label(new Rect(84, 23, width - 168, 42), task switch { CleanupTask.Sonar => "Rastreo acústico", CleanupTask.Filter => "Purgar filtro",
                CleanupTask.RescueFish => "Rescate", CleanupTask.RescueDolphin => "Rescate del delfín",
                CleanupTask.RescueTurtle => "Rescate de la tortuga", _ => "Válvulas" }, heading);
            Fill(new Rect(32, 69, width - 64, 2), IsRescue ? Aqua : Amber);

            if (phase == Phase.Complete)
            {
                Fill(new Rect(158, 98, 174, 50), Green);
                GUI.Label(new Rect(158, 98, 174, 50), "Listo", cell);
            }
            else if (phase == Phase.Playing)
            {
                if (task == CleanupTask.Sonar)
                    GUI.Label(new Rect(40, 94, width - 80, 50), $"{step + 1}/3    {(step == 1 ? "Derecha  →" : "←  Izquierda")}", heading);
                else if (task == CleanupTask.Filter)
                {
                    GUI.Label(new Rect(34, 80, 422, 28), PadMode ? "Mantén A y suelta en verde" : "Mantén Espacio y suelta en verde", copy);
                    Fill(new Rect(70, 122, 350, 18), Navy);
                    Fill(new Rect(192.5f, 122, 105, 18), Green);
                    float pressure = filling ?
                        Mathf.Clamp01((Time.unscaledTime - valveStarted) / 2f) : 0f;
                    Fill(new Rect(70 + 350 * pressure, 117, 4, 28), Amber);
                }
                else if (IsRescue) DrawNet(width);
                else DrawPipe();
                GUI.Label(new Rect(38, 170, width - 76, 22), PadMode && IsRescue ? $"◀   {DigitStrip()}   ▶    A · introducir    X · borrar" : feedback ?? "", copy);
            }
            else
            {
                string prompt = phase == Phase.Retry ? "Tiempo agotado" :
                    IsRescue ? $"{CodeLength} dígitos · {CodeTime:0} s" : "Detén la aguja en verde";
                GUI.Label(new Rect(40, 92, width - 80, 35), prompt, copy);
                Fill(new Rect(188, 134, 114, 38), IsRescue ? Aqua : Amber);
                GUI.Label(new Rect(188, 134, 114, 38), pilot?.UseLabel ?? "E", cell);
            }
            if (phase != Phase.Complete) GUI.Label(new Rect(38, 195, width - 76, 20), PadMode ? "B · cancelar" : "Esc", copy);

            GUI.matrix = oldMatrix;
            GUI.depth = oldDepth;
        }

        private string DigitStrip()
        {
            string digits = "0 1 2 3 4 5 6 7 8 9";
            return digits.Replace(selectedDigit.ToString(), $"[{selectedDigit}]");
        }

        private void DrawNet(float width)
        {
            float seconds = Mathf.Max(0f, (float)(codeDeadline - Time.unscaledTimeAsDouble));
            GUI.Label(new Rect(32, 76, 426, 22), $"{seconds:0.0} s", copy);
            const float stride = 48f;
            const float cellWidth = 44f;
            float firstCell = (width - (stride * (CodeLength - 1) + cellWidth)) * .5f;
            for (int index = 0; index < CodeLength; index++)
            {
                var rect = new Rect(firstCell + stride * index, 104, cellWidth, 43);
                Fill(rect, index < step ? Green : index == step ? Aqua : Muted);
                GUI.Label(rect, code[index].ToString(), cell);
            }
            Fill(new Rect(55, 156, 380, 5), Navy);
            Fill(new Rect(55, 156, 380 * (seconds / Limit), 5), seconds < 1.5f ? Amber : Aqua);
        }

        private void DrawPipe()
        {
            GUI.Label(new Rect(32, 76, 426, 22), $"{(PadMode ? "A" : "Espacio")}  ·  {step + 1}/{ValveCenters.Length}", copy);

            const float left = 51f;
            const float width = 388f;
            float target = ValveCenters[step] - ValveWidths[step] * .5f;
            Fill(new Rect(left, 113, width, 23), Navy);
            Fill(new Rect(left + width * target, 113, width * ValveWidths[step], 23), Green);
            Fill(new Rect(left + width * ValvePosition - 3, 107, 6, 35), Amber);
        }

        private static GUIStyle MakeStyle(int size, FontStyle fontStyle, Color color) => new(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = size,
            fontStyle = fontStyle,
            wordWrap = true,
            normal = { textColor = color }
        };

        internal static void Fill(Rect rect, Color color) => ExpeditionUiArt.Fill(rect, color);
    }
}
