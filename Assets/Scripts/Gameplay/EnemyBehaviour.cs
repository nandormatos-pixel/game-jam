using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
    public sealed class EnemyBehaviour : MonoBehaviour
    {
        public enum Kind { Chaser, Shooter, Mine }
        [SerializeField] private Kind kind;
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField, Min(0f)] private float desiredDistance = 3f;
        [SerializeField, Min(0f)] private float distanceTolerance = .4f;
        [SerializeField, Min(0f)] private float detectionRadius = 1.2f;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField, Min(.01f)] private float attackInterval = 1f;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform firePoint;
        private Rigidbody2D body;
        private PlayerHealth target;
        private float nextAttack;
        private float damageMultiplier = 1f;
        private float speedMultiplier = 1f;
        private bool detonated;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        public void Configure(PlayerHealth player, float healthMultiplier, float damageScale, float speedScale)
        {
            target = player;
            damageMultiplier = Mathf.Max(0f, damageScale);
            speedMultiplier = Mathf.Max(0f, speedScale);
            GetComponent<EnemyHealth>().ApplyHealthMultiplier(healthMultiplier);
        }

        private int Damage => Mathf.Max(0, Mathf.RoundToInt(damage * damageMultiplier));

        private void FixedUpdate()
        {
            if (target == null || !target.IsAlive)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }
            Vector2 delta = (Vector2)target.transform.position - body.position;
            float distance = delta.magnitude;
            if (kind == Kind.Mine)
            {
                body.linearVelocity = Vector2.zero;
                if (!detonated && distance <= detectionRadius)
                {
                    detonated = true;
                    GameplayAudio.Play("CrabHit", .4f, .7f);
                    target.TakeDamage(Damage);
                    GetComponent<EnemyHealth>().TakeDamage(int.MaxValue);
                }
                return;
            }

            Vector2 direction = distance > .001f ? delta / distance : Vector2.zero;
            if (kind == Kind.Chaser)
                body.linearVelocity = direction * speed * speedMultiplier;
            else
            {
                float move = distance > desiredDistance + distanceTolerance ? 1f :
                    distance < desiredDistance - distanceTolerance ? -1f : 0f;
                body.linearVelocity = direction * (move * speed * speedMultiplier);
                if (Time.time >= nextAttack && projectilePrefab != null && firePoint != null && distance > .001f)
                {
                    var shot = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                    shot.Launch(direction, Damage, gameObject);
                    GameplayAudio.Play("GunShot", .25f, 1.6f);
                    nextAttack = Time.time + Mathf.Max(.01f, attackInterval);
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (kind != Kind.Chaser || target == null || !target.IsAlive || Time.time < nextAttack) return;
            if (collision.collider.GetComponentInParent<PlayerHealth>() != target) return;
            target.TakeDamage(Damage);
            nextAttack = Time.time + Mathf.Max(.01f, attackInterval);
        }
    }
}
