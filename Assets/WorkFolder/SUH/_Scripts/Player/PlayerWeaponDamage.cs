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
        private void Awake()
        {
            emitter = GetComponent<WeaponFireEmitter>();
            owner = GetComponentInParent<PlayerHealth>();
        }
        private void OnEnable() { emitter.Fired += OnFired; }
        private void OnDisable() { if (emitter != null) emitter.Fired -= OnFired; }
        private void OnFired(WeaponFireProfile profile)
        {
            if (owner == null || owner.IsDead) return;
            Transform muzzle = firePoint != null ? firePoint : transform;
            var hits = Physics.RaycastAll(muzzle.position, muzzle.TransformDirection(localFireAxis).normalized,
                range, hitMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(owner.transform)) continue;
                var health = hit.collider.GetComponentInParent<Health>();
                if (health is EnemyHealth) health.TakeDamage(damage, owner.gameObject);
                break;
            }
        }
    }
}
