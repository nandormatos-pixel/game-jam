using UnityEngine;

namespace Abyss.CreatureLab
{
    public enum CreatureSpecies { Eel, Fish, Jellyfish }

    [CreateAssetMenu(menuName = "Abyss Creature Lab/Perfil visual", fileName = "Perfil visual")]
    public sealed class EelProfile : ScriptableObject
    {
        public CreatureSpecies species;
        public int seed = 1407;

        [Header("Anatomía (unidades de Unity)")]
        [Range(2f, 7f)] public float length = 4.25f;
        [Range(.18f, .65f)] public float thickness = .43f;
        [Range(10, 32)] public int segments = 19;
        [Range(.6f, 1.4f)] public float headLength = 1f;
        [Range(.55f, 1.5f)] public float eyeSize = 1f;
        [Range(.65f, 1.35f)] public float eyeShape = .9f;
        [Range(0f, 1.5f)] public float finSize = .95f;
        [Range(0, 9)] public int photophores = 5;

        [Header("Medusa")]
        [Range(3, 8)] public int tentacleCount = 6;
        [Range(.45f, 2.8f)] public float tentacleLength = 1.75f;
        [Range(.05f, .3f)] public float pulse = .16f;

        [Header("Paleta")]
        public Color outline = new Color(.041f, .085f, .133f);
        public Color back = new Color(.13f, .27f, .38f);
        public Color flank = new Color(.23f, .52f, .55f);
        public Color belly = new Color(.72f, .79f, .66f);
        public Color fin = new Color(.42f, .67f, .62f);
        public Color iris = new Color(1f, .66f, .31f);
        public Color emission = new Color(.44f, 1f, .85f);
        [Range(0f, 2f)] public float glow = .55f;

        [Header("Nado y orientación")]
        [Min(.1f)] public float cruiseSpeed = 3.6f;
        [Range(.1f, 2.5f)] public float frequency = 1.18f;
        [Range(0f, 65f)] public float amplitude = 31f;
        [Range(0f, 1f)] public float flexibility = .73f;
        [Range(0f, 1f)] public float inertia = .68f;
        [Range(1f, 16f)] public float damping = 7f;
        [Range(90f, 650f)] public float turnRate = 335f;
        [Range(0f, 60f)] public float maxPitch = 43f;
    }
}
