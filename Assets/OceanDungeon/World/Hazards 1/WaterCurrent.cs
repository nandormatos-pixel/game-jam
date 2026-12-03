using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class WaterCurrent : HazardArea
    {
        [SerializeField, Min(0)] private float speed = 2.5f;
        protected override bool Ellipse => false;
        protected override Color BaseColor => new Color(.28f,.85f,1f,.85f);
        protected override HazardArt.Kind ArtKind => HazardArt.Kind.Current;
        private void Reset() { size = new Vector2(2.8f,1.2f); }
        // Rotate the object to change the direction of flow and its visual arrows.
        public override void ModifyMovement(ref float slow, ref Vector2 flow) { flow += (Vector2)transform.right * speed; }
        public void ConfigureSize(Vector2 value) { size=value; }
    }
}
