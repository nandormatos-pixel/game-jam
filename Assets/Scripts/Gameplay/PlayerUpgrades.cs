using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ResourceInventory), typeof(PlayerHealth))]
    public sealed class PlayerUpgrades : MonoBehaviour
    {
        private readonly Dictionary<UpgradeDefinition, int> levels = new();
        private readonly Dictionary<UpgradeEffect, float> modifiers = new();
        private ResourceInventory inventory;
        private PlayerHealth health;
        private bool purchasing;

        public int GetLevel(UpgradeDefinition upgrade) =>
            upgrade != null && levels.TryGetValue(upgrade, out int level) ? level : 0;

        public float GetModifier(UpgradeEffect effect) =>
            modifiers.TryGetValue(effect, out float modifier) ? modifier : 0f;

        private void Awake()
        {
            inventory = GetComponent<ResourceInventory>();
            health = GetComponent<PlayerHealth>();
        }

        public bool TryPurchase(UpgradeDefinition upgrade)
        {
            if (upgrade == null || purchasing || !health.IsAlive)
                return false;

            int level = GetLevel(upgrade);
            var tier = upgrade.GetTier(level);
            if (tier == null || !float.IsFinite(tier.Increase) || tier.Increase <= 0f)
                return false;

            var effect = upgrade.Effect;
            bool repair = effect == UpgradeEffect.Repair;
            bool wholeUnits = repair || effect == UpgradeEffect.MaxHealth || effect == UpgradeEffect.Damage ||
                effect == UpgradeEffect.ProjectileCount;
            float increase = wholeUnits ? Mathf.Round(tier.Increase) : tier.Increase;
            float modifier = GetModifier(effect) + increase;
            if (increase <= 0f || !float.IsFinite(modifier) ||
                (wholeUnits && (double)modifier >= int.MaxValue) ||
                (repair && health.CurrentHealth >= health.MaxHealth))
                return false;

            purchasing = true;
            try
            {
                return inventory.TryConsume(tier.Cost, () =>
                {
                    if (repair)
                        health.Repair((int)increase);
                    else
                        modifiers[effect] = modifier;
                    levels[upgrade] = level + 1;
                });
            }
            finally
            {
                purchasing = false;
            }
        }
    }
}
