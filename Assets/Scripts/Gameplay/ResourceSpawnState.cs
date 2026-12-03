using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    public readonly struct ResourceSpawnKey : IEquatable<ResourceSpawnKey>
    {
        public ResourceSpawnKey(string floorId, string roomId, string spawnId)
        {
            FloorId = floorId;
            RoomId = roomId;
            SpawnId = spawnId;
        }

        public string FloorId { get; }
        public string RoomId { get; }
        public string SpawnId { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(FloorId) &&
            !string.IsNullOrWhiteSpace(RoomId) && !string.IsNullOrWhiteSpace(SpawnId);

        public bool Equals(ResourceSpawnKey other) =>
            FloorId == other.FloorId && RoomId == other.RoomId && SpawnId == other.SpawnId;

        public override bool Equals(object obj) => obj is ResourceSpawnKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(FloorId, RoomId, SpawnId);
    }

    public sealed class ResourceSpawnState
    {
        private readonly HashSet<ResourceSpawnKey> collected = new();
        private readonly Dictionary<ResourceSpawnKey, ResourcePickup> active = new();

        public bool IsCollected(ResourceSpawnKey key) => collected.Contains(key);

        public ResourcePickup TrySpawn(ResourceSpawnKey key, FloorResourceProfile profile,
            ResourcePickup prefab, Vector2 position, Transform parent)
        {
            if (profile == null || !profile.TryGetContents(key.SpawnId, out var amount))
                return null;

            return Spawn(key, amount, prefab, position, parent, true);
        }

        public ResourcePickup TrySpawn(ResourceSpawnKey key, ResourceAmount amount,
            ResourcePickup prefab, Vector2 position, Transform parent) =>
            Spawn(key, amount, prefab, position, parent, false);

        private ResourcePickup Spawn(ResourceSpawnKey key, ResourceAmount amount,
            ResourcePickup prefab, Vector2 position, Transform parent, bool deposit)
        {
            if (!key.IsValid || !amount.IsValid || prefab == null || IsCollected(key) ||
                (active.TryGetValue(key, out var existing) && existing != null))
                return null;

            var pickup = UnityEngine.Object.Instantiate(prefab, position, prefab.transform.rotation, parent);
            pickup.Bind(amount, this, key, deposit);
            active[key] = pickup;
            return pickup;
        }

        internal bool TryCollect(ResourceSpawnKey key, ResourceInventory inventory, ResourceAmount amount)
        {
            if (IsCollected(key) || !inventory.TryAdd(amount))
                return false;

            active.Remove(key);
            collected.Add(key);
            return true;
        }
    }
}
