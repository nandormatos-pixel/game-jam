using UnityEngine;

namespace Abyss.CreatureLab
{
    internal sealed class CreatureAppendages
    {
        public int Count { get; private set; }
        public float BellWidth { get; private set; }
        public float BellHeight { get; private set; }

        private readonly EelSpine[] tentacles = new EelSpine[8];
        private int seed;

        public Vector2[] Points(int i) => tentacles[i].Points;

        public void Step(Vector2 center, Vector2 velocity, EelSpine clock, EelProfile profile, float dt)
        {
            int count = Mathf.Clamp(profile.tentacleCount, 3, tentacles.Length);
            float pulse = Mathf.Sin(clock.Phase) * Mathf.Clamp(profile.pulse * profile.amplitude / 30f, 0f, .32f);
            BellWidth = profile.headLength * (.91f - pulse * .65f);
            BellHeight = profile.thickness * (1.36f + pulse);
            bool reset = dt <= 0f || count != Count || seed != profile.seed;
            Count = count;
            seed = profile.seed;
            for (int i = 0; i < count; i++)
            {
                float across = 2f*i/(count-1)-1f;
                Vector2 root = center + new Vector2(across * BellWidth * .82f, -BellHeight * (.39f - .05f*Mathf.Abs(across)));
                Vector2 rest = new Vector2(across*.24f,-1f).normalized;
                float scale = profile.tentacleLength / profile.length * (1f-.22f*Mathf.Abs(across));
                EelSpine chain = tentacles[i] ??= new EelSpine();
                if (reset) chain.Reset(root,rest,profile,scale,i*137);
                else chain.Step(root,velocity,rest,profile,dt,scale,.32f,i*137,.14f);
            }
        }
    }
}
