using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D), typeof(CircleCollider2D))]
    internal sealed class CloseRangeEnemy : MonoBehaviour
    {
        internal enum Kind { Drill, Punch, Bubble }
        private enum Phase { Pursue, Warning, Strike, Recover }

        private static readonly Color Amber = new(1f, .62f, .24f);
        private static readonly Color Acid = new(.63f, .92f, .31f);
        private static readonly Color Red = new(1f, .36f, .20f);

        private RoomView room;
        private PlayerHealth player;
        private EnemyHealth health;
        private Rigidbody2D body;
        private SpriteRenderer visual, warning;
        private Sprite[] frames;
        private Sprite marker;
        private Kind kind;
        private Phase phase;
        private Vector2 direction = Vector2.right;
        private Vector2 start, end;
        private float started, until, attackReady, side;
        private int damage;
        private bool landed;

        private float AttackRange => kind switch { Kind.Punch => 5.6f, Kind.Drill => 2.4f, _ => 2.75f };
        private float AttackDistance => kind switch { Kind.Punch => 6.35f, Kind.Drill => 2.25f, _ => 2.95f };
        private float Windup => kind switch { Kind.Punch => .76f, Kind.Drill => .33f, _ => .45f };
        private float StrikeTime => kind switch { Kind.Punch => .20f, Kind.Drill => .31f, _ => .39f };
        private Color Accent => kind switch { Kind.Punch => Red, Kind.Drill => Amber, _ => Acid };

        public void Configure(RoomView arena, PlayerHealth playerTarget, Kind enemyKind, Sprite[] animation,
            float healthMultiplier, bool elite, int index)
        {
            room = arena;
            player = playerTarget;
            kind = enemyKind;
            frames = animation;
            health = GetComponent<EnemyHealth>();
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            GetComponent<CircleCollider2D>().radius = kind == Kind.Bubble ? .46f : .63f;
            float durability = kind == Kind.Punch ? 1.35f : kind == Kind.Drill ? 1.12f : .90f;
            health.ApplyHealthMultiplier(healthMultiplier * durability * (elite ? 1.35f : 1f));
            int baseDamage = kind == Kind.Punch ? 16 : kind == Kind.Drill ? 12 : 9;
            damage = Mathf.RoundToInt(baseDamage * (elite ? 1.35f : 1f));
            health.Died += StopWarning;

            marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            visual = MakeRenderer("Enemigo", frames.Length > 0 ? frames[0] : marker, 13);
            warning = MakeRenderer("Aviso de embestida", marker, 10);
            warning.enabled = false;
            if (frames.Length == 0) visual.color = Accent;

            side = index % 2 == 0 ? 1f : -1f;
            attackReady = Time.time + .6f + index * .3f;
        }

        private SpriteRenderer MakeRenderer(string objectName, Sprite sprite, int order)
        {
            var part = new GameObject(objectName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = order;
            return part;
        }

        private void FixedUpdate()
        {
            if (player != null && player.Partner != null)
            {
                player = player.Nearest(transform.position);
            }
            if (health == null || health.CurrentHealth <= 0 || player == null || !player.IsAlive)
                return;

            Vector2 delta = (Vector2)player.transform.position - body.position;
            float distance = delta.magnitude;
            switch (phase)
            {
                case Phase.Pursue:
                    if (distance > .01f) direction = delta / distance;
                    if (distance <= AttackRange && Time.time >= attackReady)
                    {
                        start = body.position;
                        end = InsideRoom(start + direction * AttackDistance);
                        if ((end - start).sqrMagnitude > .36f)
                        {
                            Begin(Phase.Warning, Windup);
                            return;
                        }
                    }
                    float approach = distance > AttackRange * .81f ? 1f : .22f;
                    Vector2 move = direction * approach + Vector2.Perpendicular(direction) * side * .38f;
                    body.MovePosition(InsideRoom(body.position + move * (kind == Kind.Bubble ? 3.3f : 2.85f) * Time.fixedDeltaTime));
                    break;
                case Phase.Warning:
                    if (Time.time >= until)
                    {
                        landed = false;
                        Begin(Phase.Strike, StrikeTime);
                    }
                    break;
                case Phase.Strike:
                    Vector2 next = Vector2.Lerp(start, end, Progress);
                    TestHit(body.position, next);
                    body.MovePosition(next);
                    if (Time.time >= until) Begin(Phase.Recover, kind == Kind.Punch ? .92f : .68f);
                    break;
                case Phase.Recover:
                    if (Time.time >= until)
                    {
                        side = -side;
                        attackReady = Time.time + .66f;
                        Begin(Phase.Pursue, 0f);
                    }
                    break;
            }
        }

        private void TestHit(Vector2 from, Vector2 to)
        {
            if (landed) return;

            // Check the swept path so the fast punch detects the player between physics steps.
            float reach = kind == Kind.Drill ? .70f : kind == Kind.Punch ? .58f : .35f;
            Vector2 offset = direction * reach;
            Vector2 segment = to - from;
            Vector2 delta = (Vector2)player.transform.position - from - offset;
            float nearest = Mathf.Clamp01(Vector2.Dot(delta, segment) / Mathf.Max(.001f, segment.sqrMagnitude));
            if ((delta - segment * nearest).sqrMagnitude > .86f * .86f) return;
            landed = true;
            player.TakeDamage(damage);
        }

        private Vector2 InsideRoom(Vector2 point)
        {
            Vector2 center = room.transform.position;
            Vector2 limit = room.Size * .5f - Vector2.one * .87f;
            return center + new Vector2(Mathf.Clamp(point.x - center.x, -limit.x, limit.x),
                Mathf.Clamp(point.y - center.y, -limit.y, limit.y));
        }

        private float Progress => Mathf.InverseLerp(started, until, Time.time);
        private void Begin(Phase next, float duration)
        {
            if (next == Phase.Strike)
                GameplayAudio.Play(kind == Kind.Bubble ? "Net" : "CrabAttack",
                    kind == Kind.Punch ? .36f : .28f, kind == Kind.Punch ? 1.25f : kind == Kind.Drill ? 1.65f : 1.4f);
            phase = next;
            started = Time.time;
            until = started + duration;
        }

        private void LateUpdate()
        {
            if (health == null || health.CurrentHealth <= 0) return;
            bool preparing = phase == Phase.Warning && player != null && player.IsAlive;
            warning.enabled = preparing;
            if (preparing)
            {
                Vector2 path = end - start;
                warning.transform.SetPositionAndRotation((start + end) * .5f,
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg));
                warning.transform.localScale = new Vector3(path.magnitude, kind == Kind.Punch ? 1.24f : .72f, 1f);
                Color color = Accent;
                color.a = Mathf.Lerp(.16f, .48f, Progress);
                warning.color = color;
            }

            int frame = Mathf.FloorToInt(Time.time * 9f);
            if (frames.Length > 0)
            {
                int index = kind == Kind.Punch ? phase switch
                {
                    Phase.Warning => Mathf.Min(7, 4 + Mathf.FloorToInt(Progress * 4f)),
                    Phase.Strike => Progress < .55f ? 9 : 10,
                    Phase.Recover => 11,
                    _ => frame % 4
                } : frame % frames.Length;
                visual.sprite = frames[Mathf.Min(index, frames.Length - 1)];
            }

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (kind == Kind.Drill)
            {
                float tilt = Mathf.DeltaAngle(0f, angle + 90f);
                if (phase is Phase.Pursue or Phase.Recover) tilt *= .22f;
                visual.transform.localRotation = Quaternion.RotateTowards(visual.transform.localRotation,
                    Quaternion.Euler(0f, 0f, tilt), Time.deltaTime * 720f);
            }
            else if (kind == Kind.Punch)
            {
                visual.flipX = direction.x < 0f;
                float tilt = Mathf.DeltaAngle(visual.flipX ? 180f : 0f, angle);
                visual.transform.localRotation = Quaternion.Euler(0f, 0f,
                    phase == Phase.Strike ? tilt : tilt * .24f);
            }

            if (frames.Length > 0)
                visual.color = preparing && Mathf.Repeat(Time.time * 9f, 1f) > .42f ? Accent : Color.white;
        }

        private void StopWarning(EnemyHealth enemy) => warning.enabled = false;

        private void OnDestroy()
        {
            if (health != null) health.Died -= StopWarning;
            if (marker != null) Destroy(marker);
        }
    }
}
