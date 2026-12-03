using System;
using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    [Serializable]
    internal sealed class DepthEncounterArt
    {
        [SerializeField] private Texture2D[] crabEntranceFrames, crabCombatFrames, jawGateFrames;
        [SerializeField] private Texture2D fishSideDash, fishFrontDash, fishSideSwim, fishSideIdle, fishFrontIdle, fishBackIdle;
        [SerializeField] private Texture2D spiral, spiralFloorTwo, leakingPipe, sealedPipe;
        [SerializeField] private Texture2D[] ironGateFrames;
        private readonly List<Sprite> owned = new();

        private Sprite[] crabEntrance, crabCombat, jaws, sideDash, frontDash, sideSwim,
            sideIdle, frontIdle, backIdle, portalOne, portalTwo, gates, fishRescue, leak;
        private Sprite repaired;

        public Sprite[] CrabEntrance() => crabEntrance ??= Sequence(crabEntranceFrames, 101f, new(.5f, 1f - 220f / 415f));
        public Sprite[] CrabCombat() => crabCombat ??= Sequence(crabCombatFrames, 86f, new(.5f, 1f - 209f / 362f),
            SpriteMeshType.Tight);
        public Sprite[] JawGate() => jaws ??= Sequence(jawGateFrames, 114f, new(.5f, .5f));

        public Sprite[] SideDash() => sideDash ??= Grid(fishSideDash, 10, 1, 36f, new(.50f, .43f));
        public Sprite[] FrontDash() => frontDash ??= Grid(fishFrontDash, 10, 1, 36f, new(.50f, .43f));
        public Sprite[] SideSwim() => sideSwim ??= Grid(fishSideSwim, 8, 1, 36f, new(.50f, .43f));
        public Sprite[] SideIdle() => sideIdle ??= Grid(fishSideIdle, 8, 1, 36f, new(.50f, .43f));
        public Sprite[] FrontIdle() => frontIdle ??= Grid(fishFrontIdle, 8, 1, 36f, new(.50f, .43f));
        public Sprite[] BackIdle() => backIdle ??= Grid(fishBackIdle, 8, 1, 36f, new(.50f, .43f));
        public Sprite[] Spiral(int floor) => floor == 2
            ? portalTwo ??= Grid(spiralFloorTwo, 8, 1, 14f, new(.50f, .50f))
            : portalOne ??= Grid(spiral, 8, 1, 14f, new(.50f, .50f));

        public Sprite[] IronGate()
        {
            if (gates != null) return gates;
            if (ironGateFrames == null || ironGateFrames.Length == 0 ||
                Array.Exists(ironGateFrames, frame => frame == null))
                return gates = Array.Empty<Sprite>();

            gates = new Sprite[ironGateFrames.Length];
            for (int i = 0; i < gates.Length; i++)
                gates[i] = Whole(ironGateFrames[i], ironGateFrames[i].height / 3.45f, new Vector2(.5f, .5f));
            return gates;
        }
        public Sprite[] Rescue(Texture2D sheet) => fishRescue ??= Grid(sheet, 4, 2, 188f, new(.50f, .27f));
        public Sprite[] Leak() => leak ??= Grid(leakingPipe, 4, 2, 110f, new(.50f, .185f));
        public Sprite Repaired() => repaired != null ? repaired :
            repaired = Crop(sealedPipe, new Rect(302, 190, 710, 810), 306f, new(.50f, .023f));

        private Sprite[] Grid(Texture2D sheet, int columns, int rows, float pixelsPerUnit, Vector2 pivot)
        {
            if (sheet == null) return Array.Empty<Sprite>();

            var frames = new Sprite[columns * rows];
            float width = (float)sheet.width / columns;
            float height = (float)sheet.height / rows;
            for (int i = 0; i < frames.Length; i++)
            {
                var rect = new Rect(i % columns * width, (rows - 1 - i / columns) * height, width, height);
                frames[i] = Crop(sheet, rect, pixelsPerUnit, pivot);
            }
            return frames;
        }

        private Sprite Whole(Texture2D texture, float pixelsPerUnit, Vector2 pivot,
            SpriteMeshType meshType = SpriteMeshType.FullRect) =>
            texture == null ? null : Crop(texture, new Rect(0, 0, texture.width, texture.height), pixelsPerUnit, pivot, meshType);

        private Sprite Crop(Texture2D texture, Rect rect, float pixelsPerUnit, Vector2 pivot,
            SpriteMeshType meshType = SpriteMeshType.FullRect)
        {
            if (texture == null) return null;
            var sprite = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, meshType);
            owned.Add(sprite);
            return sprite;
        }

        private Sprite[] Sequence(Texture2D[] textures, float pixelsPerUnit, Vector2 pivot,
            SpriteMeshType meshType = SpriteMeshType.FullRect)
        {
            if (textures == null || Array.Exists(textures, frame => frame == null))
                return Array.Empty<Sprite>();
            var sprites = new Sprite[textures.Length];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = Whole(textures[i], pixelsPerUnit, pivot, meshType);
            return sprites;
        }

        internal static void MaskFrameLabel(Sprite sprite)
        {
            // The supplied combat sheets have a frame number outside the crab silhouette.
            float width = sprite.rect.width;
            float height = sprite.rect.height;
            var vertices = new[] { Vector2.zero, new(width, 0), new(width, height),
                new(76f, height), new(76f, height - 42f), new(0, height - 42f) };
            sprite.OverrideGeometry(vertices, new ushort[] { 0, 5, 4, 0, 4, 1, 1, 4, 3, 1, 3, 2 });
        }

        public void Release()
        {
            foreach (Sprite sprite in owned) UnityEngine.Object.Destroy(sprite);
            owned.Clear();
        }
    }
}
