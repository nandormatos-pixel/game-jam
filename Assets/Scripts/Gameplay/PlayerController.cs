using OceanDungeon.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlayerHealth))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField, Min(0f)] private float maxSpeed = 3f;
        [SerializeField, Min(0.01f)] private float acceleration = 14f;
        [SerializeField, Min(0.01f)] private float deceleration = 18f;
        [SerializeField] private Transform hullVisual;

        [Header("Aim")]
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform aimPivot;

        private LocalPilot pilot;
        internal LocalPilot Pilot
        {
            get => pilot;
            set
            {
                pilot = value;
                if (moveAction != null && pilot != null)
                    moveAction.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            }
        }
        private Rigidbody2D body;
        private PlayerHealth health;
        private HazardTarget hazardTarget;
        private Vector2 motorVelocity;
        private PlayerUpgrades upgrades;
        private InputAction moveAction;
        private Vector3 hullScale;
        private Vector2 moveInput;
        private AudioSource motorAudio;

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public bool FacingRight { get; private set; } = true;
        public float MaxSpeed => maxSpeed + (upgrades?.GetModifier(UpgradeEffect.MoveSpeed) ?? 0f);
        internal Vector2 MoveInput => moveInput;

        private void Awake()
        {
            motorAudio = gameObject.AddComponent<AudioSource>();
            motorAudio.playOnAwake = false;
            motorAudio.loop = true;
            motorAudio.spatialBlend = 0f;
            motorAudio.volume = .35f;
            motorAudio.clip = GameplayAudio.Load("Motor");
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<PlayerHealth>();
            hazardTarget = GetComponent<HazardTarget>();
            upgrades = GetComponent<PlayerUpgrades>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            if (hullVisual != null)
                hullScale = hullVisual.localScale;

            // Own an independent action so disabling this player leaves the shared map alone.
            moveAction = inputActions != null ? inputActions.FindAction("Player/Move", true).Clone() : null;
        }

        private void OnEnable() => moveAction?.Enable();

        private void OnDisable()
        {
            moveAction?.Disable();
            moveInput = Vector2.zero;
            if (motorAudio != null) motorAudio.Stop();
        }

        private void OnDestroy() => moveAction?.Dispose();

        private void Update()
        {
            if (!health.IsAlive || Time.timeScale <= 0f)
            {
                if (motorAudio.isPlaying) motorAudio.Stop();
                return;
            }

            if (Pilot != null && Pilot.UsingPad) moveInput = Pilot.Pad?.leftStick.ReadValue() ?? Vector2.zero;
            else moveInput = Vector2.ClampMagnitude(moveAction?.ReadValue<Vector2>() ?? Vector2.zero, 1f);
            if (Pilot?.Tools?.IsDrilling == true) moveInput = Vector2.zero;
            if (moveInput.sqrMagnitude > .01f && motorAudio.clip != null)
            {
                if (!motorAudio.isPlaying) motorAudio.Play();
            }
            else if (motorAudio.isPlaying) motorAudio.Stop();
            if (Mathf.Abs(moveInput.x) > 0.01f)
            {
                FacingRight = moveInput.x > 0f;
                if (hullVisual != null)
                {
                    float facing = FacingRight ? 1f : -1f;
                    hullVisual.localScale = new Vector3(hullScale.x * facing, hullScale.y, hullScale.z);
                }
            }
        }

        private void FixedUpdate()
        {
            Vector2 targetVelocity = health.IsAlive ? moveInput * MaxSpeed : Vector2.zero;
            float rate = targetVelocity.sqrMagnitude > 0f ? acceleration : deceleration;
            if (hazardTarget == null)
            {
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, targetVelocity, rate * Time.fixedDeltaTime);
                return;
            }

            // Currents and nets modify the result once, without feeding it back into acceleration.
            motorVelocity = Vector2.MoveTowards(motorVelocity, targetVelocity, rate * Time.fixedDeltaTime);
            body.linearVelocity = hazardTarget.ModifyVelocity(motorVelocity);
        }

        internal void ResetMotorVelocity() => motorVelocity = Vector2.zero;

        private void LateUpdate()
        {
            if (!health.IsAlive) return;
            if (Pilot != null && Pilot.UsingPad)
            {
                Vector2 stick = Pilot.Pad?.rightStick.ReadValue() ?? Vector2.zero;
                if (stick.sqrMagnitude > .04f) AimDirection = stick.normalized;
                if (aimPivot != null) aimPivot.right = AimDirection;
                return;
            }
            if (Mouse.current == null)
                return;

            Camera cameraForAim = aimCamera != null ? aimCamera : Camera.main;
            if (cameraForAim == null)
                return;

            Vector3 origin = aimPivot != null ? aimPivot.position : transform.position;
            var plane = new Plane(Vector3.forward, origin);
            Ray ray = cameraForAim.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!plane.Raycast(ray, out float distance))
                return;

            Vector2 direction = ray.GetPoint(distance) - origin;
            if (direction.sqrMagnitude < 0.000001f)
                return;

            AimDirection = direction.normalized;
            if (aimPivot != null)
                aimPivot.right = AimDirection;
        }
    }
}

