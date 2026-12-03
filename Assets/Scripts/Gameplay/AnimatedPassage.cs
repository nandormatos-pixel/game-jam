using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class AnimatedPassage : MonoBehaviour
    {
        private const float OpeningDistance = 2.65f;
        private RoomView room;
        private Rigidbody2D player;
        private LocalPilot crew;
        private SpriteRenderer visual;
        private Sprite[] frames;
        private float progress;
        private int openFrame;
        private bool useClosingFrames;

        public static void Attach(DoorTrigger door, RoomView room, Rigidbody2D player, Sprite[] frames, string label,
            int fullyOpenFrame = -1)
        {
            if (frames.Length == 0) return;

            Vector3 markerScale = door.transform.localScale;
            var artwork = new GameObject(label);
            artwork.transform.SetParent(door.transform, false);
            artwork.transform.localScale = new Vector3(1f / markerScale.x, 1f / markerScale.y, 1f);
            if (markerScale.x > markerScale.y)
                artwork.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Put rotation below the inverse scale so horizontal passages keep their aspect ratio.
            if (markerScale.x != markerScale.y)
            {
                var artRotation = new GameObject("Animación");
                artRotation.transform.SetParent(artwork.transform, false);
                artRotation.transform.localRotation = artwork.transform.localRotation;
                artwork.transform.localRotation = Quaternion.identity;
                artwork = artRotation;
            }

            var gate = artwork.AddComponent<AnimatedPassage>();
            gate.room = room;
            gate.player = player;
            gate.crew = player != null ? player.GetComponent<LocalPilot>() : null;
            gate.frames = frames;
            gate.openFrame = fullyOpenFrame < 0 ? frames.Length - 1 : Mathf.Min(fullyOpenFrame, frames.Length - 1);
            gate.visual = artwork.AddComponent<SpriteRenderer>();
            gate.visual.sprite = frames[0];
            gate.visual.sortingOrder = 7;
            if (door.TryGetComponent<SpriteRenderer>(out var marker)) marker.enabled = false;
            door.CanPass = () => gate.progress >= 1f;
        }

        private void LateUpdate()
        {
            bool nearPlayer = player != null && !room.Data.Locked &&
                ((Vector2)player.position - (Vector2)transform.position).sqrMagnitude <= OpeningDistance * OpeningDistance;
            if (!nearPlayer && !room.Data.Locked && crew?.Partner != null && crew.Partner.Health.IsAlive)
                nearPlayer = (crew.Partner.transform.position - transform.position).sqrMagnitude <= OpeningDistance * OpeningDistance;
            if (nearPlayer || progress <= 0f) useClosingFrames = false;
            else if (progress >= 1f && openFrame < frames.Length - 1) useClosingFrames = true;
            progress = Mathf.MoveTowards(progress, nearPlayer ? 1f : 0f, Time.deltaTime * 4.5f);
            int frame = useClosingFrames
                ? Mathf.RoundToInt(Mathf.Lerp(frames.Length - 1, openFrame, progress))
                : Mathf.RoundToInt(progress * openFrame);
            visual.sprite = frames[frame];
        }
    }
}
