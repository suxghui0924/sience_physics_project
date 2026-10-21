using UnityEngine;
using ProjectOverlook.Combat.Weapons;
using Script.Robot;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH._Scripts.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerDeathIK))]
    public sealed class PlayerHealth : Health
    {
        [SerializeField] private GameObject deathCanvas;
        private PlayerUpgrades upgrades;
        protected override void Awake()
        {
            base.Awake();
            upgrades = GetComponent<PlayerUpgrades>();
            if (deathCanvas != null) deathCanvas.SetActive(false);
        }
        protected override void OnDeath()
        {
            foreach (var movement in GetComponentsInChildren<RobotMovement>()) movement.enabled = false;
            foreach (var look in GetComponentsInChildren<MousePointerLook>()) look.enabled = false;
            foreach (var shot in GetComponentsInChildren<LaserShot>())
            { shot.IsCanFire = false; shot.enabled = false; }
            foreach (var emitter in GetComponentsInChildren<WeaponFireEmitter>()) emitter.CanFire = false;
            foreach (var laser in GetComponentsInChildren<LaserBeam>())
            {
                laser.enabled = false;
                if (laser.TryGetComponent<LineRenderer>(out var line)) line.enabled = false;
            }
            GetComponent<PlayerDeathIK>().Collapse();
            if (deathCanvas != null) deathCanvas.SetActive(true);
        }
        protected override int ModifyIncomingDamage(int damage)
        {
            float armor = upgrades != null ? upgrades.Bonus(UserInterface.Selection.UpgradeType.Armor) : 0;
            return Mathf.Max(1, Mathf.CeilToInt(damage * (1 - Mathf.Clamp(armor, 0, 75) / 100f)));
        }
    }
}
