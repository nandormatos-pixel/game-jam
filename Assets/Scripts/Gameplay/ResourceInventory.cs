using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ResourceInventory : MonoBehaviour
    {
        private readonly Dictionary<(ResourceDefinition Resource, bool Refined), int> quantities = new();

        public event Action<ResourceAmount> Consumed;
        public event Action<ResourceAmount> Extracted;

        public int GetQuantity(ResourceDefinition resource, bool refined = false) =>
            resource != null && quantities.TryGetValue((resource, refined), out int quantity) ? quantity : 0;

        public bool TryAdd(ResourceAmount amount)
        {
            if (!amount.IsValid)
                return false;

            int current = GetQuantity(amount.Resource, amount.IsRefined);
            if (amount.Quantity > int.MaxValue - current)
                return false;

            quantities[(amount.Resource, amount.IsRefined)] = current + amount.Quantity;
            return true;
        }

        internal bool TryRefine(ResourceDefinition metal, ResourceDefinition oil)
        {
            if (metal == null || !metal.CanRefine || oil == null || oil.CanRefine ||
                GetQuantity(metal, true) == int.MaxValue)
                return false;

            var cost = new[] { new ResourceAmount(metal, 1), new ResourceAmount(oil, 1) };
            return TryConsume(cost, () => TryAdd(new ResourceAmount(metal, 1, true)));
        }

        internal void NotifyExtraction(ResourceAmount amount) => Notify(Extracted, amount);

        public bool CanAfford(IReadOnlyList<ResourceAmount> cost) => TryGetTotals(cost, out _);

        public bool TryConsume(IReadOnlyList<ResourceAmount> cost) => TryConsume(cost, null);

        internal bool TryConsume(IReadOnlyList<ResourceAmount> cost, Action applyPurchase)
        {
            if (!TryGetTotals(cost, out var totals))
                return false;

            foreach (var entry in totals)
                quantities[entry.Key] -= entry.Value;

            applyPurchase?.Invoke();
            var listeners = Consumed;
            if (listeners == null)
                return true;

            var invocationList = listeners.GetInvocationList();
            foreach (var entry in totals)
            {
                var amount = new ResourceAmount(entry.Key.Resource, entry.Value, entry.Key.Refined);
                Notify(invocationList, amount);
            }

            return true;
        }

        private void Notify(Action<ResourceAmount> listeners, ResourceAmount amount)
        {
            if (listeners != null)
                Notify(listeners.GetInvocationList(), amount);
        }

        private void Notify(Delegate[] listeners, ResourceAmount amount)
        {
            foreach (Action<ResourceAmount> listener in listeners)
            {
                try { listener(amount); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private bool TryGetTotals(IReadOnlyList<ResourceAmount> cost,
            out Dictionary<(ResourceDefinition Resource, bool Refined), int> totals)
        {
            totals = new Dictionary<(ResourceDefinition, bool), int>();
            if (cost == null)
                return false;

            foreach (var item in cost)
            {
                if (!item.IsValid)
                    return false;

                var key = (item.Resource, item.IsRefined);
                totals.TryGetValue(key, out int total);
                if (item.Quantity > GetQuantity(item.Resource, item.IsRefined) - total)
                    return false;

                totals[key] = total + item.Quantity;
            }

            return true;
        }
    }
}
