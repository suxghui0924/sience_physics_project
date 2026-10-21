using System;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.HealthSystem
{
    public abstract class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHp = 100;
        [SerializeField] private int currentHp;
        public int MaxHp => maxHp;
        public int CurrentHp => currentHp;
        public bool IsDead => currentHp <= 0;
        public event Action<int, int> HealthChanged;
        public event Action Died;

        protected virtual void Awake()
        {
            maxHp = Mathf.Max(1, maxHp);
            currentHp = maxHp;
        }

        public void TakeDamage(int damage)
        {
            TakeDamage(damage, null);
        }

        public void TakeDamage(int damage, GameObject attacker)
        {
            if (damage <= 0 || IsDead) return;
            damage = ModifyIncomingDamage(damage);
            currentHp = Mathf.Max(0, currentHp - damage);
            bool died = IsDead;
            OnDamaged(damage, attacker);
            if (died) OnDeath();
            HealthChanged?.Invoke(currentHp, maxHp);
            if (died) Died?.Invoke();
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            currentHp = (int)Math.Min(maxHp, (long)currentHp + amount);
            HealthChanged?.Invoke(currentHp, maxHp);
        }

        protected abstract void OnDeath();
        protected virtual int ModifyIncomingDamage(int damage) => damage;
        public void IncreaseMaxHealth(int amount)
        {
            if (amount <= 0 || IsDead) return;
            maxHp = (int)Math.Min(int.MaxValue, (long)maxHp + amount);
            currentHp = (int)Math.Min(maxHp, (long)currentHp + amount);
            HealthChanged?.Invoke(currentHp, maxHp);
        }
        protected virtual void OnDamaged(int damage, GameObject attacker) { }
    }
}
