using System.Collections.Generic;
using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    internal sealed class RoboticCrabBoss : MonoBehaviour
    {
        private enum State { Entrance, Travel, Warn, Strike, Recover, Destroyed }
        private enum Attack { Pincers, Pressure, Ram }

        private const float ClawRadius = .52f;
        private const float PressureRadius = .46f;
        private static readonly Color Danger = new(.89f, .43f, .22f);
        private static readonly Color Exposed = new(.97f, .78f, .46f);
        private static readonly Attack[] Basic = { Attack.Pincers };
        private static readonly Attack[] Flanking = { Attack.Pressure, Attack.Pincers };
        private static readonly Attack[] Critical = { Attack.Ram, Attack.Pressure, Attack.Pincers };

        private readonly Vector2[] laneStarts = new Vector2[5];
        private readonly Vector2[] laneEnds = new Vector2[5];
        private readonly SpriteRenderer[] telegraphs = new SpriteRenderer[5];
        private readonly SpriteRenderer[] wavefronts = new SpriteRenderer[5];
        private readonly Vector2[] retracted = new Vector2[2];
        private readonly Vector2[] extended = new Vector2[2];
        private readonly List<Fragment> fragments = new();
        private RoomView room;
        private PlayerHealth player;
        private Collider2D playerHull;
        private EnemyHealth health;
        private Rigidbody2D body, armor;
        private CapsuleCollider2D hurtBox, plating;
        private Transform exit;
        private RoboticCrabTuning tuning;
        private RoboticCrabRig rig;
        private AudioSource audioSource;
        private Sprite line, ring;
        private Texture2D ringTexture;
        private SpriteRenderer core;
        private System.Random effects;
        private GUIStyle gaugeLabel;
        private State state;
        private Attack attack;
        private RoboticCrabTuning.Timing timing;
        private int phase, phaseTurn, patternPhase = -1, lanes, side;
        private float began, ends, previousProgress, stride, shakeUntil, flashUntil;
        private bool hit;
        private Vector2 destination, origin;

        internal bool Configure(RoomView arena, PlayerHealth target, float healthMultiplier, int seed)
        {
            tuning = Resources.Load<RoboticCrabTuning>("RoboticCrab/Ajustes");
            if (tuning == null)
            {
                Debug.LogError("Faltan los ajustes del cangrejo robótico.", this);
                return false;
            }
            room = arena;
            player = target;
            playerHull = target.GetComponent<Collider2D>();
            effects = new System.Random(seed);
            side = (seed & 1) != 0 ? -1 : 1;
            health = GetComponent<EnemyHealth>();
            health.ApplyHealthMultiplier(healthMultiplier * tuning.healthScale);
            health.Died += Defeat;
            EnemyHealth.Damaged += OnDamaged;

            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            hurtBox = GetComponent<CapsuleCollider2D>();
            hurtBox.direction = CapsuleDirection2D.Horizontal;
            hurtBox.size = new Vector2(3.35f, 2.72f) * tuning.size;
            // Shots already stop at solid colliders. The attached health is reachable while the plates are open.
            armor = new GameObject("Blindaje del cangrejo").AddComponent<Rigidbody2D>();
            armor.transform.SetParent(room.Content, false);
            armor.bodyType = RigidbodyType2D.Kinematic;
            armor.interpolation = body.interpolation;
            armor.position = body.position;
            plating = armor.gameObject.AddComponent<CapsuleCollider2D>();
            plating.direction = hurtBox.direction;
            plating.size = hurtBox.size;

            exit = room.transform.Find("Descend");
            if (exit != null) exit.gameObject.SetActive(false);
            rig = new RoboticCrabRig(transform, tuning.size);
            rig.SetParts(tuning.phases[0]);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = tuning.volume;
            line = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            ring = CreateRing();
            core = RoboticCrabRig.Part("Núcleo expuesto", transform, 17);
            core.sprite = ring;
            core.enabled = false;
            core.transform.localScale = Vector3.one * (tuning.size * .90f);
            for (int i = 0; i < telegraphs.Length; i++)
            {
                telegraphs[i] = RoboticCrabRig.Part("Trayectoria anunciada", transform, 10);
                telegraphs[i].sprite = line;
                wavefronts[i] = RoboticCrabRig.Part("Frente de presión", transform, 17);
                wavefronts[i].sprite = ring;
            }
            HideTrajectories();
            destination = Inside(new Vector2(transform.position.x, FloorY()));
            origin = Inside(destination + Vector2.up * .75f);
            body.position = armor.position = origin;
            Begin(State.Entrance, tuning.arrivalSeconds);
            return true;
        }

        private void FixedUpdate()
        {
            if (player != null && player.Partner != null)
            {
                player = player.Nearest(transform.position);
                playerHull = player.GetComponent<Collider2D>();
            }
            if (rig == null || state == State.Destroyed || !player.IsAlive) return;
            float progress = Progress();
            switch (state)
            {
                case State.Entrance:
                    Move(Vector2.Lerp(origin, destination, Ease(progress)));
                    if (progress >= 1f) Travel();
                    break;
                case State.Travel:
                    Vector2 next = Vector2.MoveTowards(body.position, destination, tuning.movementSpeed * Time.fixedDeltaTime);
                    stride += Vector2.Distance(next, body.position) * 6.5f;
                    Move(next);
                    if ((next - destination).sqrMagnitude < .0025f) Warn(next);
                    break;
                case State.Warn:
                    if (progress >= 1f) Begin(State.Strike, timing.strike);
                    break;
                case State.Strike:
                    Execute(previousProgress, progress);
                    previousProgress = progress;
                    if (progress >= 1f) Begin(State.Recover, timing.recovery);
                    break;
                case State.Recover:
                    if (progress >= 1f) Travel();
                    break;
            }
        }

        private void Travel()
        {
            if (patternPhase != phase)
            {
                patternPhase = phase;
                phaseTurn = 0;
            }
            Attack[] pattern = phase == 0 ? Basic : phase == 1 ? Flanking : Critical;
            attack = pattern[phaseTurn++ % pattern.Length];
            timing = attack == Attack.Pincers ? tuning.pincer : attack == Attack.Pressure ? tuning.pressure : tuning.ram;
            Vector2 center = room.transform.position;
            float x = phase == 0
                ? Mathf.Clamp(playerHull.bounds.center.x, center.x - room.Size.x * .22f, center.x + room.Size.x * .22f)
                : center.x + side * room.Size.x * .29f;
            float rise = phase == 0 ? Mathf.Clamp((playerHull.bounds.center.y - FloorY() - 2.3f) * .5f, 0f, 1.15f)
                : attack == Attack.Pressure ? .85f : 0f;
            destination = Inside(new Vector2(x, FloorY() + rise));
            side = -side;
            Begin(State.Travel, 0f);
        }

        private void Warn(Vector2 at)
        {
            origin = at;
            Vector2 target = playerHull.bounds.center;
            Vector2 aimed = (target - at).sqrMagnitude > .02f ? (target - at).normalized : Vector2.up;
            lanes = 0;
            switch (attack)
            {
                case Attack.Pincers:
                    lanes = 2;
                    Vector2 raised = new Vector2(aimed.x * .77f, Mathf.Max(.50f, aimed.y)).normalized;
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 shoulder = RoboticCrabRig.Shoulder(i);
                        Vector2 direction = Rotate(raised, i == 0 ? 9f : -9f);
                        extended[i] = RoboticCrabRig.LimitClaw(i, shoulder + direction * 2.65f);
                        retracted[i] = RoboticCrabRig.LimitClaw(i, shoulder +
                            ((RoboticCrabRig.RestClaw(i) - shoulder).normalized - raised * .30f).normalized * 1.38f);
                        laneStarts[i] = origin + retracted[i] * tuning.size;
                        laneEnds[i] = origin + extended[i] * tuning.size;
                    }
                    break;
                case Attack.Pressure:
                    lanes = patternPhase == 2 ? 5 : 3;
                    float angle = Mathf.Clamp(Vector2.SignedAngle(Vector2.up, aimed), -64f, 64f);
                    for (int i = 0; i < lanes; i++)
                    {
                        Vector2 direction = Rotate(Vector2.up, angle + (i - (lanes - 1) * .5f) * 23f);
                        laneStarts[i] = origin + direction * (1.21f * tuning.size);
                        laneEnds[i] = RayEnd(laneStarts[i], direction);
                    }
                    break;
                case Attack.Ram:
                    lanes = 1;
                    laneStarts[0] = at;
                    laneEnds[0] = Inside(at + aimed * 10.4f);
                    if ((laneEnds[0] - at).sqrMagnitude < 4f)
                        laneEnds[0] = Inside(at + new Vector2(-Mathf.Sign(at.x - room.transform.position.x) * 7f, 1.5f));
                    break;
            }
            Begin(State.Warn, timing.windup);
        }

        private void Execute(float before, float now)
        {
            switch (attack)
            {
                case Attack.Pincers:
                    for (int i = 0; i < 2; i++)
                    {
                        float oldReach = Extension(i, before);
                        float newReach = Extension(i, now);
                        if (newReach > .16f && newReach > oldReach)
                            Strike(Vector2.Lerp(laneStarts[i], laneEnds[i], Mathf.Max(.16f, oldReach)),
                                Vector2.Lerp(laneStarts[i], laneEnds[i], newReach), ClawRadius * tuning.size);
                    }
                    break;
                case Attack.Pressure:
                    for (int i = 0; i < lanes; i++)
                    {
                        float oldWave = WaveProgress(i, before);
                        float wave = WaveProgress(i, now);
                        if (wave > oldWave && (laneEnds[i] - laneStarts[i]).sqrMagnitude > .05f)
                            Strike(Vector2.Lerp(laneStarts[i], laneEnds[i], oldWave),
                                Vector2.Lerp(laneStarts[i], laneEnds[i], wave), PressureRadius);
                    }
                    break;
                case Attack.Ram:
                    Vector2 last = Vector2.Lerp(laneStarts[0], laneEnds[0], Ease(before));
                    Vector2 next = Vector2.Lerp(laneStarts[0], laneEnds[0], Ease(now));
                    Strike(last, next, RamRadius);
                    stride += Vector2.Distance(last, next) * 6.5f;
                    Move(next);
                    break;
            }
        }

        private void Strike(Vector2 from, Vector2 to, float radius)
        {
            if (hit || !player.IsAlive) return;
            Vector2 segment = to - from;
            Vector2 center = playerHull.bounds.center;
            float fraction = Mathf.Clamp01(Vector2.Dot(center - from, segment) / Mathf.Max(.001f, segment.sqrMagnitude));
            Vector2 closest = from + segment * fraction;
            if ((playerHull.ClosestPoint(closest) - closest).sqrMagnitude > radius * radius) return;
            hit = true;
            player.TakeDamage(timing.damage);
            Play(tuning.impact);
        }

        private float RamRadius => 1.42f * tuning.size;
        private float FloorY() => room.transform.position.y - room.Size.y * .5f + 2.30f * tuning.size;
        private float Extension(int claw, float progress)
        {
            float delay = patternPhase == 0 ? 0f : claw * .27f;
            return Ease(Mathf.InverseLerp(delay, delay + .64f, progress));
        }
        private float WaveProgress(int lane, float progress)
        {
            float delay = patternPhase == 2 ? Mathf.Abs(lane - lanes / 2) * .075f : lane * .035f;
            return Mathf.InverseLerp(delay, delay + .82f, progress);
        }
        private float Progress() => Mathf.InverseLerp(began, ends, Time.time);
        private static float Ease(float t) => t * t * (3f - 2f * t);
        private static Vector2 Rotate(Vector2 vector, float degrees) =>
            Quaternion.Euler(0f, 0f, degrees) * vector;

        private void Begin(State next, float duration)
        {
            state = next;
            began = Time.time;
            ends = began + duration;
            if (next == State.Strike)
            {
                hit = false;
                previousProgress = 0f;
                GameplayAudio.Play("CrabAttack");
                Play(tuning.impact);
            }
            hurtBox.enabled = next == State.Recover;
            plating.enabled = next != State.Recover && next != State.Entrance && next != State.Destroyed;
            HideTrajectories();
        }

        private void Move(Vector2 position)
        {
            body.MovePosition(position);
            armor.MovePosition(position);
        }

        private Vector2 Inside(Vector2 point)
        {
            Vector2 center = room.transform.position;
            float limitX = Mathf.Max(0f, room.Size.x * .5f - 3.20f * tuning.size);
            float highY = Mathf.Max(FloorY(), center.y + room.Size.y * .5f - 2.40f * tuning.size);
            return new Vector2(Mathf.Clamp(point.x, center.x - limitX, center.x + limitX), Mathf.Clamp(point.y, FloorY(), highY));
        }

        private Vector2 RayEnd(Vector2 from, Vector2 direction)
        {
            Vector2 center = room.transform.position;
            Vector2 half = room.Size * .5f - Vector2.one * PressureRadius;
            float x = Mathf.Abs(direction.x) < .001f ? 16f : (center.x + Mathf.Sign(direction.x) * half.x - from.x) / direction.x;
            float y = Mathf.Abs(direction.y) < .001f ? 16f : (center.y + Mathf.Sign(direction.y) * half.y - from.y) / direction.y;
            return from + direction * Mathf.Clamp(Mathf.Min(x, y), 0f, 15f);
        }

        private void LateUpdate()
        {
            if (rig == null) return;
            bool dying = state == State.Destroyed;
            float progress = Progress();
            float shake = Mathf.Clamp01((shakeUntil - Time.time) / tuning.transitionSeconds);
            float recoil = Mathf.Sin(Time.time * 91f) * shake * .085f;
            float lean = dying ? -14f * Ease(progress) : state == State.Travel ? Mathf.Sin(stride) * 2.1f : 0f;
            float sag = dying ? progress : state == State.Recover ? Mathf.Sin(progress * Mathf.PI) * .22f : 0f;
            if (attack == Attack.Ram && state is (State.Warn or State.Strike))
            {
                float charge = state == State.Warn ? Ease(progress) : 1f - .75f * progress;
                lean = -Mathf.Sign(laneEnds[0].x - laneStarts[0].x) * charge * 7f;
                sag = charge * .16f;
            }
            rig.Pose(ClawPose(0, progress), ClawPose(1, progress), stride, lean, sag, recoil,
                Mathf.Clamp01((flashUntil - Time.time) * 10f), dying);

            core.enabled = state == State.Recover && player.IsAlive;
            core.transform.localPosition = new Vector2(recoil, -sag * .66f);
            core.color = new Color(Exposed.r, Exposed.g, Exposed.b, .57f + .25f * Mathf.Sin(Time.time * 8f));
            if (state == State.Warn && player.IsAlive)
                DrawWarnings(progress);
            else if (state == State.Strike && attack == Attack.Pressure && player.IsAlive)
                DrawPressure(progress);
            else if (!player.IsAlive)
                HideTrajectories();
            MoveFragments();
        }

        private Vector2 ClawPose(int claw, float progress)
        {
            Vector2 rest = RoboticCrabRig.RestClaw(claw);
            if (state == State.Destroyed)
                return Vector2.Lerp(rest, new Vector2(rest.x * 1.08f, -.80f), Ease(progress));
            if (attack != Attack.Pincers)
            {
                float brace = state == State.Warn ? Ease(progress) : state == State.Strike ? 1f
                    : state == State.Recover ? 1f - Ease(Mathf.Min(progress * 2.8f, 1f)) : 0f;
                Vector2 aimedPose = attack == Attack.Ram ? new Vector2(rest.x * .69f, 1.56f)
                    : new Vector2(rest.x * 1.21f, .88f);
                return Vector2.Lerp(rest, aimedPose, brace);
            }
            return state switch
            {
                State.Warn => Vector2.Lerp(rest, retracted[claw], Ease(progress)),
                State.Strike => Vector2.Lerp(retracted[claw], extended[claw], Extension(claw, progress)),
                State.Recover => Vector2.Lerp(extended[claw], rest, Ease(Mathf.Min(progress * 2.8f, 1f))),
                _ => rest
            };
        }

        private void DrawWarnings(float progress)
        {
            float radius = attack == Attack.Pincers ? ClawRadius * tuning.size :
                attack == Attack.Ram ? RamRadius : PressureRadius;
            for (int i = 0; i < lanes; i++)
            {
                Vector2 delta = laneEnds[i] - laneStarts[i];
                var marker = telegraphs[i];
                marker.enabled = delta.sqrMagnitude > .005f;
                marker.color = new Color(Danger.r, Danger.g, Danger.b, .14f + progress * .23f);
                marker.transform.SetPositionAndRotation((laneStarts[i] + laneEnds[i]) * .5f,
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
                marker.transform.localScale = new Vector3(delta.magnitude, radius * 2f, 1f);
            }
        }

        private void DrawPressure(float progress)
        {
            for (int i = 0; i < lanes; i++)
            {
                float wave = WaveProgress(i, progress);
                var marker = wavefronts[i];
                marker.enabled = wave > 0f && wave < 1f;
                marker.transform.position = Vector2.Lerp(laneStarts[i], laneEnds[i], wave);
                marker.transform.localScale = Vector3.one * (PressureRadius * 2f);
                marker.color = new Color(.70f, .91f, .90f, .82f);
            }
        }

        private void HideTrajectories()
        {
            for (int i = 0; i < telegraphs.Length; i++)
                telegraphs[i].enabled = wavefronts[i].enabled = false;
            core.enabled = false;
        }

        private void OnDamaged(EnemyHealth damaged)
        {
            if (damaged != health) return;
            GameplayAudio.Play("CrabHit");
            if (health.CurrentHealth == 0) return;
            flashUntil = Time.time + .12f;
            float ratio = (float)health.CurrentHealth / health.StartingHealth;
            int next = ratio <= tuning.ThirdThreshold ? 2 : ratio <= tuning.phaseTwo ? 1 : 0;
            if (next <= phase) return;
            phase = next;
            rig.SetParts(tuning.phases[phase]);
            shakeUntil = Time.time + tuning.transitionSeconds;
            if (state == State.Recover) ends = Mathf.Max(ends, shakeUntil);
            Scatter(phase == 2 ? 8 : 5, false);
            Play(tuning.phaseFault);
        }

        private void Defeat(EnemyHealth defeated)
        {
            phase = 2;
            rig.SetParts(tuning.phases[phase]);
            Begin(State.Destroyed, .52f);
            Scatter(11, true);
            Play(tuning.collapse);
            room.MarkCleared();
            if (exit != null) exit.gameObject.SetActive(true);
        }

        private struct Fragment
        {
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float age, duration, spin;
        }

        private void Scatter(int count, bool destruction)
        {
            for (int i = 0; i < count; i++)
            {
                bool scrap = i % 3 == 0;
                var sprite = RoboticCrabRig.Part(scrap ? "Metal desprendido" : "Chispa", transform, 18);
                sprite.sprite = scrap ? rig.Fragment(i) : line;
                sprite.color = scrap ? new Color(.62f, .55f, .48f) : Exposed;
                sprite.transform.localPosition = new Vector3(i % 2 == 0 ? .33f : -.33f, .35f, 0);
                sprite.transform.localScale = scrap ? Vector3.one * .17f : new Vector3(.10f, .035f, 1f);
                float angle = (float)effects.NextDouble() * 360f;
                fragments.Add(new Fragment { renderer = sprite, velocity = Rotate(Vector2.right, angle) * (destruction ? 3.7f : 2.5f),
                    duration = scrap ? .48f : .28f, spin = 200f - (float)effects.NextDouble() * 400f });
            }
        }

        private void MoveFragments()
        {
            for (int i = fragments.Count - 1; i >= 0; i--)
            {
                Fragment piece = fragments[i];
                piece.age += Time.deltaTime;
                if (piece.age >= piece.duration)
                {
                    // EnemyHealth owns the fade and retains these renderers until the boss is removed.
                    if (state == State.Destroyed) piece.renderer.enabled = false;
                    else Destroy(piece.renderer.gameObject);
                    fragments.RemoveAt(i);
                    continue;
                }
                piece.velocity += Vector2.down * (3f * Time.deltaTime);
                var pose = piece.renderer.transform;
                pose.localPosition += (Vector3)(piece.velocity * Time.deltaTime);
                pose.Rotate(0f, 0f, piece.spin * Time.deltaTime);
                fragments[i] = piece;
            }
        }

        private Sprite CreateRing()
        {
            const int size = 32;
            ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float distance = new Vector2(i % size - 15.5f, i / size - 15.5f).sqrMagnitude;
                if (distance >= 155f && distance <= 224f) pixels[i] = new Color32(255, 255, 255, 255);
            }
            ringTexture.SetPixels32(pixels);
            ringTexture.Apply(false, true);
            return Sprite.Create(ringTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        private void Play(AudioClip clip)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        private void OnDestroy()
        {
            EnemyHealth.Damaged -= OnDamaged;
            if (health != null) health.Died -= Defeat;
            if (armor != null) Destroy(armor.gameObject);
            if (line != null) Destroy(line);
            if (ring != null) Destroy(ring);
            if (ringTexture != null) Destroy(ringTexture);
        }

        private void OnGUI()
        {
            if (rig == null || state == State.Destroyed || !player.IsAlive || Time.timeScale == 0f) return;
            gaugeLabel ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold };
            gaugeLabel.normal.textColor = Color.white;
            ExpeditionUiArt.BossGauge("Cangrejo blindado", (float)health.CurrentHealth / health.StartingHealth,
                phase == 2 ? Danger : ExpeditionUiArt.Brass, gaugeLabel);
        }
    }
}
