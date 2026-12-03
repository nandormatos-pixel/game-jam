using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class FishingNet : HazardArea
    {
        [SerializeField, Range(.1f,1f)] private float speedMultiplier = .45f;
        protected override Color BaseColor => new Color(.85f,.75f,.48f,.9f);
        protected override HazardArt.Kind ArtKind => HazardArt.Kind.Net;
        public override void ModifyMovement(ref float slow, ref Vector2 flow) { slow=Mathf.Min(slow,speedMultiplier); }
        // Optional hook for a future projectile or interaction system.
        public void RemoveNet() { gameObject.SetActive(false); Destroy(gameObject); }
    }
}
