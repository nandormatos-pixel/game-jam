using System;
using System.Collections;
using OceanDungeon.World;
using UnityEngine;
using static ODS14.Gameplay.ExpeditionUiArt;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DungeonWorld))]
    internal sealed class RoomTransitionArt : MonoBehaviour, IRoomTransition
    {
        private const float CloseSeconds = .16f;
        private const float OpenSeconds = .25f;
        private const float FadeSeconds = .46f;
        private const float DarkAmbient = .42f;
        private static readonly Color Steel = new Color32(20, 32, 39, 255);

        private DungeonWorld world;
        private SurfaceRoomArt environment;
        private Vector2Int direction;
        private float stroke, blackout;
        private float floorReveal = float.NegativeInfinity;
        private bool shutter, opening;

        private void OnEnable()
        {
            world = GetComponent<DungeonWorld>();
            environment = GetComponent<SurfaceRoomArt>();
            world.RoomTransition = this;
            world.FloorStarted += RevealFloor;
        }

        private void OnDisable()
        {
            if (ReferenceEquals(world.RoomTransition, this)) world.RoomTransition = null;
            world.FloorStarted -= RevealFloor;
            shutter = false;
            blackout = 0f;
            floorReveal = float.NegativeInfinity;
        }

        private bool IsDark(int floor) => environment != null && environment.AmbientForFloor(floor) <= DarkAmbient;

        private void RevealFloor(FloorContext floor)
        {
            if (IsDark(floor.Floor)) floorReveal = Time.unscaledTime;
        }

        public IEnumerator Play(Vector2Int move, int floor, Action enter)
        {
            direction = move;
            opening = false;
            stroke = 0f;
            shutter = true;
            floorReveal = float.NegativeInfinity;
            float start = Time.unscaledTime;
            while (isActiveAndEnabled && Time.unscaledTime - start < CloseSeconds)
            {
                stroke = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - start) / CloseSeconds);
                yield return null;
            }

            stroke = 1f;
            bool dark = IsDark(floor);
            if (dark) blackout = 1f;
            enter();
            // Keep the doorway covered for the first rendered frame in the destination.
            yield return null;

            shutter = !dark && isActiveAndEnabled;
            opening = true;
            start = Time.unscaledTime;
            float duration = dark ? FadeSeconds : OpenSeconds;
            while (isActiveAndEnabled && Time.unscaledTime - start < duration)
            {
                float remaining = 1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - start) / duration);
                if (dark) blackout = remaining;
                else stroke = remaining;
                yield return null;
            }
            blackout = 0f;
            shutter = false;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            int depth = GUI.depth;
            GUI.depth = -1000;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            if (shutter && blackout == 0f) DrawShutter(screen);
            float floorAlpha = 1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - floorReveal) / FadeSeconds);
            float alpha = Mathf.Max(blackout, floorAlpha);
            if (alpha > 0f) Fill(screen, new Color(0f, 0f, 0f, alpha));
            GUI.depth = depth;
        }

        private void DrawShutter(Rect screen)
        {
            bool vertical = direction.y != 0;
            bool highEdge = direction.x > 0 || direction.y < 0;
            if (opening) highEdge = !highEdge;
            float extent = Mathf.Ceil((vertical ? screen.height : screen.width) * stroke);
            var panel = vertical
                ? new Rect(0, highEdge ? screen.height - extent : 0, screen.width, extent)
                : new Rect(highEdge ? screen.width - extent : 0, 0, extent, screen.height);
            Fill(panel, Steel);
            float lip = Mathf.Min(extent, 9f);
            var seam = vertical
                ? new Rect(0, highEdge ? panel.yMin : panel.yMax - lip, panel.width, lip)
                : new Rect(highEdge ? panel.xMin : panel.xMax - lip, 0, lip, panel.height);
            Fill(seam, Ink);
            if (lip < 8f) return;
            float length = vertical ? seam.width : seam.height;
            for (float offset = 20f; offset < length - 6f; offset += 34f)
                Fill(vertical ? new Rect(offset, seam.y + 3f, 7f, 3f)
                    : new Rect(seam.x + 3f, offset, 3f, 7f), Brass);
        }
    }
}
