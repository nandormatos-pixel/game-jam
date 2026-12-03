using UnityEngine;

namespace ODS14.Gameplay
{
    internal static class RescueVisuals
    {
        private static Sprite[] dolphin, turtle;

        internal static Sprite[] Load(CleanupTask task)
        {
            if (task == CleanupTask.RescueDolphin)
                return dolphin ??= Create("Dolphin", 10);
            return turtle ??= Create("Turtle", 8);
        }

        private static Sprite[] Create(string name, int count)
        {
            var texture = Resources.Load<Texture2D>("RescueArt/" + name);
            if (texture == null) return System.Array.Empty<Sprite>();
            int width = texture.width / 4;
            int height = texture.height / 3;
            var result = new Sprite[count];
            for (int i = 0; i < count; i++)
                result[i] = Sprite.Create(texture,
                    new Rect(i % 4 * width, (2 - i / 4) * height, width, height),
                    new Vector2(.5f, .5f), width / 3f, 0, SpriteMeshType.FullRect);
            return result;
        }

        internal static void Release()
        {
            if (dolphin != null) foreach (var sprite in dolphin) Object.Destroy(sprite);
            if (turtle != null) foreach (var sprite in turtle) Object.Destroy(sprite);
            dolphin = turtle = null;
        }
    }
}
