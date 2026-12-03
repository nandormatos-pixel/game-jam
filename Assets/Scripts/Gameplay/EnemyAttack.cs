using UnityEngine;

namespace ODS14.Gameplay
{
    public sealed class EnemyAttack : MonoBehaviour
    {
        [SerializeField, Min(0)] private int damage = 10;
        [SerializeField, Min(.1f)] private float contactHitInterval = .9f;
        [SerializeField, Min(0f)] private float contactRadius;
        private EnemyBrain brain;
        private float damageMultiplier = 1f;
        private bool hitDuringCharge;
        private bool damagesOnContact;
        private float nextContactHit;

        private void Awake() => brain = GetComponent<EnemyBrain>();

        internal void EnableContactDamage()
        {
            damagesOnContact = true;
            if (contactRadius > 0f && TryGetComponent<CircleCollider2D>(out var body))
                body.radius = Mathf.Max(body.radius, contactRadius);
        }

        public void SetDamageMultiplier(float value) => damageMultiplier = Mathf.Max(0f, value);
        public void BeginCharge() => hitDuringCharge = false;

        private void OnCollisionEnter2D(Collision2D collision) => Hit(collision);
        private void OnCollisionStay2D(Collision2D collision) => Hit(collision);

        private void Hit(Collision2D collision)
        {
            if (!isActiveAndEnabled || brain == null || !brain.IsAggressive) return;
            if (damagesOnContact)
            {
                if (Time.time < nextContactHit) return;
            }
            else if (hitDuringCharge || brain.State != EnemyBrain.EnemyState.Charge)
            {
                return;
            }

            var player = collision.collider.GetComponentInParent<PlayerHealth>();
            if (player == null || player != brain.Target || !player.IsAlive) return;
            hitDuringCharge = true;
            nextContactHit = Time.time + contactHitInterval;
            player.TakeDamage(Mathf.RoundToInt(damage * damageMultiplier));
        }
    }
}
