using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    public sealed class SubmarineGathering : MonoBehaviour
    {
        internal const int HitsRequired = 3;
        internal const float WindowStart = .38f;
        internal const float WindowEnd = .62f;
        private const float DrillReach = 1.5f;
        private const float NetReach = 1.35f;
        private readonly List<OreVein> veins = new();
        private readonly List<ResourcePickup> pickups = new();
        private DungeonWorld world;
        private PlayerHealth health;
        private LocalPilot pilot;
        private ResourceInventory inventory;
        private SpriteRenderer tool;
        private OreVein target;
        private float drillStart;
        private float netStart = float.NegativeInfinity;
        private Vector2 netDirection;
        private float feedbackUntil;
        private bool successfulStrike;

        public OreVein NearbyOre { get; private set; }
        public bool ScrapInReach { get; private set; }
        internal OreVein DrilledVein => target;
        public bool IsDrilling => target != null;
        public int Hits { get; private set; }
        public float Cursor => Mathf.PingPong((Time.time - drillStart) * 1.35f, 1f);
        public string StrikeFeedback => Time.time < feedbackUntil
            ? (successfulStrike ? "¡Bien!" : "Fuera de zona") : "";

        internal void Configure(DungeonWorld dungeon, PlayerHealth player, ResourceInventory stock)
        {
            world = dungeon;
            health = player;
            pilot = player.GetComponent<LocalPilot>();
            inventory = stock;
            var attachment = new GameObject("Herramienta de recolección");
            attachment.transform.SetParent(player.transform, false);
            tool = attachment.AddComponent<SpriteRenderer>();
            tool.sortingOrder = 9;
        }

        private void Update()
        {
            if (world == null || world.CurrentRoom == null || !health.IsAlive || !health.GetComponent<PlayerController>().enabled || Time.timeScale <= 0f)
            {
                ClearDrill();
                if (tool != null) tool.enabled = false;
                return;
            }

            Vector2 player = health.transform.position;
            var room = world.CurrentRoom.Content;
            room.GetComponentsInChildren(false, veins);
            room.GetComponentsInChildren(false, pickups);

            NearbyOre = null;
            float closest = DrillReach * DrillReach;
            foreach (var vein in veins)
            {
                float distance = (vein.DrillPoint - player).sqrMagnitude;
                if (distance > closest || pilot?.Partner?.Tools?.target == vein) continue;
                closest = distance;
                NearbyOre = vein;
            }

            ResourcePickup scrap = null;
            closest = NetReach * NetReach;
            foreach (var pickup in pickups)
            {
                if (!pickup.NeedsNet) continue;
                float distance = ((Vector2)pickup.transform.position - player).sqrMagnitude;
                if (distance > closest) continue;
                closest = distance;
                scrap = pickup;
            }
            ScrapInReach = scrap != null;

            if (target == null || !target.isActiveAndEnabled ||
                (target.DrillPoint - player).sqrMagnitude > DrillReach * DrillReach)
                ClearDrill();

            var keyboard = Keyboard.current;
            if (target != null && (pilot?.UsingPad == true ? pilot.Pad?.buttonEast.wasPressedThisFrame == true :
                keyboard?.escapeKey.wasPressedThisFrame == true))
            {
                ClearDrill();
                return;
            }
            if ((NearbyOre != null || target != null) && (pilot != null ? pilot.TakeUse() : ExpeditionInteraction.Take()))
                UseDrill();
            if (scrap != null && (pilot?.UsingPad == true ? pilot.TakeUse() : keyboard?.fKey.wasPressedThisFrame == true))
            {
                Vector2 direction = ((Vector2)scrap.transform.position - player).normalized;
                if (scrap.TryCollect(inventory))
                {
                    GameplayAudio.Play("Net");
                    netStart = Time.time;
                    netDirection = direction.sqrMagnitude > 0f ? direction : Vector2.right;
                    ClearDrill();
                }
            }

            if (target != null)
            {
                Vector2 direction = (target.DrillPoint - player).normalized;
                if (direction.sqrMagnitude < .01f)
                    direction = target.transform.position.x < player.x ? Vector2.left : Vector2.right;
                DrawTool(GatheringArt.Tool(false), direction, (int)(Time.time * 14f), .82f);
            }
            else if (Time.time - netStart < .42f)
                DrawTool(GatheringArt.Tool(true), netDirection, (int)((Time.time - netStart) * 10f), .72f);
            else
                tool.enabled = false;
        }

        private void UseDrill()
        {
            if (target == null)
            {
                target = NearbyOre;
                drillStart = Time.time;
                return;
            }

            float cursor = Cursor;
            successfulStrike = cursor >= WindowStart && cursor <= WindowEnd;
            feedbackUntil = Time.time + .65f;
            if (!successfulStrike)
                return;

            Hits = Mathf.Min(HitsRequired, Hits + 1);
            drillStart = Time.time;
            if (Hits == HitsRequired && target.TryBreak())
                ClearDrill();
        }

        private void OnDisable() => ClearDrill();

        private void ClearDrill()
        {
            target = null;
            Hits = 0;
            feedbackUntil = 0f;
        }

        private void DrawTool(Sprite[] frames, Vector2 direction, int frame, float reach)
        {
            tool.enabled = frames.Length > 0;
            if (!tool.enabled) return;
            tool.sprite = frames[frame % frames.Length];
            tool.transform.localPosition = direction * reach;
            tool.transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            tool.flipY = direction.x < 0f;
        }
    }
}
