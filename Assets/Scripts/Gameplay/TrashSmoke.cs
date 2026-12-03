using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class TrashSmoke : MonoBehaviour
    {
        private const int PuffCount = 8;
        private SpriteRenderer[] puffs;
        private Sprite pixel;

        private void Awake()
        {
            pixel = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                Vector2.one * .5f, Texture2D.whiteTexture.width);
            puffs = new SpriteRenderer[PuffCount];
            var parent = GetComponent<SpriteRenderer>();
            for (int i = 0; i < puffs.Length; i++)
            {
                var puff = new GameObject("Humo").AddComponent<SpriteRenderer>();
                puff.transform.SetParent(transform, false);
                puff.sprite = pixel;
                puff.sortingLayerID = parent.sortingLayerID;
                puff.sortingOrder = parent.sortingOrder - 1;
                puffs[i] = puff;
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                float age = Mathf.Repeat(Time.time * .42f + i / (float)PuffCount, 1f);
                float drift = Mathf.Sin(i * 2.1f + age * 4f) * (.06f + age * .15f);
                float size = Mathf.Lerp(.10f, .30f, age);
                var puff = puffs[i];
                puff.transform.localPosition = new Vector3(Mathf.Round(drift * 16f) / 16f,
                    Mathf.Round((.10f + age * 1.15f) * 16f) / 16f, 0f);
                puff.transform.localScale = Vector3.one * (Mathf.Round(size * 16f) / 16f);
                puff.color = new Color(.035f, .045f, .05f, .32f * (1f - age));
            }
        }

        private void OnDestroy()
        {
            if (pixel != null) Destroy(pixel);
        }
    }
}
