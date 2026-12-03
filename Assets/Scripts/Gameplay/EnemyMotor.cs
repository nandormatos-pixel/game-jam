using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyMotor : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float acceleration = 8f;
        private Rigidbody2D body;
        private Vector2 desiredVelocity;
        public Vector2 Velocity => body.linearVelocity;
        public Vector2 Acceleration { get; private set; }
        public Vector2 Direction { get; private set; } = Vector2.right;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        public void Move(Vector2 velocity) => desiredVelocity = velocity;

        private void FixedUpdate()
        {
            Vector2 before = body.linearVelocity;
            body.linearVelocity = Vector2.MoveTowards(before, desiredVelocity, acceleration * Time.fixedDeltaTime);
            Acceleration = (body.linearVelocity - before) / Time.fixedDeltaTime;
            if (body.linearVelocity.sqrMagnitude > .01f)
                Direction = body.linearVelocity.normalized;
        }
    }
}
