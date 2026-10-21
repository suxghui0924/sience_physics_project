using System;
using UnityEngine;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.UserInterface.Selection;

namespace WorkFolder.SUH._Scripts.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerProgression : MonoBehaviour
    {
        [SerializeField, Min(1)] private int firstLevelExperience = 60;
        [SerializeField, Min(0)] private int experienceGrowth = 30;
        private PlayerUpgrades upgrades;
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public int RequiredExperience => firstLevelExperience + (Level - 1) * experienceGrowth;
        public int PendingChoices { get; private set; }
        public event Action Changed;
        public event Action LevelGained;
        private void Awake() { upgrades = GetComponent<PlayerUpgrades>(); }
        private void OnEnable() { EnemyHealth.Defeated += OnDefeated; }
        private void OnDisable() { EnemyHealth.Defeated -= OnDefeated; }
        private void OnDefeated(EnemyHealth enemy, GameObject attacker)
        {
            if (attacker == null || attacker.GetComponentInParent<PlayerProgression>() != this) return;
            if (upgrades != null) upgrades.HealFraction(upgrades.Bonus(UpgradeType.KillHeal));
            AddExperience(Mathf.Max(1, Mathf.RoundToInt(enemy.ExperienceReward * (upgrades != null ? upgrades.Multiplier(UpgradeType.Experience) : 1))));
        }
        public void AddExperience(int amount)
        {
            if (amount <= 0) return;
            Experience += amount;
            int levels = 0;
            while (Experience >= RequiredExperience)
            {
                Experience -= RequiredExperience;
                Level++;
                PendingChoices++;
                levels++;
            }
            Changed?.Invoke();
            if (levels > 0) LevelGained?.Invoke();
        }
        public bool ConsumeChoice()
        {
            if (PendingChoices <= 0) return false;
            PendingChoices--;
            return true;
        }
    }
}
