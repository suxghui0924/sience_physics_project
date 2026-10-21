using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.UserInterface
{
    public sealed class CombatHUD : MonoBehaviour
    {
        [SerializeField] private CoreHealth core;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private LaserEnergy energy;
        [SerializeField] private Image coreFill;
        [SerializeField] private Image laserFill;
        [SerializeField] private TMP_Text rechargePrompt;
        [SerializeField] private GameObject rechargePanel;
        private void OnEnable()
        {
            if (core != null) { core.HealthChanged += UpdateCore; core.Died += OnCoreDied; }
            if (energy != null) energy.EnergyChanged += UpdateEnergy;
            RefreshGauges();
        }
        private void Start()
        { RefreshGauges(); }
        private void RefreshGauges()
        {
            if (core != null) UpdateCore(core.CurrentHp, core.MaxHp);
            if (energy != null) UpdateEnergy(energy.CurrentEnergy, energy.MaxEnergy);
        }
        private void OnDisable()
        {
            if (core != null) { core.HealthChanged -= UpdateCore; core.Died -= OnCoreDied; }
            if (energy != null) energy.EnergyChanged -= UpdateEnergy;
        }
        private void UpdateCore(int current, int maximum)
        { if (coreFill != null) coreFill.fillAmount = maximum > 0 ? (float)current / maximum : 0; }
        private void UpdateEnergy(int current, int maximum)
        { if (laserFill != null) laserFill.fillAmount = maximum > 0 ? (float)current / maximum : 0; }
        private void Update()
        {
            if (rechargePrompt == null || energy == null) return;
            bool show = player != null && !player.IsDead && energy.IsInRechargeRange();
            if (rechargePanel != null) rechargePanel.SetActive(show);
            else rechargePrompt.gameObject.SetActive(show);
            if (show)
            {
                float remaining = energy.RechargeCooldownRemaining;
                rechargePrompt.text = remaining > 0f
                    ? $"충전 대기 {remaining:0.0}초"
                    : energy.CurrentEnergy < energy.MaxEnergy ? "[E] 광선 게이지 충전" : "광선 게이지 충전 완료";
            }
        }
        private void OnCoreDied()
        {
            if (player != null && !player.IsDead) player.TakeDamage(player.CurrentHp);
        }
    }
}
