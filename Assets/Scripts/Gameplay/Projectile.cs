using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 20f;
        [SerializeField, Min(0.01f)] private float lifetime = 3f;
        private GameObject owner;
        private int damage;
        private bool hit;
        private bool targetsPlayer;

        public float Speed => speed;

        public void Launch(Vector2 direction, int amount, GameObject emitter) =>
            Launch(direction, amount, emitter, Speed);

        internal void Launch(Vector2 direction, int amount, GameObject emitter, float launchSpeed)
        {
            owner = emitter;
            damage = amount;
            targetsPlayer = emitter.GetComponentInParent<EnemyHealth>() != null;
            var body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            foreach (Collider2D ownCollider in emitter.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(GetComponent<Collider2D>(), ownCollider);
            if (!targetsPlayer && emitter.TryGetComponent<LocalPilot>(out var pilot) && pilot.Partner != null)
            {
                var partnerHull = pilot.Partner.GetComponent<Collider2D>();
                if (partnerHull != null) Physics2D.IgnoreCollision(GetComponent<Collider2D>(), partnerHull);
            }
            body.linearVelocity = direction.normalized * launchSpeed;
            Destroy(gameObject, lifetime);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (hit || owner != null && collision.collider.transform.IsChildOf(owner.transform)) return;
            hit = true;
            if (targetsPlayer)
                collision.collider.GetComponentInParent<PlayerHealth>()?.TakeDamage(damage);
            else
                collision.collider.GetComponentInParent<EnemyHealth>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
