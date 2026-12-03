using Abyss.CreatureLab;
using UnityEngine;

namespace ODS14.Gameplay
{
    public sealed class EelAnimationAdapter : MonoBehaviour
    {
        [SerializeField] private EelVisual visual;
        [SerializeField, Min(.01f)] private float referenceSpeed = 3f;
        [SerializeField, Min(.01f)] private float referenceAcceleration = 8f;
        [SerializeField, Min(.01f)] private float response = 5f;
        [SerializeField, Min(0f)] private float intensityMultiplier = 1f;
        [SerializeField, Min(0f)] private float frequencyMultiplier = 1f;
        [SerializeField, Min(0f)] private float flexibilityMultiplier = 1f;
        [Header("Eye signals")]
        [SerializeField] private Color detectedIris = new Color(1f, .85f, .15f);
        [SerializeField] private Color chargeIris = new Color(1f, .12f, .08f);
        private Color idleIris;
        private EelProfile instance;
        private EnemyMotor motor;
        private EnemyBrain brain;
        private float amplitude;
        private float frequency;
        private float flexibility;
        internal bool IsJellyfish => visual != null && visual.Profile != null &&
            visual.Profile.species == CreatureSpecies.Jellyfish;

        private void Awake()
        {
            motor = GetComponent<EnemyMotor>();
            brain = GetComponent<EnemyBrain>();
            if (visual == null || visual.Profile == null) { enabled = false; return; }
            instance = Instantiate(visual.Profile);
            idleIris = instance.iris;
            amplitude = instance.amplitude;
            frequency = instance.frequency;
            flexibility = instance.flexibility;
            visual.SetRuntimeProfile(instance);
        }

        internal void ApplyElitePalette(float strength = 1f)
        {
            if (instance == null)
                return;

            instance.outline = Color.Lerp(instance.outline, new Color(.18f, .035f, .23f), strength);
            instance.back = Color.Lerp(instance.back, new Color(.47f, .12f, .55f), strength);
            instance.flank = Color.Lerp(instance.flank, new Color(.94f, .26f, .66f), strength);
            instance.belly = Color.Lerp(instance.belly, new Color(1f, .78f, .55f), strength);
            instance.fin = Color.Lerp(instance.fin, new Color(1f, .43f, .20f), strength);
            instance.emission = Color.Lerp(instance.emission, new Color(1f, .50f, .26f), strength);
        }

        internal void ApplyWildlifeAppearance(float size, float hue, float strength)
        {
            if (instance == null) return;

            visual.SetDisplayScale(size);
            Color tint = Color.HSVToRGB(hue, .54f, .88f);
            instance.back = BlendTint(instance.back, tint * .6f, strength);
            instance.flank = BlendTint(instance.flank, tint, strength);
            instance.fin = BlendTint(instance.fin, tint, strength);
            instance.emission = BlendTint(instance.emission, tint, strength);
            visual.ResetPose();
        }

        internal void ApplyDepthPalette(int floor)
        {
            if (instance == null) return;
            Color shadow = floor == 1 ? new Color(.08f, .27f, .27f) : floor == 2
                ? new Color(.18f, .23f, .34f) : new Color(.17f, .13f, .33f);
            Color midtone = floor == 1 ? new Color(.28f, .65f, .59f) : floor == 2
                ? new Color(.37f, .49f, .61f) : new Color(.34f, .29f, .60f);
            instance.outline = BlendTint(instance.outline, shadow, .24f);
            instance.back = BlendTint(instance.back, shadow, .40f);
            instance.flank = BlendTint(instance.flank, midtone, .36f);
            instance.belly = BlendTint(instance.belly, midtone, .21f);
            instance.fin = BlendTint(instance.fin, midtone, .26f);
        }

        private static Color BlendTint(Color original, Color tint, float strength)
        {
            tint.a = original.a;
            return Color.Lerp(original, tint, strength);
        }

        private void Update()
        {
            if (brain.Target != null && brain.Target.IsAlive &&
                brain.State != EnemyBrain.EnemyState.Patrol && brain.State != EnemyBrain.EnemyState.Charge)
                visual.SetLookDirection(brain.Target.transform.position - visual.transform.position);
            else
                visual.SetLookDirection(Vector2.zero);

            float speed = Mathf.Clamp01(motor.Velocity.magnitude / Mathf.Max(.01f, referenceSpeed));
            float acceleration = Mathf.Clamp01(motor.Acceleration.magnitude / Mathf.Max(.01f, referenceAcceleration));
            float charge = brain.State == EnemyBrain.EnemyState.Charge ? 1f : 0f;
            float blend = 1f - Mathf.Exp(-response * Time.deltaTime);
            Color iris = brain.State == EnemyBrain.EnemyState.Patrol ? idleIris :
                brain.State == EnemyBrain.EnemyState.Prepare || brain.State == EnemyBrain.EnemyState.Charge ?
                chargeIris : detectedIris;
            instance.iris = Color.Lerp(instance.iris, iris, blend);
            instance.amplitude = Mathf.Lerp(instance.amplitude, amplitude * intensityMultiplier * (.65f + .35f * speed + .15f * acceleration), blend);
            instance.frequency = Mathf.Lerp(instance.frequency, frequency * frequencyMultiplier * (.7f + .3f * speed + .15f * charge), blend);
            instance.flexibility = Mathf.Lerp(instance.flexibility, Mathf.Clamp01(flexibility * flexibilityMultiplier * (1f + .1f * acceleration)), blend);
        }

        private void OnDestroy()
        {
            if (instance != null) Destroy(instance);
        }
    }
}


