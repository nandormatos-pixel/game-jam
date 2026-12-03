using System.Collections.Generic;
using UnityEngine;

namespace OceanDungeon.World
{
    public sealed class RoomView : MonoBehaviour
    {
        public RoomData Data { get; private set; }
        public Transform Content { get; private set; }
        public IReadOnlyList<Transform> EnemySpawnPoints => enemyPoints;
        public IReadOnlyList<Transform> ResourceSpawnPoints => resourcePoints;
        private readonly List<Transform> enemyPoints = new List<Transform>();
        private readonly List<Transform> resourcePoints = new List<Transform>();
        private readonly List<BoxCollider2D> blockers = new List<BoxCollider2D>();
        private readonly List<SpriteRenderer> doorColors = new List<SpriteRenderer>();
        private SpriteRenderer exitColor;
        public Vector2 Size { get; private set; }
        private const float Wall = .35f;
        private const float Gap = 2f;
        private static readonly Color Open = new Color(.25f,.83f,.65f);
        private static readonly Color Closed = new Color(.9f,.25f,.25f);

        internal void Build(DungeonWorld world, RoomData data, FloorLayout layout, Vector2 size, Sprite sprite, GameObject decoration)
        {
            Data = data; Size = size;
            var ground = data.Kind == RoomKind.Resource ? new Color(.17f,.28f,.25f) : new Color(.07f,.20f,.29f);
            MakeRect("Ground", Vector2.zero, size, ground, sprite, -10, false);
            var wallColor = new Color(.33f,.49f,.58f);
            foreach (var d in DungeonGenerator.Directions)
            {
                bool horizontal = d.y != 0;
                float length = horizontal ? size.x : size.y;
                Vector2 edge = new Vector2(d.x * size.x / 2, d.y * size.y / 2);
                Vector2 tangent = horizontal ? Vector2.right : Vector2.up;
                Vector2 wallSize = horizontal ? new Vector2(length, Wall) : new Vector2(Wall, length);
                if (!layout.HasRoom(data.Grid + d))
                {
                    MakeRect("Wall " + d, edge, wallSize, wallColor, sprite, 5, true);
                    continue;
                }
                float segment = (length - Gap) / 2;
                Vector2 segmentSize = horizontal ? new Vector2(segment, Wall) : new Vector2(Wall, segment);
                float offset = (Gap + segment) / 2;
                MakeRect("Wall A " + d, edge + tangent * offset, segmentSize, wallColor, sprite, 5, true);
                MakeRect("Wall B " + d, edge - tangent * offset, segmentSize, wallColor, sprite, 5, true);
                Vector2 doorSize = horizontal ? new Vector2(Gap, .6f) : new Vector2(.6f, Gap);
                var door = MakeRect("Door " + d, edge, doorSize, Open, sprite, 6, false);
                var trigger = door.gameObject.AddComponent<BoxCollider2D>(); trigger.isTrigger = true;
                var blocker = door.gameObject.AddComponent<BoxCollider2D>(); blocker.enabled = false;
                // MakeRect scales the transform; default box size (1,1) matches sprite.
                blockers.Add(blocker); doorColors.Add(door);
                door.gameObject.AddComponent<DoorTrigger>().Initialize(world, this, d, false);
            }
            Content = NewChild("Content", Vector2.zero);
            if (decoration != null) Instantiate(decoration, transform).name = "Decoration";
            var points = NewChild("SpawnPoints", Vector2.zero);
            foreach (var p in new[] { new Vector2(-.27f,.25f), new Vector2(.27f,.25f), new Vector2(-.27f,-.25f), new Vector2(.27f,-.25f) })
                enemyPoints.Add(NewPoint(points, "Enemy", Vector2.Scale(p, size)));
            foreach (var p in new[] { new Vector2(-.23f,0), new Vector2(.23f,0) })
                resourcePoints.Add(NewPoint(points, "Resource", Vector2.Scale(p, size)));
            if (data.Kind == RoomKind.Exit)
            {
                exitColor = MakeRect("Descend", new Vector2(0, size.y*.2f), new Vector2(1.3f,1.3f), new Color(.94f,.55f,.2f), sprite, 2, false);
                exitColor.gameObject.AddComponent<BoxCollider2D>().isTrigger = true;
                exitColor.gameObject.AddComponent<DoorTrigger>().Initialize(world, this, Vector2Int.zero, true);
            }
        }
        internal Vector2 EntryPosition(Vector2Int direction)
        {
            // Arrive at the opposite door, safely inside the destination room.
            var offset = new Vector2(direction.x * (Size.x/2 - 1.5f), direction.y * (Size.y/2 - 1.5f));
            return (Vector2)transform.position - offset;
        }
        public void SetLocked(bool locked)
        {
            Data.Locked = locked;
            for (int i = 0; i < blockers.Count; i++) { blockers[i].enabled = locked; doorColors[i].color = locked ? Closed : Open; }
            if (exitColor != null) exitColor.color = locked ? Closed : new Color(.94f,.55f,.2f);
        }
        public void MarkCleared() { Data.Cleared = true; SetLocked(false); }
        private Transform NewChild(string name, Vector2 pos) => NewPoint(transform, name, pos);
        private static Transform NewPoint(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; return go.transform;
        }
        private SpriteRenderer MakeRect(string name, Vector2 pos, Vector2 size, Color color, Sprite sprite, int order, bool solid)
        {
            var t = NewChild(name, pos); t.localScale = new Vector3(size.x,size.y,1);
            var renderer = t.gameObject.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = color; renderer.sortingOrder = order;
            if (solid) t.gameObject.AddComponent<BoxCollider2D>();
            return renderer;
        }
    }
}
