using System;
using System.Collections.Generic;
using OceanDungeon.World;

namespace ODS14.Gameplay
{
    internal sealed class DifficultyManager
    {
        private const int ImpactPerExtraEnemy = 20;
        private int pendingImpact;
        public int TotalImpact(int committed) => (int)Math.Min(int.MaxValue, (long)committed + pendingImpact);

        public void RecordExtraction(ResourceAmount amount) => AddImpact(amount.ExtractionImpact);
        public void RecordConsumption(ResourceAmount amount) => AddImpact(amount.Impact);

        private void AddImpact(long impact) =>
            pendingImpact = (int)Math.Min(int.MaxValue, pendingImpact + impact);

        public FloorContext Start(IEnumerable<string> resources)
        {
            pendingImpact = 0;
            return new FloorContext(1, resources);
        }

        public FloorContext Descend(FloorContext previous, IEnumerable<string> resources)
        {
            int impact = TotalImpact(previous.Impact);
            pendingImpact = 0;

            int extraEnemies = impact == 0 ? 0 : 1 + (impact - 1) / ImpactPerExtraEnemy;
            float healthMultiplier = 1f + Math.Min(impact, 100) * .005f;
            return new FloorContext(previous.Floor + 1, resources, extraEnemies, healthMultiplier, impact: impact);
        }
    }
}
