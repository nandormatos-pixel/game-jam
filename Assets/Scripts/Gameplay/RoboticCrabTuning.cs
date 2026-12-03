using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [CreateAssetMenu(menuName = "ODS 14/Cangrejo robótico")]
    internal sealed class RoboticCrabTuning : ScriptableObject
    {
        [Serializable]
        internal sealed class Parts
        {
            public Sprite body;
            public Sprite[] arms, claws, legs, feet;
        }

        [Serializable]
        internal sealed class Timing
        {
            [Min(.12f)] public float windup, strike, recovery;
            [Min(1)] public int damage;
        }

        public Parts[] phases;
        [Header("Salud y escala")]
        [Range(.1f, .95f)] public float phaseTwo = 2f / 3f;
        [Range(.05f, .90f)] public float phaseThree = 1f / 3f;
        [Range(.85f, 1.6f)] public float size = 1.38f;
        [Min(.1f)] public float healthScale = 3f;
        [Header("Movimiento y transiciones")]
        [Min(.1f)] public float movementSpeed = 6f;
        [Min(.12f)] public float arrivalSeconds = 1.05f;
        [Min(.12f)] public float transitionSeconds = .38f;
        [Header("Ataques")]
        public Timing pincer, pressure, ram;
        [Header("Audio")]
        [Range(0f, 1f)] public float volume = .45f;
        public AudioClip impact, phaseFault, collapse;

        internal float ThirdThreshold => Mathf.Min(phaseThree, phaseTwo - .01f);
    }
}
