using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class ExpeditionLighting
    {
        private static readonly int Depth = Shader.PropertyToID("_ODSDepth");
        private static readonly int Origin = Shader.PropertyToID("_ODSHeadlampOrigin");
        private static readonly int Direction = Shader.PropertyToID("_ODSHeadlampDirection");
        private static readonly int FrameRect = Shader.PropertyToID("_FrameRect");
        private static readonly int Backdrop = Shader.PropertyToID("_Backdrop");

        private readonly DungeonWorld world;
        private readonly Material palette, backdrop, salvage;
        private readonly List<SpriteRenderer> sprites = new();
        private PlayerHealth health;
        private PlayerController controller;
        private SubmarineVisual submarine;
        private Sprite lastFrame;
        private float refreshAt;

        public ExpeditionLighting(DungeonWorld dungeon, SpriteRenderer background)
        {
            world = dungeon;
            var shader = Resources.Load<Shader>("ExpeditionSprite");
            if (shader == null || !shader.isSupported) return;

            palette = new Material(shader);
            salvage = new Material(shader);
            salvage.SetFloat("_Salvage", 1f);
            backdrop = new Material(shader);
            backdrop.SetFloat(Backdrop, 1f);
            background.sharedMaterial = backdrop;
        }

        public void EnterRoom(RoomView room, Transform scenery, Vector3 ambientByFloor)
        {
            int depth = Mathf.Clamp(world.Context.Floor - 1, 0, 2);
            Shader.SetGlobalFloat(Depth, depth);
            Shader.SetGlobalFloat("_ODSAmbient", Mathf.Clamp01(ambientByFloor[depth]));
            Shader.SetGlobalFloat("_ODSTurbidity", Mathf.Clamp01(world.Context.Impact / 80f));
            if (world.Player != null && (health == null || world.Player.transform != health.transform))
            {
                health = world.Player.GetComponent<PlayerHealth>();
                controller = world.Player.GetComponent<PlayerController>();
                submarine = world.Player.GetComponentInChildren<SubmarineVisual>();
            }

            Refresh(room, scenery);
        }

        public void Render(RoomView room, Transform scenery, Sprite frame)
        {
            if (palette != null && Time.unscaledTime >= refreshAt) Refresh(room, scenery);
            if (backdrop != null && frame != null && frame != lastFrame)
            {
                lastFrame = frame;
                Rect rect = frame.rect;
                float width = frame.texture.width;
                float height = frame.texture.height;
                backdrop.SetVector(FrameRect,
                    new Vector4(rect.xMin / width, rect.yMin / height, rect.xMax / width, rect.yMax / height));
            }

            Vector2 direction = submarine != null ? submarine.BowDirection :
                controller != null && !controller.FacingRight ? Vector2.left : Vector2.right;
            Vector2 origin = submarine != null ? submarine.BowPosition :
                world.Player != null ? (Vector2)world.Player.position + direction : Vector2.zero;
            Shader.SetGlobalVector(Origin, new Vector4(origin.x, origin.y, health != null && health.IsAlive ? 1f : 0f));
            Shader.SetGlobalVector(Direction, new Vector4(direction.x, direction.y));
        }

        private void Refresh(RoomView room, Transform scenery)
        {
            if (palette == null) return;
            refreshAt = Time.unscaledTime + .35f;
            ApplyPalette(room.transform);
            ApplyPalette(scenery);
            if (world.Player != null) ApplyPalette(world.Player.transform);
        }

        private void ApplyPalette(Transform root)
        {
            root.GetComponentsInChildren(true, sprites);
            foreach (SpriteRenderer sprite in sprites)
            {
                var shader = sprite.sharedMaterial?.shader;
                if (shader == null || shader == palette.shader) continue;
                if (shader.name is not ("Sprites/Default" or "Universal Render Pipeline/2D/Sprite-Lit-Default"
                    or "Universal Render Pipeline/2D/Sprite-Unlit-Default")) continue;
                var pickup = sprite.GetComponentInParent<ResourcePickup>(true);
                if (pickup != null)
                {
                    if (pickup.IsWorldSalvage) sprite.sharedMaterial = salvage;
                    continue;
                }
                if (sprite.GetComponentInParent<OreVein>(true) != null) continue;
                sprite.sharedMaterial = palette;
            }
        }

        public void Disable()
        {
            Shader.SetGlobalFloat(Depth, 0f);
            Shader.SetGlobalVector(Origin, Vector4.zero);
        }

        public void Dispose()
        {
            Disable();
            if (palette != null) Object.Destroy(palette);
            if (backdrop != null) Object.Destroy(backdrop);
            if (salvage != null) Object.Destroy(salvage);
        }
    }
}
