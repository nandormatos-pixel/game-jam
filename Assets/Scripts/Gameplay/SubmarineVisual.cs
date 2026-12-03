using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SubmarineVisual : MonoBehaviour
    {
        [SerializeField] private Sprite[] idle;
        [SerializeField] private Sprite[] cruising;
        [SerializeField] private Sprite[] rising;
        [SerializeField] private Sprite[] diving;
        [SerializeField] private Sprite[] damage;
        [SerializeField] private Sprite[] bubbles;
        [SerializeField] private Sprite[] thrust;
        [SerializeField] private SpriteRenderer exhaust;
        [SerializeField, Min(.01f)] private float pitchResponse = 5f;
        [SerializeField, Range(0f, 10f)] private float extraPitch = 3f;

        private PlayerController controller;
        private PlayerHealth health;
        private Rigidbody2D body;
        private SpriteRenderer hull;
        private Quaternion restRotation;
        private int previousHealth;
        private float pitch;
        private float damageTime = float.PositiveInfinity;
        private float thrustTime;

        internal Sprite WorkshopPortrait => idle != null && idle.Length > 0 ? idle[0] : null;
        internal Vector2 BowDirection => Quaternion.Euler(0f, 0f, pitch * 13f *
            (controller.FacingRight ? 1f : -1f)) * (controller.FacingRight ? Vector3.right : Vector3.left);
        internal Vector2 BowPosition => (Vector2)hull.bounds.center +
            BowDirection * (hull.bounds.extents.x * .82f) + Vector2.up * .07f;

        private void Awake()
        {
            controller = GetComponentInParent<PlayerController>();
            health = controller.GetComponent<PlayerHealth>();
            body = controller.GetComponent<Rigidbody2D>();
            hull = GetComponent<SpriteRenderer>();
            restRotation = transform.localRotation;
        }

        private void Start() => previousHealth = health.CurrentHealth;

        private void LateUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            float speed = velocity.magnitude;
            float maxSpeed = Mathf.Max(.01f, controller.MaxSpeed);
            bool moving = speed > .08f;
            float verticalSpeed = moving ? Mathf.Clamp(velocity.y / maxSpeed, -1f, 1f) : 0f;
            pitch = Mathf.MoveTowards(pitch, verticalSpeed, pitchResponse * Time.deltaTime);
            bool vertical = Mathf.Abs(pitch) > .12f;

            if (health.CurrentHealth < previousHealth) damageTime = 0f;
            previousHealth = health.CurrentHealth;
            const float damageFps = 12f;
            bool takingDamage = damageTime < damage.Length / damageFps;
            float tilt = pitch * extraPitch;

            if (takingDamage)
            {
                hull.sprite = damage[Mathf.FloorToInt(damageTime * damageFps)];
                damageTime += Time.deltaTime;
                // The damage frames are level, while the vertical frames already contain tilt.
                tilt += pitch * 10f;
            }
            else if (vertical)
            {
                Sprite[] poses = pitch > 0f ? rising : diving;
                hull.sprite = poses[Mathf.RoundToInt(Mathf.Abs(pitch) * (poses.Length - 1))];
            }
            else
            {
                hull.sprite = moving ? Loop(cruising, 12f) : Loop(idle, 8f);
            }

            float facing = controller.FacingRight ? 1f : -1f;
            transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, tilt * facing);

            Vector2 input = controller.MoveInput;
            bool accelerating = moving && !vertical && !takingDamage && speed < maxSpeed * .8f &&
                input.sqrMagnitude > .85f && Vector2.Dot(velocity / speed, input) > .85f;
            if (accelerating)
            {
                int frame = Mathf.Min(thrust.Length - 1, Mathf.FloorToInt(thrustTime * 14f));
                exhaust.sprite = thrust[frame];
                thrustTime += Time.deltaTime;
            }
            else
            {
                thrustTime = 0f;
                exhaust.sprite = !moving && !vertical && !takingDamage && health.IsAlive
                    ? Loop(bubbles, 6f) : null;
            }
        }

        private static Sprite Loop(Sprite[] frames, float fps) =>
            frames[Mathf.FloorToInt(Time.time * fps) % frames.Length];
    }
}
