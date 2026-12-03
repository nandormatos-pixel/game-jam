using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class MineExplosionArt : MonoBehaviour
    {
        private const float FrameSeconds = .078f;
        private SpriteRenderer visual;
        private Sprite[] frames;
        private float started;

        public static void Play(NavalMine mine, Sprite[] animation)
        {
            var effect = new GameObject("Explosión de mina").AddComponent<MineExplosionArt>();
            effect.transform.SetParent(mine.transform.parent, false);
            effect.transform.position = mine.transform.position;
            effect.frames = animation;
            effect.started = Time.time;
            effect.visual = effect.gameObject.AddComponent<SpriteRenderer>();
            effect.visual.sprite = animation[0];
            effect.visual.sortingOrder = 16;
            float diameter = mine.BlastRadius * 2f;
            Vector2 source = animation[0].bounds.size;
            effect.transform.localScale = new Vector3(diameter / source.x, diameter / source.y, 1f);
            Destroy(effect.gameObject, animation.Length * FrameSeconds);
        }

        private void Update()
        {
            int index = Mathf.FloorToInt((Time.time - started) / FrameSeconds);
            visual.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }
    }
}
