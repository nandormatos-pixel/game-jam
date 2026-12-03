using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class ToxicLeak : HazardArea
    {
        [SerializeField, Min(0)] private float damagePerSecond = 8f;
        [SerializeField, Min(.1f)] private float tickInterval = .5f;
        private float elapsed;
        protected override Color BaseColor => new Color(.58f,.95f,.24f,.95f);
        protected override HazardArt.Kind ArtKind => HazardArt.Kind.Toxic;
        private void FixedUpdate()
        {
            elapsed+=Time.fixedDeltaTime;
            if(elapsed<tickInterval)return;
            elapsed-=tickInterval;
            DamageInside(damagePerSecond*tickInterval);
        }
        public void SealLeak() { gameObject.SetActive(false); }
    }
}
