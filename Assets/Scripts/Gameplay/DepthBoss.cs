using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    internal sealed class DepthBoss : MonoBehaviour
    {
        private enum State { Travel, Warn, Attack, Recover }

        private static readonly Color StrikeColor = new(1f, .44f, .18f);

        private RoomView room;
        private PlayerHealth player;
        private EnemyHealth health;
        private Rigidbody2D body;
        private Transform exit;
        private SpriteRenderer appearance;
        private SpriteRenderer[] warnings;
        private Sprite[] sideDash, frontDash, sideSwim, sideIdle, frontIdle, backIdle;
        private Sprite lineSprite;
        private bool hit;
        private int maxHealth, cycle;
        private State state;
        private float started, ends, bob;
        private Vector2 destination, heading = Vector2.left, attackOrigin, attackDirection;
        private GUIStyle title;

        private bool Enraged => health.CurrentHealth * 2 <= maxHealth;

        public void Configure(RoomView arena, PlayerHealth target, DepthEncounterArt art, bool isCrab,
            float healthMultiplier, int seed)
        {
            if (isCrab)
            {
                var replacement = gameObject.AddComponent<RoboticCrabBoss>();
                if (replacement.Configure(arena, target, healthMultiplier, seed))
                {
                    enabled = false;
                    return;
                }
                Destroy(replacement);
            }
            room = arena;
            player = target;
            health = GetComponent<EnemyHealth>();
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var shell = GetComponent<CapsuleCollider2D>();
            shell.direction = CapsuleDirection2D.Horizontal;
            shell.size = new Vector2(2.28f, 2.0f);
            health.ApplyHealthMultiplier(healthMultiplier);
            maxHealth = health.CurrentHealth;
            health.Died += Defeated;
            exit = room.transform.Find("Descend");
            if (exit != null) exit.gameObject.SetActive(false);
            bob = Mathf.Abs(seed % 128) * .14f;

            lineSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            warnings = new SpriteRenderer[1];
            for (int i = 0; i < warnings.Length; i++)
            {
                warnings[i] = Part("Aviso de ataque", transform, lineSprite, 10);
                warnings[i].enabled = false;
            }

            sideDash = art.SideDash();
            frontDash = art.FrontDash();
            sideSwim = art.SideSwim();
            sideIdle = art.SideIdle();
            frontIdle = art.FrontIdle();
            backIdle = art.BackIdle();
            appearance = Part("Pez", transform, sideIdle.Length > 0 ? sideIdle[0] : null, 14);
            Begin(State.Travel, 1.6f);
        }

        private static SpriteRenderer Part(string partName, Transform parent, Sprite sprite, int sortingOrder)
        {
            var piece = new GameObject(partName);
            piece.transform.SetParent(parent, false);
            var renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void FixedUpdate()
        {
            if (player != null && player.Partner != null)
            {
                player = player.Nearest(transform.position);
            }
            if (health == null || health.CurrentHealth == 0 || player == null || !player.IsAlive) return;
            MoveAngler();
        }

        private void MoveAngler()
        {
            Vector2 delta = (Vector2)player.transform.position - body.position;
            if (state == State.Travel)
            {
                if (delta.sqrMagnitude > .001f) heading = delta.normalized;
                Vector2 strafe = Vector2.Perpendicular(heading) * Mathf.Sin(Time.time * 2.3f + bob);
                Vector2 course = heading * Mathf.Clamp((delta.magnitude - 4.6f) * .52f, -.6f, 1f) + strafe * .78f;
                MoveInside(body.position + Vector2.ClampMagnitude(course, 1f) *
                    (Enraged ? 4.5f : 3.6f) * Time.fixedDeltaTime);
                if (Time.time >= ends)
                {
                    attackOrigin = body.position;
                    attackDirection = heading;
                    destination = KeepInside(attackOrigin + attackDirection * (Enraged ? 10.5f : 9f));
                    if (Vector2.Distance(attackOrigin, destination) < 2f)
                        destination = KeepInside(attackOrigin - attackDirection * 5f);
                    attackDirection = (destination - attackOrigin).normalized;
                    heading = attackDirection;
                    Begin(State.Warn, Enraged ? .57f : .81f);
                }
            }
            else if (state == State.Warn && Time.time >= ends)
                Begin(State.Attack, Enraged ? .31f : .37f);
            else if (state == State.Attack)
            {
                Vector2 next = Vector2.Lerp(attackOrigin, destination, Progress());
                Strike(body.position, next, 1.13f, 26);
                MoveInside(next);
                if (Time.time >= ends) Begin(State.Recover, Enraged ? .64f : .92f);
            }
            else if (state == State.Recover)
            {
                MoveInside(body.position + heading * (1f - Progress()) * 1.6f * Time.fixedDeltaTime);
                if (Time.time >= ends)
                    Begin(State.Travel, Enraged ? .88f + cycle % 2 * .19f : 1.30f + cycle % 3 * .23f);
            }
        }

        private void MoveInside(Vector2 position) => body.MovePosition(KeepInside(position));

        private Vector2 KeepInside(Vector2 position)
        {
            Vector2 center = room.transform.position;
            Vector2 limit = room.Size * .5f - new Vector2(1.45f, 1.3f);
            return center + new Vector2(
                Mathf.Clamp(position.x - center.x, -limit.x, limit.x),
                Mathf.Clamp(position.y - center.y, -limit.y, limit.y));
        }

        private void Strike(Vector2 from, Vector2 to, float radius, int damage)
        {
            if (hit) return;
            Vector2 segment = to - from;
            Vector2 target = (Vector2)player.transform.position - from;
            float projection = Mathf.Clamp01(Vector2.Dot(target, segment) / Mathf.Max(.001f, segment.sqrMagnitude));
            if ((target - segment * projection).sqrMagnitude > radius * radius) return;
            hit = true;
            player.TakeDamage(damage);
        }

        private void Update()
        {
            if (health == null || health.CurrentHealth == 0) return;

            PoseAngler();
            warnings[0].enabled = state == State.Warn;
            if (state == State.Warn)
                DrawWarning(warnings[0], attackOrigin, destination, 2.26f);
        }

        private void PoseAngler()
        {
            bool vertical = Mathf.Abs(heading.y) > Mathf.Abs(heading.x) * 1.65f;
            bool attacking = state == State.Warn || state == State.Attack;
            Sprite[] frames = attacking ? (vertical ? frontDash : sideDash)
                : vertical ? (heading.y < 0f ? frontIdle : backIdle)
                : state == State.Travel ? sideSwim : sideIdle;
            if (frames.Length == 0) return;

            int frame = state == State.Warn ? Mathf.FloorToInt(Progress() * 4f)
                : state == State.Attack ? Mathf.FloorToInt(Mathf.Lerp(4f, frames.Length - 1, Progress()))
                : Mathf.FloorToInt(Time.time * 9f) % frames.Length;
            appearance.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            appearance.flipX = !vertical && heading.x > 0f;
            appearance.color = state == State.Warn && Mathf.Repeat(Time.time * 7f, 1f) > .55f ? StrikeColor : Color.white;
        }

        private void DrawWarning(SpriteRenderer warning, Vector2 from, Vector2 to, float width)
        {
            Vector2 delta = to - from;
            warning.transform.SetPositionAndRotation((from + to) * .5f,
                Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
            warning.transform.localScale = new Vector3(delta.magnitude, width, 1f);
            Color color = StrikeColor;
            color.a = Mathf.Lerp(.12f, .36f, Progress());
            warning.color = color;
        }

        private float Progress() => Mathf.InverseLerp(started, ends, Time.time);

        private void Begin(State next, float duration)
        {
            state = next;
            started = Time.time;
            ends = started + duration;
            if (next == State.Attack)
            {
                hit = false;
                GameplayAudio.Play("CrabAttack", .45f, .72f);
                cycle++;
            }
        }

        private void Defeated(EnemyHealth dead)
        {
            foreach (var warning in warnings) warning.enabled = false;
            room.MarkCleared();
            if (exit != null) exit.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= Defeated;
            if (lineSprite != null) Destroy(lineSprite);
        }

        private void OnGUI()
        {
            if (health == null || health.CurrentHealth == 0 || player == null || !player.IsAlive || Time.timeScale == 0f) return;
            title ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            ExpeditionUiArt.BossGauge("Pez abisal", (float)health.CurrentHealth / maxHealth, Enraged ? StrikeColor : ExpeditionUiArt.Brass, title);
        }
    }
}
