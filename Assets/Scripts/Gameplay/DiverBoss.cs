using System;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    internal sealed class DiverBoss : MonoBehaviour
    {
        private enum Stage { Swim, Telegraph, Dash, Recover }

        private const int FramesPerStage = 4;
        private const int TotalFrames = FramesPerStage * 3;
        private const float DashSeconds = .42f;
        private const float HitRadius = 1.12f;
        private static readonly Color Alert = new(1f, .68f, .36f);
        private static readonly Color Enraged = new(1f, .33f, .28f);

        private RoomView room;
        private PlayerHealth target;
        private Rigidbody2D playerBody;
        private Rigidbody2D body;
        private EnemyHealth health;
        private SpriteRenderer visual;
        private Sprite[] frames;
        private Transform exit;
        private GUIStyle hudText;
        private Stage stage;
        private float stageStart, stageEnd, orbitSide;
        private Vector2 heading = Vector2.right;
        private int remainingDashes;
        private bool hitThisDash;

        private bool FastPhase => health.CurrentHealth <= health.StartingHealth * .5f;

        internal static Texture2D[] LoadArt()
        {
            var textures = Resources.LoadAll<Texture2D>("BossArt/FirstFloorDiver");
            if (textures.Length != TotalFrames) return null;
            Array.Sort(textures, (a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
            return textures;
        }

        internal void Configure(RoomView arena, PlayerHealth player, Texture2D[] textures, int seed, float healthMultiplier)
        {
            room = arena;
            target = player;
            playerBody = target.GetComponent<Rigidbody2D>();
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var hitbox = GetComponent<CapsuleCollider2D>();
            hitbox.size = new Vector2(1.72f, 1.94f);
            health = GetComponent<EnemyHealth>();
            health.ApplyHealthMultiplier(healthMultiplier);
            health.Died += OnDefeated;

            frames = new Sprite[TotalFrames];
            for (int i = 0; i < frames.Length; i++)
            {
                var frame = textures[i];
                frames[i] = Sprite.Create(frame, new Rect(0, 0, frame.width, frame.height),
                    new Vector2(.5f, .5f), frame.height / 3.65f, 0, SpriteMeshType.FullRect);
            }
            var art = new GameObject("Animación del buzo");
            art.transform.SetParent(transform, false);
            visual = art.AddComponent<SpriteRenderer>();
            visual.sortingOrder = 15;
            visual.sprite = frames[0];

            exit = room.transform.Find("Descend");
            if (exit != null) exit.gameObject.SetActive(false);
            orbitSide = (seed & 1) == 0 ? -1f : 1f;
            Begin(Stage.Swim, .9f);
        }

        private void FixedUpdate()
        {
            if (target != null && target.Partner != null)
            {
                target = target.Nearest(transform.position);
                playerBody = target.GetComponent<Rigidbody2D>();
            }
            if (health == null || health.CurrentHealth == 0 || target == null || !target.IsAlive) return;

            if (Time.fixedTime >= stageEnd)
                Advance();

            if (stage == Stage.Swim)
            {
                Vector2 separation = (Vector2)target.transform.position - body.position;
                Vector2 towardPlayer = separation.sqrMagnitude > .001f ? separation.normalized : heading;
                Vector2 tangent = new Vector2(-towardPlayer.y, towardPlayer.x) * orbitSide;
                float radial = Mathf.Clamp((separation.magnitude - 3.8f) * .55f, -.9f, 1f);
                heading = (tangent + towardPlayer * radial).normalized;
                body.MovePosition(ClampToRoom(body.position + heading * (FastPhase ? 6.3f : 4.9f) * Time.fixedDeltaTime));
            }
            else if (stage == Stage.Dash)
            {
                Vector2 start = body.position;
                Vector2 end = ClampToRoom(start + heading * (FastPhase ? 20f : 16.5f) * Time.fixedDeltaTime);
                DamageAlongDash(start, end);
                body.MovePosition(end);
            }
        }

        private void Advance()
        {
            switch (stage)
            {
                case Stage.Swim:
                    remainingDashes = FastPhase ? 3 : 2;
                    Telegraph(FastPhase ? .27f : .34f);
                    break;
                case Stage.Telegraph:
                    hitThisDash = false;
                    Begin(Stage.Dash, DashSeconds);
                    break;
                case Stage.Dash:
                    if (--remainingDashes > 0)
                        Telegraph(FastPhase ? .17f : .23f);
                    else
                        Begin(Stage.Recover, FastPhase ? 1.0f : 1.3f);
                    break;
                case Stage.Recover:
                    orbitSide = -orbitSide;
                    Begin(Stage.Swim, FastPhase ? .57f : .82f);
                    break;
            }
        }

        private void Telegraph(float seconds)
        {
            Vector2 lead = playerBody != null ? Vector2.ClampMagnitude(playerBody.linearVelocity * .15f, .8f) : Vector2.zero;
            Vector2 aim = ClampToRoom((Vector2)target.transform.position + lead) - body.position;
            if (aim.sqrMagnitude > .001f) heading = aim.normalized;
            Begin(Stage.Telegraph, seconds);
        }

        private void Begin(Stage next, float seconds)
        {
            stage = next;
            stageStart = Time.fixedTime;
            stageEnd = stageStart + seconds;
        }

        private Vector2 ClampToRoom(Vector2 position)
        {
            Vector2 center = room.transform.position;
            Vector2 bounds = room.Size * .5f - new Vector2(1.2f, 1.35f);
            return center + new Vector2(Mathf.Clamp(position.x - center.x, -bounds.x, bounds.x),
                Mathf.Clamp(position.y - center.y, -bounds.y, bounds.y));
        }

        private void DamageAlongDash(Vector2 start, Vector2 end)
        {
            if (hitThisDash) return;
            Vector2 player = target.transform.position;
            Vector2 segment = end - start;
            float t = segment.sqrMagnitude > .0001f
                ? Mathf.Clamp01(Vector2.Dot(player - start, segment) / segment.sqrMagnitude)
                : 0f;
            if ((player - (start + t * segment)).sqrMagnitude > HitRadius * HitRadius) return;
            hitThisDash = true;
            target.TakeDamage(FastPhase ? 16 : 12);
        }

        private void Update()
        {
            if (visual == null || health.CurrentHealth == 0 || !target.IsAlive) return;

            float step = Mathf.InverseLerp(stageStart, stageEnd, Time.time);
            const int pingPongLength = (FramesPerStage - 1) * 2;
            int swimTick = Mathf.FloorToInt(Time.time * (stage == Stage.Swim ? 10f : 6f)) % pingPongLength;
            int swim = Mathf.Min(swimTick, pingPongLength - swimTick);
            int pose = Mathf.Min(FramesPerStage - 1, Mathf.FloorToInt(step * FramesPerStage));
            int first = stage == Stage.Dash ? FramesPerStage : stage == Stage.Recover ? FramesPerStage * 2 : 0;
            visual.sprite = frames[first + (first == 0 ? swim : pose)];
            if (Mathf.Abs(heading.x) > .05f) visual.flipX = heading.x < 0f;
            float tilt = Mathf.Atan2(heading.y, Mathf.Max(.35f, Mathf.Abs(heading.x))) * Mathf.Rad2Deg;
            visual.transform.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Clamp(tilt, -29f, 29f) * (visual.flipX ? -1f : 1f));
            visual.color = stage == Stage.Telegraph
                ? Color.Lerp(Color.white, FastPhase ? Enraged : Alert, Mathf.PingPong(step * 3f, 1f) * .75f)
                : Color.white;
        }

        private void OnDefeated(EnemyHealth defeated)
        {
            room.MarkCleared();
            if (exit != null) exit.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDefeated;
            if (frames != null)
                foreach (var frame in frames) Destroy(frame);
        }

        private void OnGUI()
        {
            if (health == null || health.CurrentHealth <= 0 || target == null || !target.IsAlive || Time.timeScale == 0f) return;
            hudText ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 17,
                normal = { textColor = Color.white }
            };
            ExpeditionUiArt.BossGauge("Buzo de asalto", (float)health.CurrentHealth / health.StartingHealth,
                FastPhase ? Enraged : Alert, hudText);
        }
    }
}
