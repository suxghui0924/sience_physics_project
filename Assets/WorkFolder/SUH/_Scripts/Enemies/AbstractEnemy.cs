using UnityEngine;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.Enemies
{
    [RequireComponent(typeof(EnemyHealth))]
    public abstract class AbstractEnemy : MonoBehaviour
    {
        [field: SerializeField, Min(1)] public int Damage { get; private set; } = 10;
        [field: SerializeField, Min(1)] public int Cooldown { get; private set; } = 1;
        [field: SerializeField, Min(0)] public float KnockbackPower { get; private set; } = 2f;
        public float LastAttackTime { get; set; } = float.NegativeInfinity;
        public Collider whatIsTarget;
        public Transform targetTrm;
        public bool CanStateChanged { get; protected set; } = true;
        public bool IsDead { get; protected set; }
        public Animator Animator { get; protected set; }
        public GameObject TryGetPlayer()
        {
            var player = FindFirstObjectByType<PlayerHealth>();
            return player != null && !player.IsDead ? player.gameObject : null;
        }
        public abstract void Die();
        public abstract void AnimationEndTrigger();
    }
}
