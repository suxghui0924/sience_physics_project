using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.UserInterface
{
    public sealed class PlayerCombatHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerWeaponDamage weapon;
        [SerializeField] private PlayerProgression progression;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image targetFill;
        [SerializeField] private Image experienceFill;
        [SerializeField] private TMP_Text levelText;
        private EnemyHealth target;
        private void OnEnable()
        {
            player.HealthChanged += RefreshHealth;
            weapon.TargetChanged += SetTarget;
            progression.Changed += RefreshExperience;
            RefreshHealth(player.CurrentHp, player.MaxHp);
            RefreshExperience();
            SetTarget(weapon.Target);
        }
        private void Start() { RefreshHealth(player.CurrentHp, player.MaxHp); }
        private void OnDisable()
        {
            if (player != null) player.HealthChanged -= RefreshHealth;
            if (weapon != null) weapon.TargetChanged -= SetTarget;
            if (progression != null) progression.Changed -= RefreshExperience;
            SetTarget(null);
        }
        private void RefreshHealth(int hp, int max) { if (healthFill != null) healthFill.fillAmount = max > 0 ? (float)hp / max : 0; }
        private void RefreshTarget(int hp, int max) { if (targetFill != null) targetFill.fillAmount = max > 0 ? Mathf.Clamp01((float)hp / max) : 0; }
        private void SetTarget(EnemyHealth next)
        {
            if (target != null) target.HealthChanged -= RefreshTarget;
            target = next;
            if (target != null) target.HealthChanged += RefreshTarget;
            RefreshTarget(target != null && target.isActiveAndEnabled ? target.CurrentHp : 0, target != null ? target.MaxHp : 1);
        }
        private void Update()
        {
            if (target == null || !target.isActiveAndEnabled || target.IsDead) RefreshTarget(0, 1);
        }
        private void RefreshExperience()
        {
            if (experienceFill != null) experienceFill.fillAmount = (float)progression.Experience / progression.RequiredExperience;
            if (levelText != null) levelText.text = $"Lv. {progression.Level}   {progression.Experience} / {progression.RequiredExperience}";
        }
    }
}
