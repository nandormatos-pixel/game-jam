using System;
using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(DungeonWorld))]
    [DisallowMultipleComponent]
    public sealed class SurfaceRoomArt : MonoBehaviour
    {
        [Header("Surface rooms")]
        [SerializeField] private Texture2D cove;
        [SerializeField] private Texture2D reef;
        [SerializeField] private Texture2D meadow;
        [SerializeField] private Texture2D shelf;
        [SerializeField] private Texture2D seagrass;
        [SerializeField] private Shader caustics;
        [SerializeField] private Camera roomCamera;
        [SerializeField] private Texture2D borderKelp;
        [SerializeField] private Shader vignette;
        [Header("Animated room backgrounds")]
        [SerializeField] private Texture2D[] floor1Scenes, floor2Scenes, floor3Scenes;

        [Header("Hazards")]
        [SerializeField] private Texture2D currentSheet;
        [SerializeField] private Texture2D toxicSheet;
        [SerializeField] private Texture2D ventSheet;
        [SerializeField] private Texture2D mineTexture;
        [SerializeField] private Texture2D netTexture;
        [SerializeField] private Texture2D toxicMistSheet, mineFloorOne, mineFloorTwo, mineFloorThree;
        [SerializeField] private Texture2D explosionFloorOne, explosionFloorTwo, explosionFloorThree;

        private readonly List<Sprite> generatedSprites = new();
        private DungeonWorld world;
        private Transform layers;
        private SpriteRenderer background;
        private SpriteRenderer plants;
        private SpriteRenderer lightPattern;
        private SpriteRenderer screenEdge;
        private Sprite kelpStrip;
        private Material lightMaterial;
        private Material edgeMaterial;
        [Header("Ambient light by floor (surface, industry, abyss)")]
        [SerializeField] private Vector3 ambientByFloor = new(.78f, .39f, .19f);
        internal float AmbientForFloor(int floor) => ambientByFloor[Mathf.Clamp(floor - 1, 0, 2)];
        private ExpeditionLighting lighting;
        private Sprite[] backgrounds, currentFrames, toxicFrames, ventFrames, mineFrames, netFrames;
        private Sprite[][][] floorScenes;
        private Sprite[][] depthMines;
        private Sprite[][] depthExplosions;
        private Sprite[] roomAnimation;
        private float roomAnimationStart;
        private Vector2 parallaxOffset;

        internal Sprite WorkshopBackdrop => background != null ? background.sprite : null;

        private void Awake()
        {
            if (!TryGetComponent<RoomTransitionArt>(out _)) gameObject.AddComponent<RoomTransitionArt>();
            if (GetComponent<FloorKelpArt>() == null) gameObject.AddComponent<FloorKelpArt>();

            world = GetComponent<DungeonWorld>();
            if (GetComponent<BackgroundSchools>() == null) gameObject.AddComponent<BackgroundSchools>();
            if (roomCamera == null) roomCamera = Camera.main;
            backgrounds = new[] { MakeSprite(cove), MakeSprite(reef), MakeSprite(meadow), MakeSprite(shelf) };
            currentFrames = MakeFrames(currentSheet);
            toxicFrames = toxicMistSheet != null ? MakeStripFrames(toxicMistSheet, 4) : MakeFrames(toxicSheet);
            ventFrames = MakeFrames(ventSheet, rowSplit: .545f, bottomMargin: .045f);
            mineFrames = MakeFrames(mineTexture, 1);
            netFrames = MakeFrames(netTexture, 1);
            floorScenes = new[] { MakeSceneVariants(floor1Scenes), MakeSceneVariants(floor2Scenes), MakeSceneVariants(floor3Scenes) };
            var mineStyles = MakeStripFrames(Resources.Load<Texture2D>("DepthMines"), 3);
            depthMines = mineStyles != null ? new[] { new[] { mineStyles[0] }, new[] { mineStyles[1] },
                new[] { mineStyles[2] } } : new[] { MakeStripFrames(mineFloorOne, 4),
                MakeStripFrames(mineFloorTwo, 4), MakeStripFrames(mineFloorThree, 4) };
            var burst = Resources.Load<Texture2D>("PressureBlast");
            if (burst != null)
            {
                var sequence = new Sprite[8];
                int width = burst.width / 4, height = burst.height / 2;
                for (int i = 0; i < sequence.Length; i++)
                    sequence[i] = MakeSprite(burst, new Rect(i % 4 * width, (1 - i / 4) * height, width, height));
                depthExplosions = new[] { sequence, sequence, sequence };
            }
            else
                depthExplosions = new[] { MakeStripFrames(explosionFloorOne, 8), MakeStripFrames(explosionFloorTwo, 8),
                    MakeStripFrames(explosionFloorThree, 8) };

            layers = new GameObject("Mar de superficie").transform;
            layers.SetParent(transform, false);
            layers.gameObject.SetActive(false);
            background = MakeLayer("Fondo", -9, null);
            lighting = new ExpeditionLighting(world, background);
            plants = MakeLayer("Pastos marinos", -8, MakeSprite(seagrass));
            plants.color = new Color(.72f, .88f, .89f, .76f);
            if (borderKelp != null)
            {
                var rect = new Rect(0, 0, borderKelp.width, borderKelp.height);
                kelpStrip = MakeSprite(borderKelp, rect, borderKelp.height / 1.9f);
            }
            if (vignette != null)
            {
                screenEdge = MakeLayer("Viñeta de oleaje", 1000, MakeSprite(Texture2D.whiteTexture));
                edgeMaterial = new Material(vignette);
                screenEdge.sharedMaterial = edgeMaterial;
            }
            if (caustics != null)
            {
                lightPattern = MakeLayer("Cáusticas", -7, MakeSprite(Texture2D.whiteTexture));
                lightMaterial = new Material(caustics);
                lightPattern.sharedMaterial = lightMaterial;
            }
        }

        private void OnEnable() => world.RoomEntered += EnterRoom;

        private void OnDisable()
        {
            world.RoomEntered -= EnterRoom;
            lighting?.Disable();
            if (layers != null) layers.gameObject.SetActive(false);
        }

        private void EnterRoom(RoomView room, bool firstVisit)
        {
            Sprite plate = room.Data.Kind switch
            {
                RoomKind.Start => backgrounds[0],
                RoomKind.Resource => backgrounds[2],
                RoomKind.Exit => backgrounds[3],
                _ => backgrounds[1]
            };
            int floorIndex = world.Context.Floor - 1;
            if (firstVisit && (floorIndex == 1 || floorIndex == 2))
                foreach (Transform wall in room.transform)
                    if (wall.name.StartsWith("Wall ", StringComparison.Ordinal) &&
                        wall.TryGetComponent<SpriteRenderer>(out var border)) border.enabled = false;
            var variants = floorIndex >= 0 && floorIndex < floorScenes.Length ? floorScenes[floorIndex] : Array.Empty<Sprite[]>();
            int variant = room.Data.Kind switch
            {
                RoomKind.Start => 0,
                RoomKind.Resource => Mathf.Min(1, variants.Length - 1),
                RoomKind.Exit => variants.Length - 1,
                _ => variants.Length > 0 ? Mathf.Abs(room.Data.Grid.x * 17 + room.Data.Grid.y * 11) % variants.Length : 0
            };
            roomAnimation = variants.Length > 0 ? variants[variant] : null;
            bool hasNewArt = roomAnimation != null;
            bool showBackground = roomCamera != null && (hasNewArt || floorIndex == 0 && plate != null);
            layers.gameObject.SetActive(showBackground);
            if (showBackground)
            {
                background.sprite = hasNewArt ? roomAnimation[0] : plate;
                roomAnimationStart = Time.time;
                bool shallow = floorIndex == 0 && !hasNewArt;
                plants.enabled = shallow;
                if (lightPattern != null) lightPattern.enabled = shallow;
                parallaxOffset = GetPlayerOffset(room);
                if (firstVisit && floorIndex == 0 && kelpStrip != null) DressWalls(room);
                PlaceLayers(room);
            }

            var mineArt = floorIndex >= 0 && floorIndex < depthMines.Length ? depthMines[floorIndex] : null;
            var explosion = floorIndex >= 0 && floorIndex < depthExplosions.Length ? depthExplosions[floorIndex] : null;
            foreach (var hazard in room.Content.GetComponentsInChildren<HazardArea>())
            {
                if (hazard.TryGetComponent<MarineHazardArt>(out _)) continue;
                Sprite[] frames = hazard switch
                {
                    WaterCurrent => currentFrames,
                    ToxicLeak => toxicFrames,
                    HydrothermalVent => ventFrames,
                    NavalMine => mineArt ?? mineFrames,
                    FishingNet => netFrames,
                    _ => null
                };
                if (frames != null)
                    hazard.gameObject.AddComponent<MarineHazardArt>().Configure(hazard, frames, explosion);
            }
            lighting.EnterRoom(room, transform, ambientByFloor);
        }

        private void LateUpdate()
        {
            if (!layers.gameObject.activeSelf || world.CurrentRoom == null) return;
            var room = world.CurrentRoom;
            if (roomAnimation != null)
                background.sprite = roomAnimation[Mathf.FloorToInt((Time.time - roomAnimationStart) * 6f) % roomAnimation.Length];
            parallaxOffset = Vector2.Lerp(parallaxOffset, GetPlayerOffset(room),
                1f - Mathf.Exp(-4f * Time.deltaTime));
            PlaceLayers(room);
            lighting.Render(room, transform, background.sprite);
        }

        private Vector2 GetPlayerOffset(RoomView room) => world.Player != null
            ? (world.SecondPlayer != null ? (world.Player.position + world.SecondPlayer.position) * .5f : world.Player.position) - (Vector2)room.transform.position
            : Vector2.zero;

        private void PlaceLayers(RoomView room)
        {
            // Keep both axes traversable, including at aspect ratios narrower than the room.
            const float clearance = .22f;
            if (world.SecondPlayer == null)
                roomCamera.orthographicSize = .5f * Mathf.Max(room.Size.y + clearance * 2f,
                    (room.Size.x + clearance * 2f) / Mathf.Max(.1f, roomCamera.aspect));
            Vector2 frame = roomCamera.orthographicSize * 2f * new Vector2(roomCamera.aspect, 1f);
            Vector2 cameraPosition = roomCamera.transform.position;
            Vector2 drift = new Vector2(Mathf.Sin(Time.time * .52f), Mathf.Cos(Time.time * .34f));
            Vector2 farOffset = Vector2.Scale(-parallaxOffset, new Vector2(.065f, .02f)) +
                Vector2.Scale(drift, new Vector2(.17f, .035f));
            if (roomAnimation != null)
            {
                Vector2 source = background.sprite.bounds.size;
                var padding = new Vector2(2.4f, .4f);
                float cover = Mathf.Max((frame.x + padding.x) / source.x, (frame.y + padding.y) / source.y);
                SetSize(background, cameraPosition + farOffset, source * cover);
            }
            else
                SetSize(background, cameraPosition + farOffset, frame + new Vector2(2.4f, .34f));
            if (plants.enabled && plants.sprite != null)
            {
                float scale = (frame.x + 4f) / plants.sprite.bounds.size.x;
                float height = plants.sprite.bounds.size.y * scale;
                float seabed = room.transform.position.y - room.Size.y * .5f;
                float x = cameraPosition.x - parallaxOffset.x * .18f + drift.x * .33f;
                plants.transform.position = new Vector2(x, seabed + height * .44f);
                plants.transform.localScale = Vector3.one * scale;
            }
            if (lightPattern != null)
            {
                SetSize(lightPattern, cameraPosition, frame);
                lightMaterial.SetVector("_RoomCenter", (Vector4)room.transform.position);
            }
            if (screenEdge != null) SetSize(screenEdge, cameraPosition, frame + Vector2.one * .02f);
        }

        private void DressWalls(RoomView room)
        {
            foreach (Transform wall in room.transform)
            {
                if (!wall.name.StartsWith("Wall ", StringComparison.Ordinal) ||
                    !wall.TryGetComponent<SpriteRenderer>(out var solid)) continue;

                Vector3 size = wall.localScale;
                bool horizontal = size.x > size.y;
                Vector2 side = wall.localPosition;
                float angle = horizontal ? (side.y > 0 ? 180f : 0f) : (side.x > 0 ? 90f : -90f);
                var kelp = new GameObject("Borde de kelp").AddComponent<SpriteRenderer>();
                kelp.transform.SetParent(room.Content, false);
                kelp.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                Vector2 inward = kelp.transform.up;
                kelp.transform.position = (Vector2)wall.position + inward * .34f;
                kelp.sprite = kelpStrip;
                kelp.drawMode = SpriteDrawMode.Tiled;
                kelp.tileMode = SpriteTileMode.Continuous;
                kelp.size = new Vector2(horizontal ? size.x : size.y, kelpStrip.bounds.size.y);
                kelp.sortingOrder = solid.sortingOrder;
                kelp.color = new Color(.73f, .86f, .81f);
                solid.enabled = false;
            }
        }

        private static void SetSize(SpriteRenderer renderer, Vector2 position, Vector2 frame)
        {
            Vector2 source = renderer.sprite.bounds.size;
            renderer.transform.position = position;
            renderer.transform.localScale = new Vector3(frame.x / source.x, frame.y / source.y, 1f);
        }

        private SpriteRenderer MakeLayer(string layerName, int order, Sprite sprite)
        {
            var layer = new GameObject(layerName).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(layers, false);
            layer.sortingOrder = order;
            layer.sprite = sprite;
            return layer;
        }

        private Sprite MakeSprite(Texture2D texture) => texture == null ? null :
            MakeSprite(texture, new Rect(0, 0, texture.width, texture.height));

        private Sprite MakeSprite(Texture2D texture, Rect rect, float pixelsPerUnit = 100f)
        {
            var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            generatedSprites.Add(sprite);
            return sprite;
        }

        private Sprite[][] MakeSceneVariants(Texture2D[] sheets)
        {
            if (sheets == null) return Array.Empty<Sprite[]>();
            var variants = new List<Sprite[]>(sheets.Length);
            foreach (Texture2D sheet in sheets)
                if (sheet != null) variants.Add(MakeStripFrames(sheet, 8));
            return variants.ToArray();
        }

        private Sprite[] MakeStripFrames(Texture2D sheet, int frameCount)
        {
            if (sheet == null) return null;
            int width = sheet.width / frameCount;
            var frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
                frames[i] = MakeSprite(sheet, new Rect(i * width, 0, width, sheet.height));
            return frames;
        }

        private Sprite[] MakeFrames(Texture2D texture, int grid = 2, float rowSplit = .5f, float bottomMargin = 0f)
        {
            if (texture == null) return null;
            if (grid == 1) return new[] { MakeSprite(texture) };
            var frames = new Sprite[grid * grid];
            int width = texture.width / grid;
            int seam = Mathf.RoundToInt(texture.height * rowSplit);
            int bottom = Mathf.RoundToInt(texture.height * bottomMargin);
            for (int i = 0; i < frames.Length; i++)
            {
                bool top = i < grid;
                var rect = new Rect(i % grid * width, top ? seam : bottom, width,
                    top ? texture.height - seam : seam - bottom);
                frames[i] = MakeSprite(texture, rect);
            }
            return frames;
        }

        private void OnDestroy()
        {
            foreach (var sprite in generatedSprites) Destroy(sprite);
            if (lightMaterial != null) Destroy(lightMaterial);
            if (edgeMaterial != null) Destroy(edgeMaterial);
            lighting?.Dispose();
        }
    }
}
