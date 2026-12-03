using UnityEngine;
namespace OceanDungeon.World
{
    public sealed class DoorTrigger : MonoBehaviour
    {
        private DungeonWorld world;
        private RoomView room;
        private Vector2Int direction;
        private bool exit;
        internal bool IsExit => exit;
        internal System.Func<bool> CanPass { get; set; }
        internal void Initialize(DungeonWorld owner, RoomView source, Vector2Int move, bool descend)
        { world = owner; room = source; direction = move; exit = descend; }
        private void OnTriggerEnter2D(Collider2D other) => Detect(other);
        private void OnTriggerStay2D(Collider2D other) => Detect(other);
        private void Detect(Collider2D other)
        {
            if (world != null && world.IsPlayer(other) && (CanPass == null || CanPass()))
                world.QueueTransition(room, direction, exit);
        }
    }
}
