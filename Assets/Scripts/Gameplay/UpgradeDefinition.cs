using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    public enum UpgradeEffect
    {
        Damage, FireRate, MoveSpeed, MaxHealth, Repair, ProjectileSpeed, ProjectileCount
    }

    [CreateAssetMenu(menuName = "ODS 14/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Tier
        {
            [SerializeField, Min(0.01f)] private float increase = 1f;
            [SerializeField] private ResourceAmount[] cost = Array.Empty<ResourceAmount>();

            public float Increase => increase;
            public IReadOnlyList<ResourceAmount> Cost => cost;
        }

        [SerializeField] private string displayName;
        [SerializeField] private UpgradeEffect effect;
        [SerializeField] private Tier[] tiers = Array.Empty<Tier>();

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public UpgradeEffect Effect => effect;
        public int MaxLevel => tiers.Length;

        public Tier GetTier(int currentLevel) =>
            currentLevel >= 0 && currentLevel < MaxLevel ? tiers[currentLevel] : null;
    }
}
