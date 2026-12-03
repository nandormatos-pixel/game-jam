using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private EnemyBrain[] enemyPrefabs;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0)] private int count = 3;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private bool spawnOnStart;
        private readonly List<EnemyHealth> alive = new List<EnemyHealth>();
        private bool completed;

        public event Action RoomCleared;

        private void Start()
        {
            if (spawnOnStart) Spawn(spawnPoints, count, player, 1f, 1f, 1f);
        }

        public void Spawn(Transform[] points, int amount, PlayerHealth target,
            float healthMultiplier, float damageMultiplier, float speedMultiplier,
            Transform parent = null, EnemyBrain[] prefabPool = null, System.Random random = null,
            int eliteCount = 0, Action<EnemyBrain, int> onSpawned = null)
        {
            var prefabs = prefabPool ?? enemyPrefabs;
            if (alive.Count > 0) throw new InvalidOperationException("This room already has active enemies.");
            if (amount < 0 || target == null || points == null || prefabs == null ||
                (amount > 0 && (points.Length == 0 || prefabs.Length == 0)))
                throw new ArgumentException("Enemy spawn configuration is incomplete.");
            if (Array.Exists(prefabs, prefab => prefab == null))
                throw new ArgumentException("Enemy prefabs must be assigned.");
            for (int i = 0; i < amount; i++)
                if (points[i % points.Length] == null)
                    throw new ArgumentException("Enemy spawn points must be assigned.");

            completed = false;
            eliteCount = Mathf.Clamp(eliteCount, 0, amount);
            for (int i = 0; i < amount; i++)
            {
                int prefabIndex = random != null ? random.Next(prefabs.Length) : i % prefabs.Length;
                var enemy = Instantiate(prefabs[prefabIndex],
                    points[i % points.Length].position, Quaternion.identity, parent);
                bool elite = i >= amount - eliteCount;
                enemy.Configure(target, healthMultiplier * (elite ? 1.35f : 1f),
                    damageMultiplier * (elite ? 1.4f : 1f), speedMultiplier * (elite ? 1.15f : 1f));
                if (elite && enemy.TryGetComponent<EelAnimationAdapter>(out var visual))
                    visual.ApplyElitePalette();
                onSpawned?.Invoke(enemy, i);
                if (enemy.IsAggressive)
                    TrackEnemy(enemy.GetComponent<EnemyHealth>());
            }
            if (alive.Count == 0) Complete();
        }

        internal void TrackEnemy(EnemyHealth health)
        {
            alive.Add(health);
            health.Died += OnEnemyDied;
        }

        private void OnEnemyDied(EnemyHealth enemy)
        {
            enemy.Died -= OnEnemyDied;
            alive.Remove(enemy);
            if (alive.Count == 0) Complete();
        }

        private void Complete()
        {
            if (completed) return;
            completed = true;
            RoomCleared?.Invoke();
        }

        private void OnDestroy()
        {
            foreach (var enemy in alive)
                if (enemy != null) enemy.Died -= OnEnemyDied;
        }
    }
}

