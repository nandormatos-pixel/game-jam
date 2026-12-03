using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [Serializable]
    internal sealed class SubmarineBossArt
    {
        [SerializeField] private Texture2D hull;
        [SerializeField] private Texture2D turret;
        [SerializeField] private Texture2D missile;
        [SerializeField] private Texture2D hatch;

        // Authoring coordinates measured from the top left of each supplied sheet.
        private static readonly int[] HullCentersX = { 235, 676, 1118, 1559, 231, 672, 1114, 1555 };
        private static readonly int[] TurretPivotsX = { 202, 577, 990, 1414, 157, 586, 1018, 1440 };
        private static readonly int[] TurretPivotsY = { 318, 314, 307, 307, 651, 653, 657, 658 };
        private static readonly int[] MissileEdges = { 0, 263, 516, 776, 1033, 1291, 1553, 1842, 2172 };
        private static readonly int[] MissileCenters = { 139, 398, 655, 913, 1170, 1433, 1719, 2036 };

        public Sprite[] Hull() => Grid(hull, 115f, HullCentersX, 258, 667);
        public Sprite[] Hatch() => Grid(hatch, 115f, HullCentersX, 258, 667);

        public Sprite[] Turret()
        {
            if (turret == null) return Array.Empty<Sprite>();

            var frames = new Sprite[8];
            for (int i = 0; i < frames.Length; i++)
            {
                int left = i % 4 * 443;
                int top = i < 4 ? 0 : 450;
                int right = i % 4 == 3 ? 1774 : left + 443;
                frames[i] = Frame(turret, 1774, 887, left, top, right,
                    i < 4 ? 450 : 887, TurretPivotsX[i], TurretPivotsY[i], 190f);
            }
            return frames;
        }

        public Sprite[] Missile()
        {
            if (missile == null) return Array.Empty<Sprite>();

            var frames = new Sprite[8];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Frame(missile, 2172, 724, MissileEdges[i], 280, MissileEdges[i + 1], 431,
                    MissileCenters[i], 357, 318f);
            return frames;
        }

        private static Sprite[] Grid(Texture2D texture, float pixelsPerUnit, int[] pivotX, int topPivotY, int bottomPivotY)
        {
            if (texture == null) return Array.Empty<Sprite>();

            var frames = new Sprite[8];
            for (int i = 0; i < frames.Length; i++)
            {
                int left = i % 4 * 443;
                int top = i < 4 ? 0 : 450;
                int right = i % 4 == 3 ? 1774 : left + 443;
                frames[i] = Frame(texture, 1774, 887, left, top, right, i < 4 ? 450 : 887,
                    pivotX[i], i < 4 ? topPivotY : bottomPivotY, pixelsPerUnit);
            }
            return frames;
        }

        private static Sprite Frame(Texture2D texture, int sourceWidth, int sourceHeight,
            int left, int top, int right, int bottom, int pivotX, int pivotY, float pixelsPerUnit)
        {
            float xScale = (float)texture.width / sourceWidth;
            float yScale = (float)texture.height / sourceHeight;
            var rect = new Rect(left * xScale, (sourceHeight - bottom) * yScale,
                (right - left) * xScale, (bottom - top) * yScale);
            var pivot = new Vector2((float)(pivotX - left) / (right - left), (float)(bottom - pivotY) / (bottom - top));
            return Sprite.Create(texture, rect, pivot, pixelsPerUnit * xScale, 0, SpriteMeshType.FullRect);
        }
    }
}
