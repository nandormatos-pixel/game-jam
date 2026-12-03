using OceanDungeon.World;
using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    internal sealed class SubmarineBoss : MonoBehaviour
    {
        private enum AttackStage { Patrol, Aim, Burst, OpenHatch, CloseHatch }

        private static readonly float[] TurretAngles = { 82f, 58f, 44f, 28f, 9f, -6f, -27f, -47f };
        private static readonly Color Warning = new(1f, .65f, .25f);
        private static readonly Color MissileWarning = new(1f, .39f, .24f);

        private RoomView room;
        private PlayerHealth target;
        private EnemyHealth health;
        private Rigidbody2D body;
        private System.Random random;
        private Transform exit, shots;
        private SpriteRenderer hull, turret;
        private Sprite[] hullFrames, turretFrames, hatchFrames, missileFrames;
        private Sprite solid;
        private Vector2 axes;
        private float orbitAngle, aimAngle, orbitSign, bobPhase, speed, turnAt;
        private float stageStarted, actionAt, burstOffset;
        private int rounds, attackNumber, maxHealth;
        private bool lastWasMissile;
        private AttackStage stage;
        private GUIStyle hudText;

        private bool SecondPhase => health.CurrentHealth * 2 <= maxHealth;

        public void Configure(RoomView arena, PlayerHealth player, SubmarineBossArt art, int seed,
            float healthMultiplier, float patrolSpeed)
        {
            room = arena;
            target = player;
            random = new System.Random(seed);
            speed = patrolSpeed;
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var hitbox = GetComponent<CapsuleCollider2D>();
            hitbox.direction = CapsuleDirection2D.Horizontal;
            hitbox.offset = new Vector2(0f, -.14f);
            hitbox.size = new Vector2(3.16f, 1.55f);
            health = GetComponent<EnemyHealth>();
            health.ApplyHealthMultiplier(healthMultiplier);
            maxHealth = health.CurrentHealth;
            health.Died += OnDefeated;

            solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            hullFrames = art.Hull();
            hatchFrames = art.Hatch();
            turretFrames = art.Turret();
            missileFrames = art.Missile();
            hull = MakePart("Casco", 14, Vector2.zero, hullFrames.Length > 0 ? hullFrames[0] : solid);
            turret = MakePart("Torreta", 15, new Vector2(0f, 1.00f), turretFrames.Length > 0 ? turretFrames[0] : solid);
            if (hullFrames.Length == 0)
            {
                hull.transform.localScale = new Vector3(3.3f, 1.6f, 1f);
                hull.color = new Color(.29f, .36f, .43f);
            }
            if (turretFrames.Length == 0)
                turret.transform.localScale = new Vector3(1.3f, .30f, 1f);

            shots = new GameObject("Disparos del jefe").transform;
            shots.SetParent(room.Content, false);
            exit = room.transform.Find("Descend");
            if (exit != null) exit.gameObject.SetActive(false);

            Vector2 localPosition = body.position - (Vector2)room.transform.position;
            orbitAngle = Mathf.Atan2(localPosition.y, localPosition.x);
            aimAngle = DirectionAngle((Vector2)target.transform.position - body.position);
            orbitSign = random.Next(2) == 0 ? -1f : 1f;
            ChooseRoute();
            BeginStage(AttackStage.Patrol, 1.45f);
        }

        private SpriteRenderer MakePart(string partName, int order, Vector2 offset, Sprite sprite)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = offset;
            var renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void FixedUpdate()
        {
            if (target != null && target.Partner != null)
            {
                target = target.Nearest(transform.position);
            }
            if (health.CurrentHealth == 0 || target == null || !target.IsAlive) return;

            float delta = Time.fixedDeltaTime;
            if (Time.time >= turnAt) ChooseRoute();
            orbitAngle += orbitSign * delta * (SecondPhase ? 1.04f : .81f);
            Vector2 center = room.transform.position;
            Vector2 destination = center + new Vector2(Mathf.Cos(orbitAngle) * axes.x,
                Mathf.Sin(orbitAngle) * axes.y + .34f * Mathf.Sin(orbitAngle * 2f + bobPhase));

            // Leave room for the player to dodge when the route comes close to them.
            Vector2 separation = body.position - (Vector2)target.transform.position;
            if (separation.sqrMagnitude is > .001f and < 5.29f)
                destination += separation.normalized * (2.3f - separation.magnitude);

            Vector2 bounds = room.Size * .5f - new Vector2(2f, 2.45f);
            destination = center + new Vector2(
                Mathf.Clamp(destination.x - center.x, -bounds.x, bounds.x),
                Mathf.Clamp(destination.y - center.y, -bounds.y, bounds.y));
            float pace = stage == AttackStage.Patrol ? 1f : .70f;
            body.MovePosition(Vector2.MoveTowards(body.position, destination,
                speed * pace * (SecondPhase ? 1.18f : 1f) * delta));

            // The turret has a turn speed. Holding the aim through a burst gives the player a dodge window.
            if (stage != AttackStage.Burst)
            {
                float desiredAim = DirectionAngle((Vector2)target.transform.position - (Vector2)turret.transform.position);
                aimAngle = Mathf.MoveTowardsAngle(aimAngle, desiredAim, (SecondPhase ? 205f : 160f) * delta);
            }
        }

        private void ChooseRoute()
        {
            axes = new Vector2(room.Size.x * Range(.19f, .30f), room.Size.y * Range(.15f, .24f));
            bobPhase = Range(0f, Mathf.PI * 2f);
            if (random.NextDouble() < .34) orbitSign = -orbitSign;
            turnAt = Time.time + Range(2.8f, 4.6f);
        }

        private void Update()
        {
            if (health.CurrentHealth == 0 || target == null || !target.IsAlive) return;
            if (Time.time >= actionAt) AdvanceAttack();
            DrawHull();
            PointTurret();
        }

        private void AdvanceAttack()
        {
            switch (stage)
            {
                case AttackStage.Patrol:
                    bool missile = attackNumber == 1 || attackNumber > 1 && !lastWasMissile &&
                        random.NextDouble() < (SecondPhase ? .60 : .42);
                    attackNumber++;
                    lastWasMissile = missile;
                    BeginStage(missile ? AttackStage.OpenHatch : AttackStage.Aim, missile ? .92f : .67f);
                    break;
                case AttackStage.Aim:
                    rounds = SecondPhase ? 5 : 4;
                    burstOffset = Range(-4f, 4f);
                    BeginStage(AttackStage.Burst, 0f);
                    break;
                case AttackStage.Burst:
                    float sweep = (SecondPhase ? 4 : 3) - (rounds - 1) * 2f;
                    Vector2 muzzleDirection = Direction(aimAngle);
                    Launch((Vector2)turret.transform.position + muzzleDirection * 1.40f,
                        aimAngle + burstOffset + sweep, false);
                    GameplayAudio.Play("GunShot", .32f, .8f);
                    rounds--;
                    if (rounds == 0) Rest();
                    else actionAt = Time.time + .13f;
                    break;
                case AttackStage.OpenHatch:
                    Vector2 launchPoint = (Vector2)transform.position + Vector2.down * 1.05f;
                    float angle = DirectionAngle((Vector2)target.transform.position - launchPoint);
                    GameplayAudio.Play("Net", .4f, .65f);
                    if (SecondPhase) Launch(launchPoint, angle, true);
                    Launch(launchPoint, angle - 13f, true);
                    Launch(launchPoint, angle + 13f, true);
                    BeginStage(AttackStage.CloseHatch, .42f);
                    break;
                case AttackStage.CloseHatch:
                    Rest();
                    break;
            }
        }

        private void BeginStage(AttackStage next, float duration)
        {
            stage = next;
            stageStarted = Time.time;
            actionAt = stageStarted + duration;
        }

        private void Rest() => BeginStage(AttackStage.Patrol, SecondPhase ? Range(.82f, 1.35f) : Range(1.05f, 1.80f));

        private void DrawHull()
        {
            float foldedAim = Mathf.DeltaAngle(0f, aimAngle);
            hull.flipX = Mathf.Abs(foldedAim) <= 90f;
            bool hatchMoving = stage == AttackStage.OpenHatch || stage == AttackStage.CloseHatch;
            if (hatchMoving && hatchFrames.Length > 0)
            {
                float open = Mathf.InverseLerp(stageStarted, actionAt, Time.time);
                if (stage == AttackStage.CloseHatch) open = 1f - open;
                hull.sprite = hatchFrames[Mathf.RoundToInt(open * (hatchFrames.Length - 1))];
            }
            else if (hullFrames.Length > 0)
                hull.sprite = hullFrames[Mathf.FloorToInt(Time.time * 8f) % hullFrames.Length];
        }

        private void PointTurret()
        {
            float angle = Mathf.DeltaAngle(0f, aimAngle);
            bool flip = Mathf.Abs(angle) > 90f;
            float localAim = flip ? Mathf.DeltaAngle(0f, 180f - angle) : angle;
            if (turretFrames.Length > 0)
            {
                int frame = 0;
                for (int i = 1; i < turretFrames.Length; i++)
                    if (Mathf.Abs(localAim - TurretAngles[i]) < Mathf.Abs(localAim - TurretAngles[frame]))
                        frame = i;

                turret.sprite = turretFrames[frame];
                turret.flipX = flip;
                turret.transform.localRotation = Quaternion.Euler(0f, 0f,
                    (localAim - TurretAngles[frame]) * (flip ? -1f : 1f));
            }
            else
                turret.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            bool flashing = Mathf.Repeat(Time.time * 8f, 1f) > .45f;
            turret.color = stage == AttackStage.Aim && flashing ? Warning : Color.white;
            if (hullFrames.Length > 0)
                hull.color = stage == AttackStage.OpenHatch && flashing ? MissileWarning : Color.white;
        }

        private void Launch(Vector2 position, float angle, bool missile)
        {
            var shot = new GameObject(missile ? "Misil del jefe" : "Ráfaga de torreta");
            shot.transform.SetParent(shots, false);
            shot.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));

            var collider = shot.AddComponent<CircleCollider2D>();
            collider.radius = missile ? .22f : .10f;
            var shotBody = shot.AddComponent<Rigidbody2D>();
            shotBody.freezeRotation = true;

            var appearance = shot.AddComponent<SpriteRenderer>();
            appearance.sortingOrder = 16;
            if (missile && missileFrames.Length > 0)
                shot.AddComponent<BossMissileAnimation>().Configure(appearance, missileFrames);
            else
            {
                appearance.sprite = solid;
                appearance.color = missile ? MissileWarning : Warning;
                shot.transform.localScale = missile
                    ? new Vector3(.62f, .29f, 1f) : new Vector3(.31f, .11f, 1f);
                collider.radius = .5f;
            }

            shot.AddComponent<Projectile>().Launch(Direction(angle), missile ? 15 : 6, gameObject,
                missile ? 6.8f : 12f);
            foreach (var other in shots.GetComponentsInChildren<Collider2D>())
                if (other != collider) Physics2D.IgnoreCollision(collider, other);
        }

        private void OnDefeated(EnemyHealth defeated)
        {
            shots.gameObject.SetActive(false);
            Destroy(shots.gameObject);
            room.MarkCleared();
            if (exit != null) exit.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDefeated;
            if (shots != null) Destroy(shots.gameObject);
            DestroyFrames(hullFrames);
            DestroyFrames(turretFrames);
            DestroyFrames(hatchFrames);
            DestroyFrames(missileFrames);
            if (solid != null) Destroy(solid);
        }

        private static void DestroyFrames(Sprite[] frames)
        {
            if (frames == null) return;
            foreach (Sprite frame in frames) Destroy(frame);
        }

        private void OnGUI()
        {
            if (health == null || health.CurrentHealth <= 0 || target == null || !target.IsAlive || Time.timeScale == 0f)
                return;

            hudText ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            string label = stage == AttackStage.OpenHatch ? "Submarino industrial · Misiles"
                : stage == AttackStage.Aim ? "Submarino industrial · Torreta" : "Submarino industrial";
            ExpeditionUiArt.BossGauge(label, (float)health.CurrentHealth / maxHealth, SecondPhase ? MissileWarning : Warning, hudText);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        private static float DirectionAngle(Vector2 value) => Mathf.Atan2(value.y, value.x) * Mathf.Rad2Deg;
        private static Vector2 Direction(float degrees) =>
            new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}
