using System;
using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(DungeonWorld))]
    public sealed class FloorKelpArt : MonoBehaviour
    {
        [Serializable] private class Layout { public TextureLayout texture; }
        [Serializable] private class TextureLayout
        {
            public int cellWidth, cellHeight, columns, rows, framesPerSide, rowsPerSide, pixelsPerUnit, fps;
        }

        [SerializeField] private bool showSurfaceOverlay;
        private DungeonWorld world;
        private SpriteRenderer left, right;
        private readonly List<(SpriteRenderer Renderer, int Side, int Phase)> borders = new();
        private int visibleBorders;
        private Sprite[][] frames;
        private int fps;
        private int currentFloor;

        private void Awake()
        {
            world = GetComponent<DungeonWorld>();
            left = NewSide("Algas izquierda");
            right = NewSide("Algas derecha");
        }

        private SpriteRenderer NewSide(string name)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sortingOrder = -4;
            renderer.color = new Color(1f, 1f, 1f, .55f);
            renderer.gameObject.SetActive(false);
            return renderer;
        }

        private void OnEnable() => world.RoomEntered += EnterRoom;
        private void OnDisable()
        {
            world.RoomEntered -= EnterRoom;
            if (left != null) left.gameObject.SetActive(false);
            if (right != null) right.gameObject.SetActive(false);
            foreach (var border in borders) border.Renderer.gameObject.SetActive(false);
        }

        private void EnterRoom(RoomView room, bool firstVisit)
        {
            int floor = world.Context.Floor;
            if (floor != currentFloor) LoadFloor(floor);
            bool surface = frames != null && floor == 1;
            left.gameObject.SetActive(surface);
            right.gameObject.SetActive(surface);
            visibleBorders = 0;
            if (frames != null && !surface)
                foreach (Transform wall in room.transform)
                    if (wall.name.StartsWith("Wall ", StringComparison.Ordinal)) PlaceBorder(wall);
            for (int i = visibleBorders; i < borders.Count; i++)
                borders[i].Renderer.gameObject.SetActive(false);
        }

        private void PlaceBorder(Transform wall)
        {
            bool horizontal = wall.localScale.x > wall.localScale.y;
            float outside = Mathf.Sign(horizontal ? wall.localPosition.y : wall.localPosition.x);
            int side = outside > 0 ? 1 : 0;
            Vector2 outward = horizontal ? Vector2.up * outside : Vector2.right * outside;
            Vector2 tangent = horizontal ? Vector2.right : Vector2.up;
            float length = horizontal ? wall.localScale.x : wall.localScale.y;
            float thickness = horizontal ? 1.38f : 1.65f;
            int sections = Mathf.Max(1, Mathf.RoundToInt(length / (horizontal ? 3.35f : 4.1f)));
            float span = length / sections;
            Vector2 source = frames[side][0].bounds.size;
            Quaternion rotation = Quaternion.Euler(0f, 0f, horizontal ? 90f : 0f);
            Vector2 edge = (Vector2)wall.position - outward * (thickness * .5f - .19f);
            for (int section = 0; section < sections; section++)
            {
                if (visibleBorders == borders.Count)
                    borders.Add((NewSide("Borde de algas animado"), side, 0));
                SpriteRenderer renderer = borders[visibleBorders].Renderer;
                borders[visibleBorders++] = (renderer, side, section * 3);
                renderer.sprite = frames[side][0];
                renderer.sortingOrder = 5;
                renderer.color = new Color(1f, 1f, 1f, .96f);
                Vector2 position = edge + tangent * ((section + .5f) * span - length * .5f);
                renderer.transform.SetPositionAndRotation(position, rotation);
                renderer.transform.localScale = new Vector3(thickness / source.x, span / source.y, 1f);
                renderer.gameObject.SetActive(true);
            }
        }

        private void LoadFloor(int floor)
        {
            ReleaseFrames();
            currentFloor = floor;
            if (floor < 1 || floor > 3 || (floor == 1 && !showSurfaceOverlay)) return;
            var sheet = Resources.Load<Texture2D>("FloorKelp/Floor" + floor);
            var json = Resources.Load<TextAsset>("FloorKelp/Floor" + floor);
            if (sheet == null || json == null) return;
            var layout = JsonUtility.FromJson<Layout>(json.text).texture;
            if (layout == null || layout.columns <= 0 || layout.cellWidth <= 0 ||
                layout.cellHeight <= 0 || layout.framesPerSide <= 0 || layout.pixelsPerUnit <= 0 ||
                sheet.width != layout.columns * layout.cellWidth ||
                sheet.height != layout.rows * layout.cellHeight)
            {
                Debug.LogError("Atlas de algas inválido para el piso " + floor, this);
                return;
            }
            fps = Mathf.Max(1, layout.fps);
            frames = new Sprite[2][];
            for (int side = 0; side < 2; side++)
            {
                frames[side] = new Sprite[layout.framesPerSide];
                for (int i = 0; i < layout.framesPerSide; i++)
                {
                    int x = (i % layout.columns) * layout.cellWidth;
                    int topRow = side * layout.rowsPerSide + i / layout.columns;
                    int y = sheet.height - (topRow + 1) * layout.cellHeight;
                    frames[side][i] = Sprite.Create(sheet, new Rect(x, y, layout.cellWidth, layout.cellHeight),
                        new Vector2(.5f, .5f), layout.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                }
            }
        }

        private void LateUpdate()
        {
            if (frames == null || world.CurrentRoom == null) return;
            int frame = Mathf.FloorToInt(Time.time * fps) % frames[0].Length;
            if (currentFloor != 1)
            {
                for (int i = 0; i < visibleBorders; i++)
                {
                    var (renderer, side, phase) = borders[i];
                    renderer.sprite = frames[side][(frame + phase) % frames[side].Length];
                }
                return;
            }
            left.sprite = frames[0][frame];
            right.sprite = frames[1][frame];
            Vector2 room = world.CurrentRoom.Size;
            Vector2 center = world.CurrentRoom.transform.position;
            float scale = room.y / left.sprite.bounds.size.y;
            float width = left.sprite.bounds.size.x * scale;
            left.transform.position = center + Vector2.left * (room.x * .5f - width * .5f);
            right.transform.position = center + Vector2.right * (room.x * .5f - width * .5f);
            left.transform.localScale = right.transform.localScale = Vector3.one * scale;
        }

        private void ReleaseFrames()
        {
            if (frames == null) return;
            foreach (var side in frames)
                foreach (var sprite in side)
                    if (sprite != null) Destroy(sprite);
            frames = null;
        }

        private void OnDestroy() => ReleaseFrames();
    }
}
