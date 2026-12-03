using UnityEngine;

namespace ODS14.Gameplay
{
    internal enum InterfaceIcon { Health, Impact, Submarine, Exit, Fish, Valve, Drill, Net }

    internal static class ExpeditionUiArt
    {
        private static readonly Texture2D PlateTexture = Resources.Load<Texture2D>("GatheringArt/CorrodedPlate");

        internal static readonly Color Brass = new Color32(189, 148, 94, 255);
        internal static readonly Color Ink = new Color32(21, 43, 48, 255);
        internal static readonly Color Ivory = new Color32(231, 226, 202, 255);
        private static Sprite slicedPlate;

        internal static Sprite PlateSprite
        {
            get
            {
                if (slicedPlate == null && PlateTexture != null)
                {
                    float w = PlateTexture.width, h = PlateTexture.height;
                    slicedPlate = Sprite.Create(PlateTexture, new Rect(0, 0, w, h), Vector2.one * .5f,
                        700f, 0, SpriteMeshType.FullRect, new Vector4(w * .07f, h * .12f, w * .07f, h * .12f));
                }
                return slicedPlate;
            }
        }

        internal static void Plate(Rect rect)
        {
            if (PlateTexture == null) { Fill(rect, Ink); return; }
            float edge = Mathf.Min(12, rect.height * .23f, rect.width * .23f);
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                float left = x == 0 ? 0 : x == 1 ? edge : rect.width - edge;
                float top = y == 0 ? 0 : y == 1 ? edge : rect.height - edge;
                var dst = new Rect(rect.x + left, rect.y + top, x == 1 ? rect.width - 2 * edge : edge,
                    y == 1 ? rect.height - 2 * edge : edge);
                var uv = new Rect(x == 0 ? 0 : x == 1 ? .07f : .93f, y == 0 ? .88f : y == 1 ? .12f : 0,
                    x == 1 ? .86f : .07f, y == 1 ? .76f : .12f);
                GUI.DrawTextureWithTexCoords(dst, PlateTexture, uv, true);
            }
        }

        internal static void BossGauge(string name, float ratio, Color alert, GUIStyle label)
        {
            float width = Mathf.Min(330f, Screen.width * .52f);
            float x = (Screen.width - width) * .5f;
            float y = Screen.width < 1050 ? Screen.height - 58f : 10f;
            Plate(new Rect(x, y, width, 46));
            GUI.Label(new Rect(x + 8, y + 3, width - 16, 25), name, label);
            Fill(new Rect(x + 16, y + 30, width - 32, 5), Ink);
            Fill(new Rect(x + 16, y + 30, (width - 32) * Mathf.Clamp01(ratio), 5), alert);
        }

        internal static void Icon(Rect rect, InterfaceIcon icon) => DrawSprite(rect, GatheringArt.InterfaceIcon(icon));

        internal static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null) return;
            Rect region = sprite.rect;
            var texture = sprite.texture;
            float size = Mathf.Min(rect.width / region.width, rect.height / region.height);
            var destination = new Rect(rect.center.x - region.width * size * .5f,
                rect.center.y - region.height * size * .5f, region.width * size, region.height * size);
            var uv = new Rect(region.x / texture.width, region.y / texture.height,
                region.width / texture.width, region.height / texture.height);
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }

        internal static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
