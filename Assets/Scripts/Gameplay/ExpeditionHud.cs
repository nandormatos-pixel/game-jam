using OceanDungeon.World;
using UnityEngine;
using static ODS14.Gameplay.ExpeditionUiArt;

namespace ODS14.Gameplay
{
    public sealed class ExpeditionHud : MonoBehaviour
    {
        private const float MapOuterWidth = 210f;
        private const float HealthScale = 2.5f * .75f;
        private const float CargoLeft = 144f;
        private const float HudMargin = 12f;
        private const float PollutionWidth = 174f;
        private const float PollutionHeight = 64f;
        private const float PollutionLabelHeight = 20f;
        private static readonly Color Panel = new(.03f, .09f, .12f, .83f);
        private static readonly Color MapPanel = new(.03f, .09f, .12f, .66f);
        private static readonly Color Border = new(.50f, .69f, .65f, .70f);
        private static readonly Color Track = new(.13f, .22f, .25f);
        private static readonly Color Green = new(.44f, .92f, .74f);
        private static readonly Vector2Int[] Connections = { Vector2Int.right, Vector2Int.up };
        private DungeonWorld world;
        private PlayerHealth health;
        private LocalPilot pilot;
        private ResourceInventory inventory;
        private ResourceDefinition[] materials;
        private SubmarineGathering gathering;
        private GUIStyle number;
        private Texture2D healthSheet;
        private Texture2D pollutionSheet;
        private RoomRestoration restoration;
        private FloorLayout mappedFloor;
        private Vector2Int mapMin, mapMax;
        private float preferredScale, cargoWidth;

        internal void Configure(DungeonWorld dungeon, PlayerHealth player, ResourceInventory stock,
            ResourceDefinition[] catalog, SubmarineGathering tools, float scale, RoomRestoration roomRestoration)
        {
            world = dungeon;
            health = player;
            pilot = player.GetComponent<LocalPilot>();
            inventory = stock;
            materials = catalog;
            gathering = tools;
            restoration = roomRestoration;
            preferredScale = scale;
            int slots = materials.Length;
            foreach (var item in materials)
                if (item.CanRefine) slots++;
            cargoWidth = Mathf.Max(185f, 12f + slots * 39f);
            healthSheet = Resources.Load<Texture2D>("InterfaceArt/Health");
            pollutionSheet = Resources.Load<Texture2D>("InterfaceArt/Pollution");
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || health == null || (!health.IsAlive && pilot?.Partner == null) ||
                Time.timeScale == 0f || world.Context == null || world.Finished)
                return;

