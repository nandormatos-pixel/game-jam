using UnityEngine;
using UnityEngine.InputSystem;

namespace ODS14.Gameplay
{
    [RequireComponent(typeof(PlayerController), typeof(PlayerHealth))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        private const int MaxProjectiles = 5;
        private const float BarrelSpacing = .14f;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Sprite launcherSprite;
        [SerializeField] private Sprite bubbleSprite;
        [SerializeField] private Transform firePoint;
        [SerializeField, Min(0.01f)] private float shotsPerSecond = 3f;
        [SerializeField, Min(1)] private int damage = 6;
        private PlayerController controller;
        private PlayerHealth health;
        private PlayerUpgrades upgrades;
        private float nextShot;
        private bool waitForMouseRelease;
        private readonly Collider2D[] volley = new Collider2D[MaxProjectiles];
        private readonly SpriteRenderer[] barrels = new SpriteRenderer[MaxProjectiles];
        private int visibleProjectiles;
        private Color visibleTint;

        public int Damage => (int)System.Math.Min(int.MaxValue,
            (long)damage + (int)(upgrades?.GetModifier(UpgradeEffect.Damage) ?? 0f));
        public float ShotsPerSecond => Mathf.Max(0.01f,
            shotsPerSecond + (upgrades?.GetModifier(UpgradeEffect.FireRate) ?? 0f));
        public float ProjectileSpeed => projectilePrefab == null ? 0f :
            projectilePrefab.Speed + (upgrades?.GetModifier(UpgradeEffect.ProjectileSpeed) ?? 0f);
        public int ProjectilesPerShot => 1 + Mathf.Clamp((int)(upgrades?.GetModifier(UpgradeEffect.ProjectileCount) ?? 0f),
            0, MaxProjectiles - 1);

        public Color WeaponTint
        {
            get
            {
                float rate = upgrades?.GetModifier(UpgradeEffect.FireRate) ?? 0f;
                float weapons = (upgrades?.GetModifier(UpgradeEffect.Damage) ?? 0f) +
                    (upgrades?.GetModifier(UpgradeEffect.ProjectileSpeed) ?? 0f);
                Color baseTint = ProjectilesPerShot > 1 ? new Color(1f, .52f, .25f) : new Color(.56f, .7f, .78f);
                Color upgradedTint = Color.Lerp(baseTint, new Color(1f, .76f, .34f), weapons / (weapons + 10f));
                return Color.Lerp(upgradedTint, new Color(.33f, 1f, .86f), Mathf.Min(.75f, rate * .3f));
            }
        }

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            upgrades = GetComponent<PlayerUpgrades>();
        }

        internal void SuppressUntilRelease() => waitForMouseRelease = true;

        private void LateUpdate()
        {
            UpdateBarrels();
            bool firing = controller.Pilot?.UsingPad == true
                ? controller.Pilot.Pad?.rightTrigger.isPressed == true : Mouse.current?.leftButton.isPressed == true;
            if (!firing) waitForMouseRelease = false;
            if (!health.IsAlive || controller.Pilot?.Tools?.IsDrilling == true || Time.timeScale <= 0f || waitForMouseRelease || !firing ||
                Time.time < nextShot || projectilePrefab == null || firePoint == null)
                return;

            int count = ProjectilesPerShot;
            Vector2 aim = controller.AimDirection;
            Vector2 lateral = new Vector2(-aim.y, aim.x);
            for (int index = 0; index < count; index++)
            {
                float lane = Lane(index, count);
                Vector2 direction = Quaternion.Euler(0f, 0f, lane * 9f) * aim;
                var projectile = Instantiate(projectilePrefab,
                    firePoint.position + (Vector3)(lateral * (lane * BarrelSpacing)), Quaternion.identity);
                projectile.Launch(direction, Damage, gameObject, ProjectileSpeed);
                if (projectile.TryGetComponent<SpriteRenderer>(out var shotVisual))
                {
                    if (bubbleSprite != null)
                    {
                        shotVisual.sprite = bubbleSprite;
                        shotVisual.transform.right = direction;
                    }
                    shotVisual.color = WeaponTint;
                }
                var collider = projectile.GetComponent<Collider2D>();
                for (int other = 0; other < index; other++)
                    Physics2D.IgnoreCollision(collider, volley[other]);
                volley[index] = collider;
            }

            GameplayAudio.Play("GunShot", .55f);
            nextShot = Time.time + 1f / ShotsPerSecond;
        }

        private static float Lane(int index, int count) => index - (count - 1) * .5f;

        private void UpdateBarrels()
        {
            if (firePoint == null || projectilePrefab == null)
                return;

            int count = ProjectilesPerShot;
            Color tint = WeaponTint;
            if (count == visibleProjectiles && tint == visibleTint)
                return;

            if (!projectilePrefab.TryGetComponent<SpriteRenderer>(out var source))
                return;

            for (int index = 0; index < count; index++)
            {
                if (barrels[index] == null)
                {
                    var barrel = new GameObject("Cañón").transform;
                    barrel.SetParent(firePoint, false);
                    barrel.localScale = launcherSprite != null ? Vector3.one : new Vector3(.45f, .11f, 1f);
                    barrels[index] = barrel.gameObject.AddComponent<SpriteRenderer>();
                    barrels[index].sortingOrder = 8;
                    barrels[index].sprite = launcherSprite != null ? launcherSprite : source.sprite;
                    barrels[index].sharedMaterial = source.sharedMaterial;
                }
                barrels[index].transform.localPosition = new Vector3(-.24f, Lane(index, count) * BarrelSpacing, 0f);
                barrels[index].color = tint;
                barrels[index].enabled = true;
            }
            for (int index = count; index < visibleProjectiles; index++)
                barrels[index].enabled = false;

            visibleProjectiles = count;
            visibleTint = tint;
        }
    }
}
