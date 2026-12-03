using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class FloorSpiral : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Sprite[] frames;

        public static void Attach(DoorTrigger door, Sprite[] animation)
        {
            if (door == null || animation.Length == 0) return;

            var art = new GameObject("Espiral de descenso");
            art.transform.SetParent(door.transform, false);
            Vector3 markerScale = door.transform.localScale;
            art.transform.localScale = new Vector3(1f / markerScale.x, 1f / markerScale.y, 1f);
            var spiral = art.AddComponent<FloorSpiral>();
            spiral.frames = animation;
            spiral.visual = art.AddComponent<SpriteRenderer>();
            spiral.visual.sortingOrder = 7;
            spiral.visual.sprite = animation[0];
            if (door.TryGetComponent<SpriteRenderer>(out var marker)) marker.enabled = false;
        }

        private void Update()
        {
            visual.sprite = frames[Mathf.FloorToInt(Time.time * 12f) % frames.Length];
        }
    }
}
