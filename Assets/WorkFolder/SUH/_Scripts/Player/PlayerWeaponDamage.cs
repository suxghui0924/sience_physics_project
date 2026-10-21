using UnityEngine;
using ProjectOverlook.Combat.Weapons;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH._Scripts.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(WeaponFireEmitter))]
    public sealed class PlayerWeaponDamage : MonoBehaviour
    {
        [SerializeField] private Transform firePoint;
        [SerializeField] private Vector3 localFireAxis = Vector3.up;
        [SerializeField, Min(1)] private int damage = 25;
        [SerializeField, Min(0.1f)] private float range = 100f;
        [SerializeField] private LayerMask hitMask = ~0;
        private WeaponFireEmitter emitter;
        private PlayerHealth owner;
        private PlayerUpgrades upgrades;
        public EnemyHealth Target { get; private set; }
        public event System.Action<EnemyHealth> TargetChanged;
        public void SetTarget(EnemyHealth enemy)
        {
            if (Target == enemy) return;
            Target = enemy;
            TargetChanged?.Invoke(enemy);
        }
        public int RollDamage()
        {
            float result = damage * (upgrades != null ? upgrades.Multiplier(UserInterface.Selection.UpgradeType.LaserDamage) : 1);
            float chance = upgrades != null ? Mathf.Clamp01(upgrades.Bonus(UserInterface.Selection.UpgradeType.CriticalChance) / 100f) : 0;
            if (Random.value < chance) result *= 2 + upgrades.Bonus(UserInterface.Selection.UpgradeType.CriticalDamage) / 100f;
            return Mathf.Max(1, Mathf.RoundToInt(result));
        }
        private void Awake()
        {
            emitter = GetComponent<WeaponFireEmitter>();
            owner = GetComponentInParent<PlayerHealth>();
            upgrades = GetComponentInParent<PlayerUpgrades>();
        }
        private void OnEnable() { emitter.Fired += OnFired; }
        private void OnDisable() { if (emitter != null) emitter.Fired -= OnFired; }
        private void OnFired(WeaponFireProfile profile)
        {
            if (owner == null || owner.IsDead || GameplayPause.IsPaused) return;
            EnemyHealth hitEnemy = null;
            Transform muzzle = firePoint != null ? firePoint : transform;
            var hits = Physics.RaycastAll(muzzle.position, muzzle.TransformDirection(localFireAxis).normalized,
                range * (upgrades != null ? upgrades.Multiplier(UserInterface.Selection.UpgradeType.LaserRange) : 1), hitMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(owner.transform)) continue;
                var health = hit.collider.GetComponentInParent<Health>();
                if (health is EnemyHealth enemy)
                {
                    hitEnemy = enemy;
                    SetTarget(enemy);
                    int before = enemy.CurrentHp;
                    enemy.TakeDamage(RollDamage(), owner.gameObject);
                    if (upgrades != null) upgrades.HealFraction((before - enemy.CurrentHp) * upgrades.Bonus(UserInterface.Selection.UpgradeType.LifeSteal) / 100f);
                }
                break;
            }
            if (hitEnemy == null) SetTarget(null);
        }
    }
}
