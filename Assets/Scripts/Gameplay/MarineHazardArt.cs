using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class MarineHazardArt : MonoBehaviour
    {
        private HazardArea hazard;
        private Sprite[] frames;
        private Sprite[] explosion;
        private SpriteRenderer art;
        private SpriteRenderer cue;
        private Material mineSignal;
        private Sprite signalQuad;
        private float elapsed;

        public void Configure(HazardArea area, Sprite[] sprites, Sprite[] explosionFrames = null)
        {
            hazard = area;
            frames = sprites;
            if (hazard is NavalMine mine && explosionFrames != null && explosionFrames.Length > 0)
            {
                explosion = explosionFrames;
                mine.Detonated += PlayExplosion;
            }
        }

        private void PlayExplosion(NavalMine mine) => MineExplosionArt.Play(mine, explosion);

        private void OnDestroy()
        {
            if (hazard is NavalMine mine) mine.Detonated -= PlayExplosion;
            if (signalQuad != null) Destroy(signalQuad);
            if (mineSignal != null) Destroy(mineSignal);
        }

        private void LateUpdate()
        {
            if (hazard == null) return;
            if (art == null)
            {
                // HazardArea creates this renderer in Start and writes warning colors to it.
                Transform original = transform.Find("Hazard visual");
                if (original == null || !original.TryGetComponent(out cue)) return;
                art = new GameObject("Sprite marino").AddComponent<SpriteRenderer>();
                art.transform.SetParent(transform, false);
                art.sortingLayerID = cue.sortingLayerID;
                art.sortingOrder = cue.sortingOrder;
                cue.enabled = false;
                if (hazard is NavalMine mine) CreateMineSignal(mine);
            }

            elapsed += Time.deltaTime;
            int frame = 0;
            Color color = Color.white;
            Vector2 scale = hazard.Size;
            Vector2 offset = Vector2.zero;
            switch (hazard)
            {
                case WaterCurrent:
                    frame = Mathf.FloorToInt(elapsed * 8f) % frames.Length;
                    scale = Vector2.Scale(scale, new Vector2(1.38f, 1.55f));
                    break;
                case ToxicLeak:
                    frame = Mathf.FloorToInt(elapsed * 5f) % frames.Length;
                    scale *= 1.15f + .045f * Mathf.Sin(elapsed * 3f);
                    break;
                case HydrothermalVent:
                    bool active = cue.color.g < .4f;
                    bool warning = !active && cue.color.r > .9f;
                    if (active)
                        frame = 1 + Mathf.FloorToInt(elapsed * 9f) % 2;
                    else if (warning)
                        frame = Mathf.FloorToInt(elapsed * 5f) % 2 == 0 ? 0 : 3;
                    color = active ? new Color(1f, .77f, .54f) : warning ? new Color(1f, .92f, .52f) : Color.white;
                    scale = Vector2.Scale(scale, new Vector2(1.2f, 1.45f));
                    offset.y = scale.y * .12f;
                    break;
                case NavalMine:
                    bool armed = cue.color.g < .6f;
                    frame = Mathf.FloorToInt(elapsed * (armed ? 13f : 4f)) % frames.Length;
                    if (mineSignal != null)
                        mineSignal.SetFloat("_Armed", armed ? 1f : 0f);
                    else if (armed)
                        color = Color.Lerp(Color.white, cue.color, .65f);
                    scale = Vector2.one * Mathf.Min(scale.x, scale.y) * 1.62f;
                    break;
                case FishingNet:
                    scale *= 1.3f;
                    break;
            }

            art.sprite = frames[frame];
            art.color = color;
            Vector2 source = art.sprite.bounds.size;
            art.transform.localScale = new Vector3(scale.x / source.x, scale.y / source.y, 1f);
            art.transform.localPosition = offset;
        }

        private void CreateMineSignal(NavalMine mine)
        {
            Shader shader = Resources.Load<Shader>("MineSignal");
            if (shader == null || !shader.isSupported) return;

            var signal = new GameObject("Luz de la mina").AddComponent<SpriteRenderer>();
            signal.transform.SetParent(transform, false);
            float diameter = mine.BlastRadius * 2.2f;
            signal.transform.localScale = new Vector3(diameter / Mathf.Abs(transform.lossyScale.x),
                diameter / Mathf.Abs(transform.lossyScale.y), 1f);
            signal.sortingLayerID = art.sortingLayerID;
            signal.sortingOrder = art.sortingOrder + 1;
            var white = Texture2D.whiteTexture;
            signalQuad = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(.5f, .5f), white.width,
                0, SpriteMeshType.FullRect);
            signal.sprite = signalQuad;
            mineSignal = new Material(shader);
            signal.sharedMaterial = mineSignal;
        }
    }
}
