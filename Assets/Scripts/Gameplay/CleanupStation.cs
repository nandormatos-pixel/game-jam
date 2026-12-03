using OceanDungeon.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    internal enum CleanupTask { RescueFish, RepairPipe, Sonar, Filter, RescueDolphin, RescueTurtle }

    [DefaultExecutionOrder(100)]
    internal sealed class CleanupStation : MonoBehaviour
    {
        private const float InteractionRange = 2f;

        private CleanupTask task;
        private PlayerHealth player;
        private GameMenu menu;
        private SubmarineGathering gathering;
        private SpriteRenderer visual;
        private Sprite[] frames;
        private Sprite sealedPipe;
        private float completedAt, opacity = 1f;
        private int idleFrame;
        private bool completed;
        private GUIStyle label;
        internal event System.Action Completed;

        public void Configure(CleanupTask taskType, PlayerHealth submarine, GameMenu gameMenu, SubmarineGathering tools,
            Sprite[] idleAndResultFrames, Sprite repairedPipe)
        {
            task = taskType;
            player = submarine;
            menu = gameMenu;
            gathering = tools;
            frames = idleAndResultFrames;
            sealedPipe = repairedPipe;
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sortingOrder = 11;
            if (frames.Length > 0) visual.sprite = frames[0];
        }

        private Vector2 AccessPoint => (Vector2)transform.position +
            Vector2.up * (task == CleanupTask.RepairPipe ? .85f : 0f);

        private PlayerHealth initiator;
        private void Update()
        {
            AnimateStation();
            if (completed || player == null || Time.timeScale <= 0 || CleanupMinigame.Active) return;
            initiator = Eligible(player) ? player : null;
            var partner = player.Partner;
            bool partnerNear = Eligible(partner);
            if (initiator != null && Interact(initiator)) StartTask(initiator);
            else if (partnerNear && Interact(partner)) StartTask(partner);
            else if (initiator == null && partnerNear) initiator = partner;
        }

        private bool Eligible(PlayerHealth candidate)
        {
            if (candidate == null || !candidate.IsAlive ||
                ((Vector2)candidate.transform.position - AccessPoint).sqrMagnitude > InteractionRange * InteractionRange) return false;
            var tools = candidate.GetComponent<LocalPilot>()?.Tools ?? gathering;
            return tools == null || (!tools.IsDrilling && tools.NearbyOre == null);
        }
        private static bool Interact(PlayerHealth candidate) =>
            candidate.GetComponent<LocalPilot>()?.TakeUse() ?? ExpeditionInteraction.Take();
        private void StartTask(PlayerHealth candidate)
        {
            CleanupMinigame.Open(task, gameObject.scene, menu, candidate.GetComponent<PlayerController>(),
                candidate.GetComponent<PlayerCombat>(), Complete);
        }

        private void Complete()
        {
            completed = true;
            completedAt = Time.time;
            Completed?.Invoke();
        }

        private void AnimateStation()
        {
            if (visual == null) return;
            bool rescue = task is CleanupTask.RescueFish or CleanupTask.Sonar or CleanupTask.RescueDolphin or CleanupTask.RescueTurtle;
            if (!completed)
            {
                int frameCount = task is CleanupTask.RescueDolphin or CleanupTask.RescueTurtle ? Mathf.Min(2, frames.Length)
                    : rescue ? Mathf.Min(4, frames.Length) : frames.Length;
                if (frameCount > 0)
                {
                    idleFrame = Mathf.FloorToInt(Time.time * 6f) % frameCount;
                    visual.sprite = frames[idleFrame];
                }
                return;
            }

            float elapsed = Time.time - completedAt;
            int frame = Mathf.FloorToInt(elapsed * 10f);
            if (rescue && frames.Length > 0)
                visual.sprite = frames[Mathf.Min(frames.Length - 1, idleFrame + frame)];
            else if (frames.Length > 0 && frame <= idleFrame)
                visual.sprite = frames[idleFrame - frame];
            else if (sealedPipe != null)
                visual.sprite = sealedPipe;

            float hold = (rescue ? Mathf.Max(0, frames.Length - 1 - idleFrame) : idleFrame + 1) * .1f + .48f;
            opacity = 1f - Mathf.Clamp01((elapsed - hold) / .60f);
            visual.color = new Color(1f, 1f, 1f, opacity);
            if (opacity <= 0f) Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (completed || initiator == null || CleanupMinigame.Active || Time.timeScale <= 0 || Camera.main == null) return;

            Vector2 hover = AccessPoint + Vector2.up * 1.95f;
            Vector3 point = Camera.main.WorldToScreenPoint(hover);
            if (point.z <= 0f || point.x < 0f || point.x > Screen.width ||
                point.y < 0f || point.y > Screen.height) return;

            label ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 18
            };
            var border = new Rect(point.x - 15f, Screen.height - point.y - 15f, 30f, 30f);
            ExpeditionUiArt.Plate(border);
            label.normal.textColor = ExpeditionUiArt.Brass;
            GUI.Label(border, initiator.GetComponent<LocalPilot>()?.UseLabel ?? "E", label);
        }
    }
}
