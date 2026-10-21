using System.Collections.Generic;
using UnityEngine;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.UserInterface.Selection;

namespace WorkFolder.SUH._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerUpgrades : MonoBehaviour
    {
        private readonly Dictionary<UpgradeSO, int> acquired = new Dictionary<UpgradeSO, int>();
        private readonly Dictionary<UpgradeType, float> bonuses = new Dictionary<UpgradeType, float>();
        private PlayerHealth health;
        private LaserEnergy energy;
        private float healRemainder;
        private void Awake() { health = GetComponent<PlayerHealth>(); energy = GetComponentInChildren<LaserEnergy>(true); }
        public float Bonus(UpgradeType type) => bonuses.TryGetValue(type, out float value) ? value : 0;
        public float Multiplier(UpgradeType type) => 1 + Bonus(type) / 100f;
        public int Count(UpgradeSO skill) => skill != null && acquired.TryGetValue(skill, out int count) ? count : 0;
        public float NextEffectScale(UpgradeSO skill) => Count(skill) == 0 ? 1f : 0.5f;
        public bool Apply(UpgradeSO skill)
        {
            if (skill == null || health == null || health.IsDead) return false;
            float amount = skill.Mutiply * NextEffectScale(skill);
            float before = Bonus(skill.UpgradeType);
            bonuses[skill.UpgradeType] = before + amount;
            acquired[skill] = Count(skill) + 1;
            int whole = Mathf.FloorToInt(before + amount) - Mathf.FloorToInt(before);
            switch (skill.UpgradeType)
            {
                case UpgradeType.MaxHealth: health.IncreaseMaxHealth(whole); break;
                case UpgradeType.Heal: health.Heal(whole); break;
                case UpgradeType.EnergyCapacity: if (energy != null) energy.IncreaseCapacity(whole); break;
                case UpgradeType.CoreRepair:
                    var core = FindFirstObjectByType<CoreHealth>();
                    if (core != null) core.Heal(whole);
                    break;
            }
            return true;
        }
        public void HealFraction(float amount)
        {
            if (health == null || health.IsDead || amount <= 0) return;
            healRemainder += amount;
            int whole = Mathf.FloorToInt(healRemainder);
            if (whole > 0) { healRemainder -= whole; health.Heal(whole); }
        }
        private void Update()
        {
            if (!GameplayPause.IsPaused) HealFraction(Bonus(UpgradeType.Regeneration) * Time.deltaTime);
        }
    }
}
