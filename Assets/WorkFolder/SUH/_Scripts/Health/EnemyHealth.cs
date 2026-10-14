using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies;

namespace WorkFolder.SUH._Scripts.HealthSystem
{
    [DisallowMultipleComponent]
    public sealed class EnemyHealth : Health
    {
        protected override void OnDamaged(int damage, GameObject attacker)
        {
            if (!IsDead && TryGetComponent<SlimeEnemy>(out var slime)) slime.OnAttacked(attacker);
        }
        protected override void OnDeath()
        {
            if (TryGetComponent<AbstractEnemy>(out var enemy)) enemy.Die();
        }
    }
}
