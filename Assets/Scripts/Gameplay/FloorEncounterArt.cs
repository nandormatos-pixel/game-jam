using System;
using UnityEngine;

namespace ODS14.Gameplay
{
    [Serializable]
    internal sealed class FloorEncounterArt
    {
        [SerializeField] private Texture2D blackSwim, blackAttack, greenSwim, greenAttack, fishEscape;
        [SerializeField] private Texture2D[] kelpFrames;
        [SerializeField] private Texture2D[] floor1Trash, floor2Trash, floor3Trash;
        [SerializeField] private Texture2D drillRobot, punchRobot, greenBubble;

        private static readonly int[] BlackSwimEdges = { 0, 360, 725, 1086, 1450, 1812, 2172 };
        private static readonly int[] GreenSwimEdges = { 0, 303, 580, 852, 1134, 1403, 1672 };
        private static readonly int[] BlackAttackEdges = { 0, 340, 670, 1045, 1475, 1834, 2172 };
        private static readonly int[] GreenAttackEdges = { 0, 326, 681, 1055, 1481, 1835, 2172 };
        private Sprite[] blackMotion, blackFire, greenMotion, greenFire, kelp;
        private Sprite[][] trashOne, trashTwo, trashThree;
        private Sprite[] drillFrames, punchFrames, bubbleFrames;

        public Texture2D FishEscape => fishEscape;
        public Sprite[] CloseEnemy(CloseRangeEnemy.Kind kind) => kind switch
        {
            CloseRangeEnemy.Kind.Drill => drillFrames ??= EnemyGrid(drillRobot, 2, 194f, new(.5f, .57f)),
            CloseRangeEnemy.Kind.Punch => punchFrames ??= EnemyGrid(punchRobot, 3, 174f, new(.5f, .54f),
                anchorStrike: true),
            _ => bubbleFrames ??= EnemyGrid(greenBubble, 2, 40f, new(.5f, .5f))
        };

        private static Sprite[] EnemyGrid(Texture2D sheet, int rows, float pixelsPerUnit, Vector2 pivot,
            bool anchorStrike = false)
        {
            if (sheet == null) return Array.Empty<Sprite>();
            int width = sheet.width / 4;
            var sprites = new Sprite[rows * 4];
            for (int i = 0; i < sprites.Length; i++)
            {
                int row = i / 4;
                int top = Mathf.RoundToInt((float)row * sheet.height / rows);
                int bottom = Mathf.RoundToInt((row + 1f) * sheet.height / rows);
                var rect = new Rect(i % 4 * width, sheet.height - bottom, width, bottom - top);
                var anchor = anchorStrike && (i == 9 || i == 10) ? new Vector2(.39f, pivot.y) : pivot;
                sprites[i] = Sprite.Create(sheet, rect, anchor, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            return sprites;
        }
        public Sprite[][] Trash(int floor) => floor switch
        {
            1 => trashOne ??= TrashFrames(floor1Trash, 6, 6f),
            2 => trashTwo ??= TrashFrames(floor2Trash, 3, 3.15f, idleOnly: true),
            3 => trashThree ??= TrashFrames(floor3Trash, 3, 3.15f, idleOnly: true),
            _ => Array.Empty<Sprite[]>()
        };

        private static Sprite[][] TrashFrames(Texture2D[] sheets, int columns, float cellSize, bool idleOnly = false)
        {
            if (sheets == null || Array.Exists(sheets, sheet => sheet == null))
                return Array.Empty<Sprite[]>();

            var variants = new Sprite[sheets.Length][];
            for (int variant = 0; variant < sheets.Length; variant++)
            {
                var sheet = sheets[variant];
                int width = sheet.width / columns;
                var frames = new Sprite[idleOnly ? 1 : columns];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Sprite.Create(sheet, new Rect(i * width, 0, width, sheet.height),
                        new Vector2(.5f, .5f), width / cellSize, 0, SpriteMeshType.FullRect);
                variants[variant] = frames;
            }
            return variants;
        }
        public Sprite[] Swim(bool green) => green
            ? greenMotion ??= Slice(greenSwim, GreenSwimEdges, 362, 653, 220f, .52f)
            : blackMotion ??= Slice(blackSwim, BlackSwimEdges, 246, 526, 245f, .54f);

        public Sprite[] Attack(bool green) => green
            ? greenFire ??= Slice(greenAttack, GreenAttackEdges, 201, 522, 245f, .56f)
            : blackFire ??= Slice(blackAttack, BlackAttackEdges, 243, 510, 245f, .57f);

        public Sprite[] Kelp()
        {
            if (kelp != null) return kelp;
            if (kelpFrames == null || kelpFrames.Length == 0 || Array.Exists(kelpFrames, frame => frame == null))
                return kelp = Array.Empty<Sprite>();

            kelp = new Sprite[kelpFrames.Length];
            for (int i = 0; i < kelp.Length; i++)
            {
                Texture2D frame = kelpFrames[i];
                kelp[i] = Sprite.Create(frame, new Rect(0, 0, frame.width, frame.height),
                    new Vector2(.5f, .5f), frame.height / 2.55f, 0, SpriteMeshType.FullRect);
            }
            return kelp;
        }

        private static Sprite[] Slice(Texture2D sheet, int[] edges, int top, int bottom, float pixelsPerUnit, float pivotY)
        {
            if (sheet == null) return Array.Empty<Sprite>();
            float scale = (float)sheet.width / edges[^1];
            var frames = new Sprite[edges.Length - 1];
            for (int i = 0; i < frames.Length; i++)
            {
                // Keep the attack pose anchored even when the extended harpoon widens the frame.
                float bodyCenter = i == 3 && edges == BlackAttackEdges ? 165f :
                    i == 3 && edges == GreenAttackEdges ? 178f : (edges[i + 1] - edges[i]) * .51f;
                var rect = new Rect(edges[i] * scale, sheet.height - bottom * scale,
                    (edges[i + 1] - edges[i]) * scale, (bottom - top) * scale);
                frames[i] = Sprite.Create(sheet, rect, new Vector2(bodyCenter * scale / rect.width, pivotY),
                    pixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
            }
            return frames;
        }

        public void Release()
        {
            foreach (var frames in new[] { blackMotion, blackFire, greenMotion, greenFire, kelp,
                         drillFrames, punchFrames, bubbleFrames })
                if (frames != null)
                    foreach (var frame in frames) UnityEngine.Object.Destroy(frame);
            foreach (var variants in new[] { trashOne, trashTwo, trashThree })
                if (variants != null)
                    foreach (var frames in variants)
                        foreach (var frame in frames) UnityEngine.Object.Destroy(frame);
        }
    }
}
