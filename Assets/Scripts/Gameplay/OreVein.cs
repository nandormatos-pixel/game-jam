using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class OreVein : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Sprite[] frames;
        private Func<bool> release;

        public string OreName { get; private set; }
        public Vector2 DrillPoint { get; private set; }

        internal void Configure(bool gold, Vector2 inward, Func<bool> releaseMinerals)
        {
            visual = GetComponent<SpriteRenderer>();
            visual.flipX = inward.x < 0f;
            visual.sortingOrder = 4;
            frames = GatheringArt.Ore(gold);
            visual.sprite = frames.Length == 0 ? null : frames[0];
            DrillPoint = (Vector2)transform.position + inward * .95f;
            OreName = gold ? "Mena de oro" : "Mena de hierro";
            release = releaseMinerals;
        }

        internal bool TryBreak()
        {
            if (!isActiveAndEnabled || release == null || !release())
                return false;

            gameObject.SetActive(false);
            return true;
        }

        private void Update()
        {
            if (frames != null && frames.Length > 0)
                visual.sprite = frames[(int)(Time.time * 6f) % frames.Length];
        }
    }
}
