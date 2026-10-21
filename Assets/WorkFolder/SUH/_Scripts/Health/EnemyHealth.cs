using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies;

namespace WorkFolder.SUH._Scripts.HealthSystem
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealth : Health
    {
        [SerializeField, Min(1)] private int experienceReward = 20;
        private GameObject lastAttacker;
        public int ExperienceReward => experienceReward;
        public static event System.Action<EnemyHealth, GameObject> Defeated;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() { Defeated = null; }
        protected override void OnDamaged(int damage, GameObject attacker)
        {
            lastAttacker = attacker;
            if (!IsDead && TryGetComponent<SlimeEnemy>(out var slime)) slime.OnAttacked(attacker);
        }
        protected override void OnDeath()
        {
            if (TryGetComponent<AbstractEnemy>(out var enemy)) enemy.Die();
            Defeated?.Invoke(this, lastAttacker);
        }
    }
}
