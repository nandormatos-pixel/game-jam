using System.Collections.Generic;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(EnemyMotor))]
    public sealed class EnemyNavigation : MonoBehaviour
    {
        [SerializeField, Min(.25f)] private float cellSize = .6f;
        [SerializeField, Min(.05f)] private float clearance = .4f;
        [SerializeField, Min(.1f)] private float repathInterval = .6f;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        private readonly List<Vector2> path = new List<Vector2>();
        private float nextPath;
        private int waypoint;
        private static readonly Vector2Int[] Steps =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        public void InvalidatePath()
        {
            nextPath = 0f;
            path.Clear();
            waypoint = 0;
        }

        public bool IsPositionFree(Vector2 position) => !Blocked(position);

        public Vector2 DirectionTo(Vector2 target)
        {
            Vector2 offset = target - (Vector2)transform.position;
            if (offset.sqrMagnitude < .0001f) return Vector2.zero;
            if (HasClearPath(target)) return offset.normalized;
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + repathInterval;
                FindPath(target);
            }
            Vector2 position = transform.position;
            while (waypoint < path.Count && Vector2.Distance(position, path[waypoint]) < cellSize * .45f)
                waypoint++;
            return waypoint < path.Count ? (path[waypoint] - position).normalized : Vector2.zero;
        }

        public bool HasClearPath(Vector2 target)
        {
            Vector2 origin = transform.position;
            Vector2 delta = target - origin;
            foreach (var hit in Physics2D.CircleCastAll(origin, clearance, delta.normalized, delta.magnitude, obstacleLayers))
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.attachedRigidbody == null)
                    return false;
            return true;
        }

        private bool Blocked(Vector2 point)
        {
            foreach (var collider in Physics2D.OverlapCircleAll(point, clearance, obstacleLayers))
                if (!collider.isTrigger && collider.attachedRigidbody == null)
                    return true;
            return false;
        }

        private void FindPath(Vector2 target)
        {
            path.Clear();
            waypoint = 0;
            float size = Mathf.Max(.25f, cellSize);
            Vector2 origin = transform.position;
            Vector2Int goal = new Vector2Int(Mathf.RoundToInt((target.x - origin.x) / size),
                Mathf.RoundToInt((target.y - origin.y) / size));
            int limit = Mathf.Clamp(Mathf.Max(Mathf.Abs(goal.x), Mathf.Abs(goal.y)) + 8, 8, 35);
            var open = new List<Vector2Int> { Vector2Int.zero };
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var costs = new Dictionary<Vector2Int, int> { [Vector2Int.zero] = 0 };
            var closed = new HashSet<Vector2Int>();
            while (open.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++)
                    if (Score(open[i]) < Score(open[best])) best = i;
                var current = open[best];
                open.RemoveAt(best);
                if (current == goal)
                {
                    while (current != Vector2Int.zero)
                    {
                        path.Add(origin + (Vector2)current * size);
                        current = cameFrom[current];
                    }
                    path.Reverse();
                    return;
                }
                closed.Add(current);
                foreach (var step in Steps)
                {
                    var next = current + step;
                    if (Mathf.Abs(next.x) > limit || Mathf.Abs(next.y) > limit || closed.Contains(next) ||
                        Blocked(origin + (Vector2)next * size)) continue;
                    int cost = costs[current] + 1;
                    if (costs.TryGetValue(next, out int old) && cost >= old) continue;
                    costs[next] = cost;
                    cameFrom[next] = current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }

            int Score(Vector2Int node) => costs[node] + Mathf.Abs(goal.x - node.x) + Mathf.Abs(goal.y - node.y);
        }
    }
}



