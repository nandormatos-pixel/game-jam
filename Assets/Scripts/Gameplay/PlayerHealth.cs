using UnityEngine;

namespace ODS14.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 100;
        private PlayerUpgrades upgrades;

        public int MaxHealth => (int)System.Math.Min(int.MaxValue,
            (long)Mathf.Max(1, maxHealth) + (int)(upgrades?.GetModifier(UpgradeEffect.MaxHealth) ?? 0f));
        public int CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0;

        private void Awake()
        {
            upgrades = GetComponent<PlayerUpgrades>();
            CurrentHealth = MaxHealth;
        }

        internal PlayerHealth Partner;
        internal PlayerHealth Nearest(Vector2 position)
        {
            if (Partner == null || !Partner.IsAlive) return this;
            return !IsAlive || ((Vector2)Partner.transform.position - position).sqrMagnitude <
                ((Vector2)transform.position - position).sqrMagnitude ? Partner : this;
        }
        internal void Revive() => CurrentHealth = Mathf.Max(1, MaxHealth / 3);
        internal void Repair(int amount)
        {
            if (IsAlive && amount > 0)
                CurrentHealth += Mathf.Min(amount, MaxHealth - CurrentHealth);
        }

        public void TakeDamage(int amount)
        {
            if (amount > 0 && IsAlive)
            {
                CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
                GameplayAudio.Play("SubmarineHit");
            }
        }
    }
}
