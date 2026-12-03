using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class RoboticCrabRig
    {
        internal const float ArmLength = .74f;
        internal const float ClawLength = 1.94f;
        private const float LegLength = 1.08f;
        private const float FootLength = .73f;
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer[] arms = new SpriteRenderer[2];
        private readonly SpriteRenderer[] claws = new SpriteRenderer[2];
        private readonly SpriteRenderer[] legs = new SpriteRenderer[4];
        private readonly SpriteRenderer[] feet = new SpriteRenderer[4];

        internal RoboticCrabRig(Transform parent, float scale)
        {
            root = new GameObject("Articulaciones").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i] = Part("Pata", root, 12 + i % 2);
                feet[i] = Part("Garfa", root, 13 + i % 2);
            }
            for (int i = 0; i < arms.Length; i++)
            {
                arms[i] = Part("Brazo hidráulico", root, 14);
                claws[i] = Part("Pinza", root, 16);
            }
            body = Part("Coraza", root, 15);
        }

        internal void SetParts(RoboticCrabTuning.Parts parts)
        {
            body.sprite = parts.body;
            for (int i = 0; i < arms.Length; i++)
            {
                arms[i].sprite = parts.arms[i];
                claws[i].sprite = parts.claws[i];
            }
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i].sprite = parts.legs[i];
                feet[i].sprite = parts.feet[i];
            }
        }

        internal static Vector2 Shoulder(int index) => new(index == 0 ? -1.31f : 1.31f, .12f);
        internal static Vector2 RestClaw(int index) => new(index == 0 ? -2.46f : 2.46f, 1.32f);

        internal static Vector2 LimitClaw(int index, Vector2 target) =>
            LimitReach(Shoulder(index), target, ArmLength, ClawLength);

        internal void Pose(Vector2 left, Vector2 right, float stride, float lean, float sag, float recoil, float flash,
            bool dying)
        {
            root.localPosition = new Vector3(recoil, -sag * .66f, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, lean);
            SetChain(arms[0], claws[0], Shoulder(0), left, ArmLength, ClawLength, 1f);
            SetChain(arms[1], claws[1], Shoulder(1), right, ArmLength, ClawLength, -1f);
            for (int i = 0; i < legs.Length; i++)
            {
                float side = i < 2 ? -1f : 1f;
                bool outer = i == 0 || i == 3;
                Vector2 hip = new(side * (outer ? 1.41f : .70f), outer ? -.62f : -.76f);
                float step = Mathf.Sin(stride + i * 2.4f);
                Vector2 toe = hip + new Vector2(side * (outer ? .77f : .51f) + step * .22f + sag * side * .4f,
                    -1.47f + Mathf.Max(0f, step) * .16f + sag * .63f);
                SetChain(legs[i], feet[i], hip, toe, LegLength, FootLength, -side);
            }
            if (!dying)
                body.color = Color.Lerp(Color.white, new Color(1f, .76f, .52f), flash);
        }

        internal Sprite Fragment(int index) => index % 2 == 0 ? feet[index % 4].sprite : arms[index % 2].sprite;

        internal static SpriteRenderer Part(string name, Transform parent, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Vector2 LimitReach(Vector2 origin, Vector2 target, float first, float second)
        {
            Vector2 delta = target - origin;
            Vector2 direction = delta.sqrMagnitude > .0001f ? delta.normalized : Vector2.up;
            return origin + direction * Mathf.Clamp(delta.magnitude, Mathf.Abs(first - second) + .025f, first + second - .025f);
        }

        private static void SetChain(SpriteRenderer firstPart, SpriteRenderer secondPart, Vector2 origin,
            Vector2 target, float firstLength, float secondLength, float bend)
        {
            target = LimitReach(origin, target, firstLength, secondLength);
            Vector2 delta = target - origin;
            float distance = delta.magnitude;
            Vector2 axis = delta / distance;
            float projection = (firstLength * firstLength - secondLength * secondLength + distance * distance) / (2f * distance);
            float offset = Mathf.Sqrt(Mathf.Max(0f, firstLength * firstLength - projection * projection));
            Vector2 joint = origin + axis * projection + Vector2.Perpendicular(axis) * (offset * bend);
            SetSegment(firstPart.transform, origin, joint);
            SetSegment(secondPart.transform, joint, target);
        }

        private static void SetSegment(Transform segment, Vector2 start, Vector2 end)
        {
            segment.localPosition = start;
            segment.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, end - start));
        }
    }
}