            number ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(.91f, .98f, .97f) }
            };
            float statusWidth = CargoLeft + cargoWidth;
            if (healthSheet == null) statusWidth = Mathf.Max(statusWidth, 185f * HealthScale);
            float scale = Mathf.Min(preferredScale,
                Mathf.Min(Screen.width / (statusWidth + MapOuterWidth + HudMargin), Screen.height / 400f));
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * original;
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            if (pilot?.Seat == 2)
            {
                GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(0, 64f));
                DrawStatus();
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * original;
                DrawPrompt(width, height - 100);
                GUI.matrix = original;
                return;
            }
            if (contact != null && contact.CurrentHealth > 0 && Time.time < contactUntil &&
                contact.gameObject.activeInHierarchy && Camera.main != null)
            {
                Vector3 point = Camera.main.WorldToScreenPoint(contact.transform.position + Vector3.up);
                var bar = new Rect(point.x / scale - 17, (Screen.height - point.y) / scale, 34, 4);
                Fill(bar, Track);
                bar.width *= (float)contact.CurrentHealth / contact.StartingHealth;
                Fill(bar, Brass);
            }
            DrawStatus();
            DrawPollution(height);
            DrawPrompt(width, height);
            DrawMap(width);
            GUI.matrix = original;
        }

        private void DrawPollution(float viewportHeight)
        {
            float fraction = restoration.PollutionRemaining;
            float y = viewportHeight - HudMargin - PollutionLabelHeight - PollutionHeight;
            var bar = new Rect(HudMargin, y, PollutionWidth, PollutionHeight);
            if (pollutionSheet != null)
            {
                int frame = Mathf.RoundToInt(fraction * 11f);
                const float topPadding = 33f;
                const float rowStride = 227f;
                const float cellHeight = 199f;
                float v = 1f - (topPadding + frame / 4 * rowStride + cellHeight) / pollutionSheet.height;
                GUI.DrawTextureWithTexCoords(bar, pollutionSheet,
                    new Rect(frame % 4 * .25f, v, .25f, cellHeight / pollutionSheet.height), true);
            }
            else
            {
                Fill(new Rect(bar.x, bar.y + 30f, bar.width, 11f), Track);
                Fill(new Rect(bar.x, bar.y + 30f, bar.width * fraction, 11f),
                    Color.Lerp(Green, new Color(.89f, .28f, .22f), fraction));
            }
        }

        private EnemyHealth contact;
        private float contactUntil;

        private void OnEnable() => EnemyHealth.Damaged += ShowContact;
        private void OnDisable() => EnemyHealth.Damaged -= ShowContact;
        private void ShowContact(EnemyHealth hit)
        {
            if (hit.TryGetComponent<DepthBoss>(out _) || hit.TryGetComponent<SubmarineBoss>(out _) ||
                hit.TryGetComponent<DiverBoss>(out _)) return;
            contact = hit;
            contactUntil = Time.time + 1.4f;
        }

        private void DrawStatus()
        {
            bool cargo = world.CurrentRoom?.Data.Locked != true || (pilot?.InventoryHeld ?? (UnityEngine.InputSystem.Keyboard.current?.tabKey.isPressed == true));
            float healthRatio = Mathf.Clamp01((float)health.CurrentHealth / health.MaxHealth);
            bool crew = pilot?.Partner != null;
            if (crew)
            {
                var plate = new Rect(HudMargin, HudMargin, CargoLeft - 2 * HudMargin, 55);
                Plate(plate);
                GUI.Label(new Rect(plate.x + 3, plate.y + 8, plate.width - 6, 22),
                    $"J{pilot.Seat}   {health.CurrentHealth}/{health.MaxHealth}", number);
                var gauge = new Rect(plate.x + 10, plate.y + 33, plate.width - 20, 8);
                Fill(gauge, Track);
                gauge.width *= healthRatio;
                Fill(gauge, healthRatio < .25f ? new Color(.94f,.35f,.29f) : pilot.Seat == 2 ? Brass : Green);
            }
            else if (healthSheet != null)
            {
                int frame = Mathf.Clamp(Mathf.RoundToInt((1f - healthRatio) * 43f), 0, 43);
                var bar = new Rect(0f, 0f, 48f * HealthScale, 80f * HealthScale);
                GUI.DrawTextureWithTexCoords(bar, healthSheet,
                    new Rect(frame % 6 / 6f, (7 - frame / 6) / 8f, 1f / 6f, 1f / 8f), true);
            }
            else
            {
                Plate(new Rect(0f, 0f, 185f * HealthScale, 31f * HealthScale));
                Icon(new Rect(8f * HealthScale, 5f * HealthScale, 23f * HealthScale, 23f * HealthScale), InterfaceIcon.Health);
                Fill(new Rect(38f * HealthScale, 11f * HealthScale, 83f * HealthScale, 8f * HealthScale), Track);
                Fill(new Rect(38f * HealthScale, 11f * HealthScale, 83f * HealthScale * healthRatio, 8f * HealthScale),
                    Color.Lerp(new Color(.94f, .35f, .29f), Green, healthRatio));
            }
            if (!cargo) return;
            float cargoTop = crew || healthSheet != null ? HudMargin : 100f;
            Plate(new Rect(CargoLeft, cargoTop, cargoWidth, 55));
            int slot = 0;
            foreach (var item in materials)
            {
                DrawStock(item, false, slot++, cargoTop);
                if (item.CanRefine)
                    DrawStock(item, true, slot++, cargoTop);
            }
        }

        private void DrawStock(ResourceDefinition item, bool refined, int slot, float cargoTop)
        {
            float x = CargoLeft + 6 + 39 * slot;
            float y = cargoTop - HudMargin;
            var sprites = GatheringArt.Material(refined ? item.RefinedSheet : item.PickupSheet);
            if (sprites.Length > 0)
                DrawSprite(new Rect(x + 5, y + 15, 28, 25), sprites[0]);
            else
                Fill(new Rect(x + 14, y + 21, 10, 10), item.PickupColor);
            GUI.Label(new Rect(x, y + 40, 38, 18), inventory.GetQuantity(item, refined).ToString(), number);
        }

        private void DrawMap(float viewportWidth)
        {
            var layout = world.Layout;
            if (layout == null || world.CurrentRoom == null)
                return;

            if (mappedFloor != layout)
            {
                mappedFloor = layout;
                mapMin = mapMax = Vector2Int.zero;
                foreach (var grid in layout.Rooms.Keys)
                {
                    mapMin = Vector2Int.Min(mapMin, grid);
                    mapMax = Vector2Int.Max(mapMax, grid);
                }
            }

            var frame = new Rect(viewportWidth - MapOuterWidth, 12, MapOuterWidth - 12, 138);
            Frame(frame, MapPanel);
            Fill(new Rect(frame.x, frame.y, frame.width, 2), Brass);
            Icon(new Rect(frame.x + 8, frame.y + 5, 21, 21), InterfaceIcon.Exit);
            GUI.Label(new Rect(frame.x + 29, frame.y + 3, 43, 24),
                $"{world.Context.Floor}/{world.TotalFloors}", number);
            Vector2Int dimensions = mapMax - mapMin + Vector2Int.one;
            float cell = Mathf.Min(23f, Mathf.Min(178f / dimensions.x, 99f / dimensions.y));
            var anchor = new Vector2(frame.center.x - dimensions.x * cell * .5f,
                frame.y + 31f + (99f - dimensions.y * cell) * .5f);
            Vector2 Position(Vector2Int point) => anchor + new Vector2(point.x - mapMin.x, mapMax.y - point.y) * cell;

            foreach (var entry in layout.Rooms)
            {
                Vector2 origin = Position(entry.Key);
                foreach (var direction in Connections)
                {
                    if (!layout.Rooms.TryGetValue(entry.Key + direction, out var next)) continue;
                    var path = direction.x != 0
                        ? new Rect(origin.x + cell * .5f, origin.y + cell * .43f, cell, cell * .14f)
                        : new Rect(origin.x + cell * .43f, origin.y - cell * .5f, cell * .14f, cell);
                    Fill(path, entry.Value.Visited || next.Visited ? Border : new Color(.32f, .53f, .59f, .44f));
                }
            }

            foreach (var entry in layout.Rooms)
            {
                Vector2 origin = Position(entry.Key);
                var room = entry.Value;
                bool current = room == world.CurrentRoom.Data;
                Color color = current ? Green : room.Kind == RoomKind.Exit ? new Color(.78f, .58f, .33f, .9f)
                    : room.Kind == RoomKind.Resource ? new Color(.55f, .53f, .74f, .84f)
                    : room.Visited ? new Color(.30f, .58f, .62f, .9f) : new Color(.20f, .36f, .43f, .85f);
                var marker = new Rect(origin.x + cell * .13f, origin.y + cell * .13f, cell * .74f, cell * .74f);
                Fill(marker, color);
                if (current || room.Kind == RoomKind.Exit)
                    Icon(marker, current ? InterfaceIcon.Submarine : InterfaceIcon.Exit);
            }
        }

        private void DrawPrompt(float viewportWidth, float viewportHeight)
        {
            bool drilling = gathering.IsDrilling;
            bool drillAvailable = drilling || gathering.NearbyOre != null;
            if (!drillAvailable && !gathering.ScrapInReach)
                return;

            float width = drilling ? 250f : 86f;
            float height = drilling ? 87f : 38f;
            float x = Mathf.Max(HudMargin * 2f + PollutionWidth, (viewportWidth - width) * .5f);
            var card = new Rect(x, viewportHeight - height - 13f, width, height);
            if (drilling) Plate(card);
            else Frame(card, Panel);

            Icon(new Rect(card.x + 9, card.y + 6, 28, 24), drillAvailable ? InterfaceIcon.Drill : InterfaceIcon.Net);
            GUI.Label(new Rect(card.x + 37, card.y + 5, drilling ? 75 : 35, 26),
                drilling ? $"{pilot?.UseLabel ?? "E"} · {gathering.Hits}/{SubmarineGathering.HitsRequired}" :
                drillAvailable ? pilot?.UseLabel ?? "E" : pilot?.UsingPad == true ? "A" : "F", number);
            if (!drilling) return;

            float left = card.x + 14f;
            float widthOfTrack = card.width - 28f;
            float y = card.y + 39f;
            Fill(new Rect(left, y, widthOfTrack, 10f), Track);
            Fill(new Rect(left + SubmarineGathering.WindowStart * widthOfTrack, y,
                (SubmarineGathering.WindowEnd - SubmarineGathering.WindowStart) * widthOfTrack, 10f), Green);
            Fill(new Rect(left + gathering.Cursor * widthOfTrack - 2f, y - 4f, 4f, 18f), Color.white);
            GUI.Label(new Rect(left, y + 17f, widthOfTrack, 23f), gathering.StrikeFeedback, number);
        }

        private static void Frame(Rect rect, Color color)
        {
            Fill(rect, color);
            Fill(new Rect(rect.x + 1, rect.y, rect.width - 2, 1), Border);
        }
    }
}
