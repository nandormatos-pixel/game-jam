using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class HydrothermalVent : HazardArea
    {
        [SerializeField, Min(.1f)] private float cooldownTime=2f;
        [SerializeField, Min(.1f)] private float warningTime=.8f;
        [SerializeField, Min(.1f)] private float activeTime=1.2f;
        [SerializeField, Min(0)] private float damagePerSecond=15f;
        private float elapsed, tick;
        private enum Phase { Idle, Warning, Active }
        private Phase phase;
        protected override Color BaseColor => new Color(.62f,.5f,.43f,.6f);
        protected override HazardArt.Kind ArtKind => HazardArt.Kind.Vent;
        private void FixedUpdate()
        {
            elapsed+=Time.fixedDeltaTime;
            float duration=phase==Phase.Idle?cooldownTime:phase==Phase.Warning?warningTime:activeTime;
            if(phase==Phase.Active)
            {
                tick+=Mathf.Min(Time.fixedDeltaTime, Mathf.Max(0, duration-(elapsed-Time.fixedDeltaTime)));
                if(tick>=.25f || elapsed>=duration) { DamageInside(damagePerSecond*tick); tick=0; }
            }
            if(elapsed>=duration)
            {
                elapsed=0; tick=0;
                phase=phase==Phase.Idle?Phase.Warning:phase==Phase.Warning?Phase.Active:Phase.Idle;
            }
            Tint(phase==Phase.Idle?BaseColor:phase==Phase.Warning?new Color(1f,.78f,.2f,.9f):new Color(1f,.28f,.12f,1f));
        }
    }
}
