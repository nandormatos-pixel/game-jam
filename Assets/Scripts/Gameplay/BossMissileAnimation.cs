using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class BossMissileAnimation : MonoBehaviour
    {
        private SpriteRenderer appearance;
        private Sprite[] frames;
        private float age;

        public void Configure(SpriteRenderer renderer, Sprite[] animation)
        {
            appearance = renderer;
            frames = animation;
            appearance.sprite = frames[0];
        }

        private void Update()
        {
            age += Time.deltaTime;
            int frame = Mathf.FloorToInt(age * 16f);
            // Play ignition once, then cycle through the lit engine frames.
            appearance.sprite = frames[frame < frames.Length ? frame : 4 + (frame - 4) % (frames.Length - 4)];
        }
    }
}
