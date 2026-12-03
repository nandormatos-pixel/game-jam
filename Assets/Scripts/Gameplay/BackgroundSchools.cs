using System;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(DungeonWorld))]
    internal sealed class BackgroundSchools : MonoBehaviour
    {
        private const int FishCount = 7;
        private static readonly int[] Sequence = { 0, 1, 2, 1 };
        private readonly SpriteRenderer[] fish = new SpriteRenderer[FishCount];
        private readonly SpriteRenderer[] glows = new SpriteRenderer[FishCount];
        private readonly Vector2[] offsets = new Vector2[FishCount];
        private readonly float[] sizes = new float[FishCount];
        private Sprite[][] shallow, mutated;
        private Texture2D glowTexture;
        private Sprite glow;
        private DungeonWorld world;
        private RoomView room;
        private int species, direction;
        private float speed, origin, startTime;

        private void Awake()
        {
            world = GetComponent<DungeonWorld>();
            shallow = Slice(Resources.Load<Texture2D>("RescueArt/Fish"), 216, 360, 3);
            mutated = Slice(Resources.Load<Texture2D>("RescueArt/Mutated"), 360, 200, 4);
            glow = CreateGlow();
            for (int i = 0; i < FishCount; i++)
            {
                var holder = new GameObject("Pez decorativo").transform;
                holder.SetParent(transform, false);
                fish[i] = holder.gameObject.AddComponent<SpriteRenderer>();
                fish[i].sortingOrder = -7;
                var light = new GameObject("Resplandor suave").AddComponent<SpriteRenderer>();
                light.transform.SetParent(holder, false);
                light.sprite = glow;
                light.sortingOrder = -8;
                light.transform.localScale = Vector3.one * 2.2f;
                light.color = new Color(.42f, .93f, .51f, .18f);
                glows[i] = light;
            }
        }

        private void OnEnable() => world.RoomEntered += Enter;
        private void OnDisable()
        {
            world.RoomEntered -= Enter;
            room = null;
            foreach (var renderer in fish)
                if (renderer != null) renderer.gameObject.SetActive(false);
        }

        private void Enter(RoomView next, bool firstVisit)
        {
            room = next;
            int floor = world.Context.Floor;
            var grid = next.Data.Grid;
            int seed = unchecked(world.RunSeed * 397 ^ floor * 73856093 ^ grid.x * 19349663 ^ grid.y * 83492791);
            var random = new System.Random(seed);
            var sprites = floor >= 2 ? mutated : shallow;
            if (sprites == null)
            {
                foreach (var renderer in fish) renderer.gameObject.SetActive(false);
                return;
            }
            species = random.Next(sprites.Length);
            direction = random.Next(2) == 0 ? -1 : 1;
            speed = .7f + (float)random.NextDouble() * .35f;
            origin = Mathf.Lerp(-next.Size.x * .22f, next.Size.x * .22f, (float)random.NextDouble());
            startTime = Time.time;
            for (int i = 0; i < FishCount; i++)
            {
                fish[i].gameObject.SetActive(true);
                fish[i].flipX = direction < 0;
                fish[i].color = floor >= 2 ? new Color(.8f, .91f, .92f, .72f) : new Color(.75f, .88f, .90f, .60f);
                glows[i].enabled = floor >= 2;
                offsets[i] = new Vector2(-direction * i * .62f,
                    (i % 2 == 0 ? 1f : -1f) * (.35f + (float)random.NextDouble() * .7f));
                sizes[i] = .48f + (float)random.NextDouble() * .21f;
            }
            Draw();
        }

        private void LateUpdate()
        {
            if (room != null) Draw();
        }

        private void Draw()
        {
            var sprites = world.Context.Floor >= 2 ? mutated : shallow;
            float elapsed = Time.time - startTime;
            float width = room.Size.x + 8f;
            float x = Mathf.Repeat((direction > 0 ? origin : -origin) + elapsed * speed + width * .5f, width) -
                width * .5f;
            Vector2 center = room.transform.position;
            for (int i = 0; i < FishCount; i++)
            {
                int frame = Sequence[(Mathf.FloorToInt(elapsed * 6f) + i / 2) % Sequence.Length];
                fish[i].sprite = sprites[species][frame];
                fish[i].transform.position = center + new Vector2(direction * x, room.Size.y * .18f) + offsets[i] +
                    Vector2.up * (.08f * Mathf.Sin(elapsed * 2f + i));
                fish[i].transform.localScale = Vector3.one * sizes[i];
            }
        }

        private static Sprite[][] Slice(Texture2D texture, int width, int height, int rows)
        {
            if (texture == null || texture.width != width * 3 || texture.height < height * rows) return null;
            var result = new Sprite[rows][];
            for (int row = 0; row < rows; row++)
            {
                result[row] = new Sprite[3];
                for (int col = 0; col < 3; col++)
                    result[row][col] = Sprite.Create(texture,
                        new Rect(col * width, texture.height - (row + 1) * height, width, height),
                        new Vector2(.5f, .5f), width, 0, SpriteMeshType.FullRect);
            }
            return result;
        }

        private Sprite CreateGlow()
        {
            const int size = 32;
            glowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), Vector2.one * (size - 1) * .5f) / (size * .5f);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            glowTexture.SetPixels(colors);
            glowTexture.Apply(false, true);
            return Sprite.Create(glowTexture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        }

        private void OnDestroy()
        {
            foreach (var renderer in fish)
                if (renderer != null) Destroy(renderer.gameObject);
            foreach (var set in new[] { shallow, mutated })
                if (set != null)
                    foreach (var row in set)
                        foreach (var sprite in row) Destroy(sprite);
            if (glow != null) Destroy(glow);
            if (glowTexture != null) Destroy(glowTexture);
        }
    }
}
