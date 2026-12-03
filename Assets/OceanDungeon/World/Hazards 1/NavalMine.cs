using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class NavalMine : HazardArea
    {
        [SerializeField, Min(.1f)] private float activationRadius=.65f;
        [SerializeField, Min(.1f)] private float fuseTime=.65f;
        [SerializeField, Min(.1f)] private float blastRadius=1.5f;
        [SerializeField, Min(0)] private float damage=25f;
        private bool armed, spent;
        private float elapsed;
        protected override Color BaseColor => new Color(.78f,.81f,.84f,1);
        protected override HazardArt.Kind ArtKind => HazardArt.Kind.Mine;
        private void Reset() { size=new Vector2(.9f,.9f); }
        public float BlastRadius => blastRadius;
        public float ActivationRadius => activationRadius;
        internal event System.Action<NavalMine> Detonated;
        public void ConfigureSize(Vector2 value) { size=value; }
        public void TriggerMine() { if(!spent && !armed) { armed=true; elapsed=0; } }
        private void FixedUpdate()
        {
            if(spent)return;
            if(!armed)
            {
                foreach(var target in HazardTarget.Active)
                    if(target!=null && target.IsAlive && Vector2.Distance(target.Position,transform.position)<=activationRadius) { TriggerMine(); break; }
            }
            if(!armed)return;
            elapsed+=Time.fixedDeltaTime;
            Tint(Color.Lerp(new Color(1,.45f,.12f),Color.red,Mathf.PingPong(elapsed*9,1)));
            if(elapsed<fuseTime)return;
            spent=true;
            foreach(var target in HazardTarget.Active.ToArray())
                if(target!=null && target.isActiveAndEnabled && target.IsAlive && Vector2.Distance(target.Position,transform.position)<=blastRadius) target.ReceiveDamage(damage);
            if (Detonated != null) Detonated.Invoke(this);
            else MakeFallbackFlash();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        private void MakeFallbackFlash()
        {
            var flash=new GameObject("Mine flash"); flash.transform.SetParent(transform.parent,false); flash.transform.position=transform.position;
            flash.transform.localScale=Vector3.one*blastRadius*2f;
            var sr=flash.AddComponent<SpriteRenderer>();sr.sprite=HazardArt.Get(HazardArt.Kind.Disc);sr.color=new Color(1,.43f,.12f,.85f);sr.sortingOrder=8;
            Destroy(flash,.18f);
        }
        protected override void OnDrawGizmosSelected() { base.OnDrawGizmosSelected(); Gizmos.color=Color.yellow;Gizmos.DrawWireSphere(transform.position,activationRadius);Gizmos.color=Color.red;Gizmos.DrawWireSphere(transform.position,blastRadius); }
    }
}
