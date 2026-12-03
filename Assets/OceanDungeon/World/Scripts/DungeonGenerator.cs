using System.Collections.Generic;
using UnityEngine;

namespace OceanDungeon.World
{
    public static class DungeonGenerator
    {
        public static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        public static FloorLayout Generate(int count, int seed)
        {
            count = Mathf.Clamp(count, 2, 30);
            var rng = new System.Random(seed);
            var layout = new FloorLayout();
            var positions = new List<Vector2Int> { Vector2Int.zero };
            layout.Add(new RoomData(Vector2Int.zero, RoomKind.Start));
            while (positions.Count < count)
            {
                var frontier = new List<Vector2Int>();
                var unique = new HashSet<Vector2Int>();
                foreach (var p in positions)
                    foreach (var d in Directions)
                    {
                        var n = p + d;
                        if (!layout.HasRoom(n) && unique.Add(n)) frontier.Add(n);
                    }
                var selected = frontier[rng.Next(frontier.Count)];
                layout.Add(new RoomData(selected, RoomKind.Normal));
                positions.Add(selected);
            }
            // BFS identifies farthest room by actual shortest path, including cycles.
            var distances = new Dictionary<Vector2Int, int> { { layout.Start, 0 } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(layout.Start);
            var farthest = layout.Start;
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (distances[p] > distances[farthest]) farthest = p;
                foreach (var d in Directions)
                {
                    var n = p + d;
                    if (!layout.HasRoom(n) || distances.ContainsKey(n)) continue;
                    distances.Add(n, distances[p] + 1);
                    queue.Enqueue(n);
                }
            }
            layout.Exit = farthest;
            layout.Rooms[farthest].Kind = RoomKind.Exit;
            var candidates = positions.FindAll(p => p != layout.Start && p != layout.Exit);
            if (candidates.Count > 0) layout.Rooms[candidates[rng.Next(candidates.Count)]].Kind = RoomKind.Resource;
            return layout;
        }
    }
}
