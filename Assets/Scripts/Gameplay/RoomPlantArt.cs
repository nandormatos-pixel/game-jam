using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;
using Random = System.Random;

namespace ODS14.Gameplay
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(DungeonWorld))]
    [DisallowMultipleComponent]
    public sealed class RoomPlantArt : MonoBehaviour
    {
        private const int CellSize = 32;
        private const int FramesPerPlant = 4;
        private const int PlantsPerRoom = 2;
        private const int FramesPerSecond = 6;

        private readonly SpriteRenderer[] renderers = new SpriteRenderer[PlantsPerRoom];
        private readonly int[] selections = new int[PlantsPerRoom];
        private readonly int[] phases = new int[PlantsPerRoom];
        private readonly Dictionary<Vector2Int, int> roomIndices = new();
        private DungeonWorld world;
        private Transform background;
        private RoomView room;
        private Sprite[][] variants;
        private int[] deck;
        private int floor;
        private int floorSeed;
        private Vector2 parallax;

        private void Awake()
        {
            world = GetComponent<DungeonWorld>();
            background = new GameObject("Plantas de fondo").transform;
            background.SetParent(transform, false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = new GameObject("Planta de fondo").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(background, false);
                renderer.sortingOrder = -7;
                renderer.color = new Color(.58f, .75f, .85f, .30f);
                renderers[i] = renderer;
            }
        }

        private void OnEnable()
        {
            world.RoomEntered += EnterRoom;
            if (world.CurrentRoom != null) EnterRoom(world.CurrentRoom, false);
        }

        private void OnDisable()
        {
            world.RoomEntered -= EnterRoom;
            room = null;
            foreach (var renderer in renderers) renderer.enabled = false;
        }

        private void EnterRoom(RoomView next, bool firstVisit)
        {
            if (floor != world.Context.Floor) LoadFloor(world.Context.Floor);
            foreach (var renderer in renderers) renderer.enabled = deck != null;
            if (deck == null) return;

            room = next;
            int index = roomIndices[room.Data.Grid];
            var random = new Random(unchecked(floorSeed * 397 ^ index));
            int offset = index * PlantsPerRoom;
            Vector2 size = room.Size;
            float scale = Mathf.Min(size.y, size.x * .65f);

            for (int i = 0; i < renderers.Length; i++)
            {
                var plant = renderers[i].transform;
                selections[i] = deck[(offset + i) % deck.Length];
                phases[i] = random.Next(FramesPerPlant);
                renderers[i].flipX = random.Next(2) == 0;
                float side = i == 0 ? -1f : 1f;
                plant.localPosition = new Vector2(side * size.x * Range(random, .2f, .33f),
                    size.y * Range(random, -.46f, -.36f));
                plant.localRotation = Quaternion.Euler(0f, 0f, Range(random, -14f, 14f));
                plant.localScale = Vector3.one * (scale * Range(random, .32f, .41f));
            }

            parallax = PlayerOffset();
            UpdateArtwork();
        }

        private void LoadFloor(int nextFloor)
        {
            ReleaseSprites();
            deck = null;
            room = null;
            floor = nextFloor;
            if (floor != 1) return;
            var atlas = Resources.Load<Texture2D>("RoomPlants/Floor" + floor);
            if (atlas == null) return;
            if (atlas.width != CellSize * FramesPerPlant || atlas.height % CellSize != 0)
            {
                Debug.LogError("Atlas de plantas inválido para el piso " + floor, this);
                return;
            }

            // Each 32-pixel row contains one source sheet, with frames running left to right.
            variants = new Sprite[atlas.height / CellSize][];
            deck = new int[variants.Length];
            for (int i = 0; i < variants.Length; i++)
            {
                deck[i] = i;
                variants[i] = new Sprite[FramesPerPlant];
                for (int frame = 0; frame < FramesPerPlant; frame++)
                {
                    var rect = new Rect(frame * CellSize, atlas.height - (i + 1) * CellSize, CellSize, CellSize);
                    variants[i][frame] = Sprite.Create(atlas, rect, new Vector2(.5f, 0f), CellSize,
                        0, SpriteMeshType.FullRect, Vector4.zero, false);
                }
            }

            floorSeed = unchecked(world.RunSeed * 397 ^ floor);
            var random = new Random(floorSeed);
            for (int i = deck.Length - 1; i > 0; i--)
            {
                int swap = random.Next(i + 1);
                (deck[i], deck[swap]) = (deck[swap], deck[i]);
            }

            // Assign consecutive slices of the shuffled deck independently of exploration order.
            var grids = new List<Vector2Int>(world.Layout.Rooms.Keys);
            grids.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            roomIndices.Clear();
            for (int i = 0; i < grids.Count; i++) roomIndices.Add(grids[i], i);
        }

        private void LateUpdate()
        {
            if (room == null) return;
            parallax = Vector2.Lerp(parallax, PlayerOffset(), 1f - Mathf.Exp(-4f * Time.deltaTime));
            UpdateArtwork();
        }

        private Vector2 PlayerOffset() => world.Player.position - (Vector2)room.transform.position;

        private void UpdateArtwork()
        {
            Vector2 drift = new Vector2(Mathf.Sin(Time.time * .49f) * .12f, Mathf.Cos(Time.time * .35f) * .07f);
            background.position = (Vector2)room.transform.position -
                Vector2.Scale(parallax, new Vector2(.12f, .08f)) + drift;
            int frame = Mathf.FloorToInt(Time.time * FramesPerSecond);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sprite = variants[selections[i]][(frame + phases[i]) % FramesPerPlant];
        }

        private static float Range(Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private void ReleaseSprites()
        {
            foreach (var renderer in renderers) renderer.sprite = null;
            if (variants == null) return;
            foreach (var plant in variants)
                foreach (var sprite in plant)
                    Destroy(sprite);
            variants = null;
        }

        private void OnDestroy()
        {
            ReleaseSprites();
            // The component can be removed independently of its DungeonWorld.
            Destroy(background.gameObject);
        }
    }
}
