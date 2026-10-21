using TMPro;
using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies;

namespace WorkFolder.SUH._Scripts.UserInterface
{
    [DisallowMultipleComponent]
    public sealed class WaveHUD : MonoBehaviour
    {
        [SerializeField] private WaveManager waves;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text remainingEnemiesText;
        private void OnEnable()
        {
            if (waves == null) return;
            waves.ProgressChanged += Refresh;
            Refresh(waves.CurrentWave, waves.RemainingEnemies);
        }
        private void OnDisable()
        {
            if (waves != null) waves.ProgressChanged -= Refresh;
        }
        private void Refresh(int wave, int remaining)
        {
            if (waveText != null) waveText.text = $"{Mathf.Max(1, wave)} 웨이브";
            if (remainingEnemiesText != null) remainingEnemiesText.text = $"남은 적 {remaining} 명";
        }
    }
}
