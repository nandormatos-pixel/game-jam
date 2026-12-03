using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth))]
    public sealed class EnemyResourceDrop : MonoBehaviour
    {
        [SerializeField] private ResourcePickup pickupPrefab;
        [SerializeField] private ResourceAmount contents;

        private EnemyHealth health;
        private ResourceSpawnState state;
        private ResourceSpawnKey key;
        private Transform roomRoot;

        internal ResourceDefinition Resource => contents.IsValid ? contents.Resource : null;
        internal ResourceAmount Contents => contents;

        // World can save the position and recreate an uncollected drop on room reload.
        public event Action<ResourceSpawnKey, ResourceAmount, Vector2> Dropped;

        public void Configure(ResourceSpawnState runState, ResourceSpawnKey dropKey, Transform room)
        {
            state = runState;
            key = dropKey;
            roomRoot = room;
        }

        private void Awake() => health = GetComponent<EnemyHealth>();
        private void OnEnable() => health.Died += Drop;
        private void OnDisable() => health.Died -= Drop;

        private void Drop(EnemyHealth enemy)
        {
            if (pickupPrefab == null || !contents.IsValid)
                return;

            Vector2 position = enemy.transform.position;
            if (state == null)
            {
                var pickup = Instantiate(pickupPrefab, position, pickupPrefab.transform.rotation, roomRoot);
                pickup.Bind(contents, null, default);
                return;
            }

            if (state.TrySpawn(key, contents, pickupPrefab, position, roomRoot) == null || Dropped == null)
                return;

            foreach (Action<ResourceSpawnKey, ResourceAmount, Vector2> listener in Dropped.GetInvocationList())
            {
                try { listener(key, contents, position); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }
    }
}
