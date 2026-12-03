using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal static class GatheringArt
    {
        private static readonly Dictionary<string, Sprite[]> NamedSheets = new();
        private static readonly Dictionary<Texture2D, Sprite[]> Materials = new();

        public static Sprite[] Ore(bool gold) =>
            Load(gold ? "GoldVein" : "IronVein", 4, 2, new Vector2(.03f, .5f), 1.5f);

        public static Sprite[] Tool(bool net) =>
            Load(net ? "CollectionNet" : "MiningDrill", 2, 2, new Vector2(.5f, .5f), 1.3f);

        public static Sprite UpgradeIcon(UpgradeEffect effect)
        {
            var sprites = Load("UpgradeIcons", 4, 2, new Vector2(.5f, .5f), 1f);
            int cell = (int)effect;
            return cell >= 0 && cell < sprites.Length - 1 ? sprites[cell] : null;
        }

        public static Sprite InterfaceIcon(InterfaceIcon icon)
        {
            var sprites = Load("InterfaceIcons", 4, 2, new Vector2(.5f, .5f), 1f);
            return (int)icon < sprites.Length ? sprites[(int)icon] : null;
        }

        public static Sprite[] Material(Texture2D sheet)
        {
            if (sheet == null)
                return System.Array.Empty<Sprite>();
            if (!Materials.TryGetValue(sheet, out var frames))
                Materials[sheet] = frames = Slice(sheet, 4, 1, new Vector2(.5f, .5f), 1.45f);
            return frames;
        }

        private static Sprite[] Load(string name, int columns, int rows, Vector2 pivot, float width)
        {
            if (!NamedSheets.TryGetValue(name, out var frames))
            {
                Texture2D texture = Resources.Load<Texture2D>("GatheringArt/" + name);
                NamedSheets[name] = frames = Slice(texture, columns, rows, pivot, width);
            }

            return frames;
        }

        private static Sprite[] Slice(Texture2D texture, int columns, int rows, Vector2 pivot, float width)
        {
            if (texture == null)
                return System.Array.Empty<Sprite>();

            var frames = new Sprite[columns * rows];
            float pixelsPerUnit = texture.width / (columns * width);
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int left = column * texture.width / columns;
                int right = (column + 1) * texture.width / columns;
                int bottom = (rows - row - 1) * texture.height / rows;
                int top = (rows - row) * texture.height / rows;
                frames[row * columns + column] = Sprite.Create(texture,
                    new Rect(left, bottom, right - left, top - bottom), pivot, pixelsPerUnit);
            }

            return frames;
        }
    }
}
