using System.Collections.Generic;
using UnityEngine;

namespace OceanDungeon.World
{
    public abstract class HazardArea : MonoBehaviour
    {
        internal static readonly List<HazardArea> Active = new List<HazardArea>();
        [SerializeField] protected Vector2 size = new Vector2(1.5f, 1.5f);
        [SerializeField] private Sprite visualOverride;
        private SpriteRenderer art;
        protected virtual bool Ellipse => true;
        protected abstract Color BaseColor { get; }
        protected virtual HazardArt.Kind ArtKind => HazardArt.Kind.Disc;
        public Vector2 Size => new Vector2(Mathf.Max(.1f, size.x), Mathf.Max(.1f, size.y));
        protected virtual void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        protected virtual void OnDisable() { Active.Remove(this); }
        protected virtual void Start()
        {
            var child = new GameObject("Hazard visual");
            child.transform.SetParent(transform, false);
            child.transform.localScale = Size;
            art = child.AddComponent<SpriteRenderer>();
            art.sprite = visualOverride != null ? visualOverride : HazardArt.Get(ArtKind);
            art.sortingOrder = 3;
            art.color = BaseColor;
        }
        protected void Tint(Color color) { if (art != null) art.color = color; }
        public bool Contains(Vector2 worldPosition)
        {
            Vector2 p = transform.InverseTransformPoint(worldPosition);
            p = new Vector2(p.x / (Size.x * .5f), p.y / (Size.y * .5f));
            return Ellipse ? p.sqrMagnitude <= 1f : Mathf.Abs(p.x) <= 1f && Mathf.Abs(p.y) <= 1f;
        }
        public virtual void ModifyMovement(ref float slow, ref Vector2 flow) { }
        protected void DamageInside(float amount)
        {
            // Snapshot because a damage listener can disable or destroy a target.
            var targets = HazardTarget.Active.ToArray();
            foreach (var t in targets)
                if (t != null && t.isActiveAndEnabled && t.IsAlive && Contains(t.Position)) t.ReceiveDamage(amount);
        }
        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = BaseColor;
            var old = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            if (Ellipse)
            {
                Vector3 prev = new Vector3(Size.x*.5f, 0, 0);
                for(int i=1;i<=40;i++) { float a=i*Mathf.PI*2/40; var p=new Vector3(Mathf.Cos(a)*Size.x*.5f,Mathf.Sin(a)*Size.y*.5f,0); Gizmos.DrawLine(prev,p); prev=p; }
            }
            else Gizmos.DrawWireCube(Vector3.zero, new Vector3(Size.x, Size.y, 0));
            Gizmos.matrix = old;
        }
    }
}
