using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(EnemyNavigation), typeof(CapsuleCollider2D))]
    internal sealed class RangedDiver : MonoBehaviour
    {
        private const float Windup = .28f;
        private const float AttackLength = .76f;
        private PlayerHealth target;
        private EnemyHealth health;
        private EnemyMotor motor;
        private EnemyNavigation navigation;
        private Projectile projectile;
        private SpriteRenderer visual;
        private Sprite[] swimFrames, attackFrames;
        private Vector2 aim = Vector2.right;
        private float speed, range, preferredDistance, cooldown, strafeSign;
        private float nextAttack, attackStarted = float.NegativeInfinity, nextTurn;
        private int damage;
        private bool launched;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            navigation = GetComponent<EnemyNavigation>();
            motor = GetComponent<EnemyMotor>();
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sortingOrder = 13;
            GetComponent<Rigidbody2D>().interpolation = RigidbodyInterpolation2D.Interpolate;
            var hitbox = GetComponent<CapsuleCollider2D>();
            hitbox.direction = CapsuleDirection2D.Horizontal;
            hitbox.size = new Vector2(1.05f, .75f);
        }

        public void Configure(PlayerHealth player, Projectile shot, Sprite[] swim, Sprite[] attack,
            float moveSpeed, float attackRange, float preferred, bool green, bool elite, float healthMultiplier, int index)
        {
            target = player;
            projectile = shot;
            swimFrames = swim;
            attackFrames = attack;
            speed = moveSpeed * (green ? 1.07f : 1f) * (elite ? 1.12f : 1f);
            range = Mathf.Max(1f, attackRange);
            preferredDistance = Mathf.Clamp(preferred, .8f, range - .1f);
            cooldown = green ? 1.64f : 1.91f;
            damage = Mathf.RoundToInt((green ? 11f : 8f) * (elite ? 1.4f : 1f));
            health.ApplyHealthMultiplier(healthMultiplier * (green ? 1.2f : 1f) * (elite ? 1.35f : 1f));
            strafeSign = index % 2 == 0 ? -1f : 1f;
            nextTurn = Time.time + 2.6f + index * .31f;
            nextAttack = Time.time + .42f + index * .38f;
            if (swimFrames.Length > 0) visual.sprite = swimFrames[0];
            if (elite) visual.color = new Color(1f, .80f, .68f);
        }

        private void FixedUpdate()
        {
            if (target != null && target.Partner != null)
            {
                target = target.Nearest(transform.position);
            }
            if (health.CurrentHealth == 0) return;
            if (target == null || !target.IsAlive)
            {
                motor.Move(Vector2.zero);
                return;
            }

            Vector2 delta = (Vector2)target.transform.position - (Vector2)transform.position;
            float distance = delta.magnitude;
            if (distance > .01f) aim = delta / distance;

            if (Time.time >= nextTurn)
            {
                strafeSign = -strafeSign;
                nextTurn = Time.time + 2.55f;
            }

            bool clear = navigation.HasClearPath(target.transform.position);
            float attackAge = Time.time - attackStarted;
            if (attackAge >= AttackLength && Time.time >= nextAttack && distance <= range && clear)
            {
                attackStarted = Time.time;
                nextAttack = Time.time + cooldown;
                launched = false;
                attackAge = 0f;
            }

            if (!launched && attackAge >= Windup && attackAge < AttackLength)
            {
                launched = true;
                if (clear && distance <= range * 1.2f) Fire();
            }

            if (distance > range || !clear)
            {
                motor.Move(navigation.DirectionTo(target.transform.position) * speed);
                return;
            }

            Vector2 tangent = Vector2.Perpendicular(aim) * strafeSign;
            float approach = Mathf.Clamp((distance - preferredDistance) * .8f, -.85f, .92f);
            Vector2 movement = tangent * .70f + aim * approach;
            if (!navigation.IsPositionFree((Vector2)transform.position + movement * .8f))
                strafeSign = -strafeSign;
            motor.Move(Vector2.ClampMagnitude(movement, 1f) * speed * (attackAge < AttackLength ? .65f : 1f));
        }

        private void Fire()
        {
            if (projectile == null) return;

            Vector2 muzzle = (Vector2)transform.position + aim * .79f;
            var harpoon = Instantiate(projectile, muzzle, Quaternion.Euler(0f, 0f, AimAngle()), transform.parent);
            harpoon.name = "Arpón del buzo";
            harpoon.transform.localScale = new Vector3(.42f, .11f, 1f);
            if (harpoon.TryGetComponent<SpriteRenderer>(out var renderer))
            {
                renderer.color = new Color(.71f, .93f, 1f);
                renderer.sortingOrder = 14;
            }
            harpoon.Launch(aim, damage, gameObject, 8.4f);
            GameplayAudio.Play("GunShot", .3f, 1.45f);
        }

        private void LateUpdate()
        {
            if (health.CurrentHealth == 0 || swimFrames == null) return;

            float age = Time.time - attackStarted;
            if (age < AttackLength && attackFrames.Length > 0)
            {
                int frame = Mathf.Min(attackFrames.Length - 1, Mathf.FloorToInt(age / AttackLength * attackFrames.Length));
                visual.sprite = attackFrames[frame];
            }
            else if (swimFrames.Length > 0)
                visual.sprite = swimFrames[Mathf.FloorToInt(Time.time * 9f) % swimFrames.Length];

            bool left = aim.x < 0f;
            visual.flipX = left;
            transform.rotation = Quaternion.Euler(0f, 0f, AimAngle() - (left ? 180f : 0f));
        }

        private float AimAngle() => Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
    }
}
