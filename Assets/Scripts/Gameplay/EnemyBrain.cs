using UnityEngine;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(EnemyMotor), typeof(EnemyAttack), typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyNavigation))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        public enum EnemyState { Patrol, Chase, Prepare, Charge, Recover }
        [SerializeField] private PlayerHealth target;
        [SerializeField] private bool startsAggressive = true;
        [SerializeField, Min(0f)] private float patrolRadius = 2f;
        [SerializeField, Min(0f)] private float patrolSpeed = 1.3f;
        [SerializeField, Min(0f)] private float detectionRange = 6f;
        [SerializeField, Min(0f)] private float attackRange = 2.2f;
        [SerializeField, Min(0f)] private float chaseSpeed = 2.5f;
        [SerializeField, Min(0f)] private float chargeSpeed = 5f;
        [SerializeField, Min(0f)] private float prepareDuration = .5f;
        [SerializeField, Min(0f)] private float chargeDuration = .6f;
        [SerializeField, Min(0f)] private float recoveryDuration = 1f;
        [Header("Charge timing")]
        [SerializeField, Min(0f)] private float minChargeInterval = 3f;
        [SerializeField, Min(0f)] private float maxChargeInterval = 6f;
        [SerializeField, Range(0f, 1f)] private float chargeChance = .65f;
        [SerializeField, Min(.1f)] private float retryInterval = 1f;
        private float nextCharge;
        private EnemyNavigation navigation;
        private EnemyHealth health;
        private EnemyMotor motor;
        private EnemyAttack attack;
        private Vector2 center;
        [SerializeField, Min(.1f)] private float patrolArrivalDistance = .35f;
        [SerializeField, Min(.1f)] private float patrolDestinationTimeout = 5f;
        private Vector2 patrolDestination;
        private bool hasPatrolDestination;
        private float patrolDeadline;
        private float stateUntil;
        private float speedMultiplier = 1f;
        private Vector2 chargeDirection;
        public EnemyState State { get; private set; }
        public PlayerHealth Target => target;
        public bool IsAggressive { get; private set; } = true;

        internal void SetAggression(bool aggressive) => IsAggressive = aggressive;

        private void Awake()
        {
            IsAggressive = startsAggressive;
            navigation = GetComponent<EnemyNavigation>();
            health = GetComponent<EnemyHealth>();
            motor = GetComponent<EnemyMotor>();
            attack = GetComponent<EnemyAttack>();
            center = transform.position;
            ScheduleCharge();
        }

        public void Configure(PlayerHealth player, float healthMultiplier, float damageMultiplier, float speedScale)
        {
            target = player;
            speedMultiplier = Mathf.Max(0f, speedScale);
            GetComponent<EnemyHealth>().ApplyHealthMultiplier(healthMultiplier);
            attack.SetDamageMultiplier(damageMultiplier);
        }

        private void FixedUpdate()
        {
            if (target != null && target.Partner != null)
            {
                target = target.Nearest(transform.position);
            }
            if (health.CurrentHealth <= 0) return;
            if (!IsAggressive)
            {
                Patrol();
                return;
            }
            if (target == null)
                target = FindFirstObjectByType<PlayerHealth>();
            if (target == null || !target.IsAlive)
            {
                State = EnemyState.Patrol;
                Patrol();
                return;
            }

            Vector2 delta = (Vector2)target.transform.position - (Vector2)transform.position;
            float distance = delta.magnitude;
            switch (State)
            {
                case EnemyState.Patrol:
                    if (distance <= detectionRange) { hasPatrolDestination = false; navigation.InvalidatePath(); State = EnemyState.Chase; }
                    else Patrol();
                    break;
                case EnemyState.Chase:
                    if (distance > detectionRange) State = EnemyState.Patrol;
                    else if (distance <= attackRange && Time.time >= nextCharge && navigation.HasClearPath(target.transform.position))
                    {
                        if (Random.value > chargeChance)
                        {
                            nextCharge = Time.time + Mathf.Max(.1f, retryInterval);
                            motor.Move(Vector2.zero);
                            break;
                        }
                        State = EnemyState.Prepare;
                        stateUntil = Time.time + prepareDuration;
                        motor.Move(Vector2.zero);
                    }
                    else motor.Move(navigation.DirectionTo(target.transform.position) * chaseSpeed * speedMultiplier);
                    break;
                case EnemyState.Prepare:
                    motor.Move(Vector2.zero);
                    if (Time.time >= stateUntil)
                    {
                        chargeDirection = delta.sqrMagnitude > .001f ? delta.normalized : motor.Direction;
                        attack.BeginCharge();
                        GameplayAudio.Play("CrabAttack", .22f, 1.8f);
                        State = EnemyState.Charge;
                        stateUntil = Time.time + chargeDuration;
                    }
                    break;
                case EnemyState.Charge:
                    motor.Move(chargeDirection * chargeSpeed * speedMultiplier);
                    if (Time.time >= stateUntil)
                    {
                        State = EnemyState.Recover;
                        stateUntil = Time.time + recoveryDuration;
                        motor.Move(Vector2.zero);
                    }
                    break;
                case EnemyState.Recover:
                    motor.Move(Vector2.zero);
                    if (Time.time >= stateUntil) { ScheduleCharge(); State = EnemyState.Chase; }
                    break;
            }
        }

        private void ScheduleCharge()
        {
            float min = Mathf.Max(0f, minChargeInterval);
            nextCharge = Time.time + Random.Range(min, Mathf.Max(min, maxChargeInterval));
        }

        private void Patrol()
        {
            if (patrolRadius <= 0f)
            {
                motor.Move(Vector2.zero);
                return;
            }

            Vector2 position = transform.position;
            if (!hasPatrolDestination || Time.time >= patrolDeadline ||
                Vector2.Distance(position, patrolDestination) <= patrolArrivalDistance)
            {
                hasPatrolDestination = false;
                for (int i = 0; i < 12; i++)
                {
                    Vector2 candidate = center + Random.insideUnitCircle * patrolRadius;
                    if (Vector2.Distance(position, candidate) < patrolArrivalDistance ||
                        !navigation.IsPositionFree(candidate))
                        continue;
                    patrolDestination = candidate;
                    hasPatrolDestination = true;
                    patrolDeadline = Time.time + Mathf.Max(.1f, patrolDestinationTimeout);
                    navigation.InvalidatePath();
                    break;
                }
            }

            if (!hasPatrolDestination)
            {
                motor.Move(Vector2.zero);
                return;
            }

            Vector2 direction = navigation.DirectionTo(patrolDestination);
            if (direction == Vector2.zero)
            {
                hasPatrolDestination = false;
                motor.Move(Vector2.zero);
                return;
            }
            motor.Move(direction * (patrolSpeed * speedMultiplier));
        }
    }
}
