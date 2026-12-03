using UnityEngine;

namespace Abyss.CreatureLab
{
    internal sealed class EelSpine
    {
        public Vector2[] Points { get; private set; }
        public float Phase { get; private set; }
        public float Speed { get; private set; }

        private Vector2[] previous;
        private Vector2 lastAnchor;
        private Vector2 lastVelocity;
        private Vector2 tailHeading;
        private float acceleration;
        private float length;
        private float turnSign = 1f;

        public void Reset(Vector2 anchor, Vector2 tailDirection, EelProfile profile, float lengthScale = 1f, int phaseOffset = 0)
        {
            int count = profile.segments + 1;
            if (Points == null || Points.Length != count)
            {
                Points = new Vector2[count];
                previous = new Vector2[count];
            }
            length = profile.length * lengthScale;
            for (int i = 0; i < count; i++)
                Points[i] = previous[i] = anchor + tailDirection * (i * length / (count - 1));

            uint seed = unchecked((uint)(profile.seed + phaseOffset) * 2654435761u);
            Phase = (seed & 65535u) / 65536f * Mathf.PI * 2f;
            lastAnchor = anchor;
            lastVelocity = Vector2.zero;
            tailHeading = tailDirection;
            acceleration = Speed = 0f;
        }

        public void Step(Vector2 anchor, Vector2 velocity, Vector2 restDirection, EelProfile profile, float dt, float lengthScale = 1f,
            float flowScale = 1f, int phaseOffset = 0, float widthScale = 1f)
        {
            if (Points == null || Points.Length != profile.segments + 1 ||
                Mathf.Abs(length - profile.length * lengthScale) > .001f ||
                (anchor - lastAnchor).sqrMagnitude > Mathf.Max(4f, profile.length * profile.length))
            {
                Reset(anchor, restDirection, profile, lengthScale, phaseOffset);
                return;
            }

            Speed = Mathf.Lerp(Speed, Mathf.Clamp01(velocity.magnitude / profile.cruiseSpeed), Ease(5f, dt));
            float speedChange = (velocity.magnitude - lastVelocity.magnitude) / dt;
            acceleration = Mathf.Lerp(acceleration, Mathf.Clamp(speedChange / 12f, -1f, 1f), Ease(8f, dt));
            lastVelocity = velocity;
            Phase = Mathf.Repeat(Phase + dt * Mathf.PI * 2f * profile.frequency * Mathf.Lerp(.32f, 1.4f, Speed),
                Mathf.PI * 2f);

            int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 120f));
            float step = dt / steps;
            for (int s = 1; s <= steps; s++)
                Solve(Vector2.Lerp(lastAnchor, anchor, s / (float)steps), velocity, restDirection, profile, step, flowScale, widthScale);
            lastAnchor = anchor;
        }

        private void Solve(Vector2 anchor, Vector2 velocity, Vector2 restDirection, EelProfile profile, float dt, float flowScale, float widthScale)
        {
            float distance = length / (Points.Length - 1);
            float followFlow = Mathf.SmoothStep(0f, .66f, Speed) * flowScale;
            Vector2 goal = velocity.sqrMagnitude > .015f
                ? Vector2.Lerp(restDirection, -velocity.normalized, followFlow).normalized : restDirection;
            float angle = Vector2.SignedAngle(tailHeading, goal);
            if (Mathf.Abs(angle) > 167f)
                angle = turnSign * Mathf.Abs(angle);
            else if (Mathf.Abs(angle) > 8f)
                turnSign = Mathf.Sign(angle);
            tailHeading = Rotate(tailHeading, Mathf.Clamp(angle, -profile.turnRate * dt, profile.turnRate * dt));

            Vector2 parentDirection = tailHeading;
            Vector2 oldParent = Points[0];
            Points[0] = anchor;
            float inertia = Mathf.Lerp(.18f, .9f, profile.inertia) * Mathf.Exp(-profile.damping * dt);
            float drive = Ease(Mathf.Lerp(27f, 9f, profile.flexibility), dt);
            for (int i = 1; i < Points.Length; i++)
            {
                float along = i / (float)(Points.Length - 1);
                Vector2 old = Points[i];
                Vector2 oldDirection = (old - oldParent).normalized;
                float wave = Mathf.Sin(Phase - along * 8f) * profile.amplitude *
                    Mathf.Lerp(.12f, 1f, Speed) * Mathf.Lerp(.3f, 1.2f, along);
                float bank = Mathf.Sin(along * Mathf.PI) * Mathf.Max(0f, -acceleration) * 19f * turnSign;
                // Ease the proximal guide, then propagate its path one link at a time.
                Vector2 guide = Rotate(tailHeading, wave + bank);
                if (i > 1)
                {
                    float bias = Mathf.Lerp(.36f, .14f, along);
                    guide = Rotate(parentDirection, Vector2.SignedAngle(parentDirection, guide) * bias);
                }
                Vector2 predicted = old + (old - previous[i]) * inertia;
                Vector2 desired = Points[i - 1] + guide * distance;
                Vector2 offset = Vector2.Lerp(predicted, desired, drive) - Points[i - 1];
                Vector2 direction = offset.sqrMagnitude > 1e-8f ? offset.normalized : oldDirection;
                if (direction == Vector2.zero) direction = guide;
                float bend = i == 1 ? 32f : Mathf.Lerp(24f, 51f, profile.flexibility);
                if (i > 1)
                {
                    // Keep the minimum bend radius wider than the proximal skin ribbon.
                    float width = profile.thickness * widthScale * Mathf.Pow(1f-along, 1.28f) + .045f;
                    bend = Mathf.Min(bend, Mathf.Atan2(distance, width) * Mathf.Rad2Deg * .88f);
                }
                float relative = Mathf.Clamp(Vector2.SignedAngle(parentDirection, direction), -bend, bend);
                direction = Rotate(parentDirection, relative);
                Points[i] = Points[i - 1] + direction * distance;
                previous[i] = old;
                oldParent = old;
                parentDirection = direction;
            }
        }

        private static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        internal static Vector2 Rotate(Vector2 value, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            return new Vector2(value.x * cos - value.y * sin, value.x * sin + value.y * cos);
        }
    }
}
