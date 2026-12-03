using System;
using System.Collections.Generic;
using UnityEngine;

namespace OceanDungeon.World
{
    public enum RoomKind { Start, Normal, Resource, Exit }

    public sealed class RoomData
    {
        public Vector2Int Grid { get; }
        public RoomKind Kind { get; internal set; }
        public bool Visited { get; internal set; }
        public bool Cleared { get; internal set; }
        public bool Locked { get; internal set; }
        internal RoomData(Vector2Int grid, RoomKind kind) { Grid = grid; Kind = kind; }
    }

    public sealed class FloorLayout
    {
        private readonly Dictionary<Vector2Int, RoomData> rooms = new Dictionary<Vector2Int, RoomData>();
        public IReadOnlyDictionary<Vector2Int, RoomData> Rooms => rooms;
        public Vector2Int Start => Vector2Int.zero;
        public Vector2Int Exit { get; internal set; }
        internal void Add(RoomData room) => rooms.Add(room.Grid, room);
        public bool HasRoom(Vector2Int grid) => rooms.ContainsKey(grid);
    }

    // Immutable snapshot supplied by gameplay. Never recalculated on room entry.
    public sealed class FloorContext
    {
        public int Floor { get; }
        public int ExtraEnemies { get; }
        public float EnemyHealthMultiplier { get; }
        public string Debuff { get; }
        public int Impact { get; }
        public IReadOnlyList<string> ResourceTypes { get; }
        public FloorContext(int floor, IEnumerable<string> resources, int extraEnemies = 0,
            float enemyHealthMultiplier = 1f, string debuff = "Ninguno", int impact = 0)
        {
            Floor = floor;
            ExtraEnemies = Mathf.Max(0, extraEnemies);
            EnemyHealthMultiplier = Mathf.Max(0.1f, enemyHealthMultiplier);
            Debuff = debuff ?? "Ninguno";
            Impact = Mathf.Max(0, impact);
            ResourceTypes = new List<string>(resources ?? Array.Empty<string>()).AsReadOnly();
        }
    }

    // Teammate implements this on a MonoBehaviour assigned to Rules Provider.
    public interface IFloorRules
    {
        FloorContext CreateFirstFloor();
        FloorContext CreateNextFloor(FloorContext previous);
    }

    public static class DefaultFloorRules
    {
        public static string[] ResourcesFor(int floor)
        {
            if (floor == 1) return new[] { "Chatarra", "Biomasa" };
            if (floor == 2) return new[] { "Metal", "Componentes", "Combustible" };
            return new[] { "Minerales", "Cristales", "Chatarra" };
        }
        public static FloorContext ForFloor(int floor) => new FloorContext(floor, ResourcesFor(floor));
    }
}
