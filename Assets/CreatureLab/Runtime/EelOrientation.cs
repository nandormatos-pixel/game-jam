using UnityEngine;

namespace Abyss.CreatureLab
{
    internal sealed class EelOrientation
    {
        public int Facing { get; private set; } = 1;
        public float Pitch { get; private set; }

        private int candidate;
        private float held;

        public Vector2 LocalForward => new Vector2(Facing * Mathf.Cos(Pitch * Mathf.Deg2Rad), Mathf.Sin(Pitch * Mathf.Deg2Rad));
        public Vector2 Up => new Vector2(-Facing * LocalForward.y, Mathf.Abs(LocalForward.x));

        public void LookTowards(Vector2 direction, float dt, EelProfile profile)
        {
            if (Mathf.Abs(direction.x) > .001f)
                Facing = direction.x < 0f ? -1 : 1;
            candidate = 0;
            held = 0f;
            float pitch = Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
            Pitch = Mathf.MoveTowards(Pitch, pitch, profile.turnRate * .68f * dt);
        }

        public void Update(Vector2 velocity, float dt, EelProfile profile)
        {
            float lateral = Mathf.Abs(velocity.x);
            int requested = velocity.x < 0f ? -1 : 1;
            // Vertical motion and a small reversal near zero keep the last facing.
            float enter = Mathf.Max(.22f, Mathf.Abs(velocity.y) * .36f);
            float exit = Mathf.Max(.13f, Mathf.Abs(velocity.y) * .24f);
            if (requested == Facing || lateral < exit)
            {
                held = 0f;
                candidate = 0;
            }
            else if (lateral >= enter || requested == candidate)
            {
                candidate = requested;
                held += dt;
                if (held >= .075f)
                {
                    Facing = candidate;
                    candidate = 0;
                    held = 0f;
                }
            }

            float pitch = Mathf.Clamp(Mathf.Atan2(velocity.y, Mathf.Max(lateral, .55f)) * Mathf.Rad2Deg,
                -profile.maxPitch, profile.maxPitch);
            Pitch = Mathf.MoveTowards(Pitch, pitch, profile.turnRate * .68f * dt);
        }
    }
}

