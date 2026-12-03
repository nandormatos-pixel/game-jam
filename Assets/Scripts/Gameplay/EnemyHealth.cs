using System;
using System.Collections;
using UnityEngine;

namespace ODS14.Gameplay
{
    public sealed class EnemyHealth : MonoBehaviour
    {
        private const float FadeDuration = .55f;
        private static readonly int CreatureOpacity = Shader.PropertyToID("_CreatureOpacity");
        [SerializeField, Min(1)] private int maxHealth = 30;
        public int CurrentHealth { get; private set; }
        internal int StartingHealth { get; private set; }
        internal static event Action<EnemyHealth> Damaged;
        public event Action<EnemyHealth> Died;

        private void Awake() => StartingHealth = CurrentHealth = Mathf.Max(1, maxHealth);

        public void ApplyHealthMultiplier(float multiplier)
        {
            StartingHealth = CurrentHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * Mathf.Max(0f, multiplier)));
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || CurrentHealth <= 0) return;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            Damaged?.Invoke(this);
            if (CurrentHealth == 0)
            {
                Died?.Invoke(this);
                foreach (var collider in GetComponentsInChildren<Collider2D>())
                    collider.enabled = false;
                foreach (var body in GetComponentsInChildren<Rigidbody2D>())
                    body.simulated = false;
                Destroy(gameObject, FadeDuration);
                if (isActiveAndEnabled) StartCoroutine(Fade());
            }
        }

        private IEnumerator Fade()
        {
            var sprites = GetComponentsInChildren<SpriteRenderer>();
            var initial = Array.ConvertAll(sprites, sprite => sprite.color);
            var meshes = Array.FindAll(GetComponentsInChildren<MeshRenderer>(),
                mesh => mesh.sharedMaterial != null && mesh.sharedMaterial.HasProperty(CreatureOpacity));
            var properties = new MaterialPropertyBlock();
            float started = Time.time;
            while (Time.time - started < FadeDuration)
            {
                float opacity = 1f - Mathf.Clamp01((Time.time - started) / FadeDuration);
                for (int i = 0; i < sprites.Length; i++)
                {
                    Color color = initial[i];
                    color.a *= opacity;
                    sprites[i].color = color;
                }
                foreach (var mesh in meshes)
                {
                    mesh.GetPropertyBlock(properties);
                    properties.SetFloat(CreatureOpacity, opacity);
                    mesh.SetPropertyBlock(properties);
                }
                yield return null;
            }
        }
    }
}
