using System;
using _01.Script;
using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    public sealed class WeaponFireEmitter : MonoBehaviour
    {
        [SerializeField] private WeaponFireProfile profile;
        [SerializeField] private WeaponFireFeedback[] feedbacks;

        private float nextFireTime;
        private WorkFolder.SUH._Scripts.Player.PlayerUpgrades upgrades;
        private void Awake() { upgrades = GetComponentInParent<WorkFolder.SUH._Scripts.Player.PlayerUpgrades>(); }

        public WeaponFireProfile Profile => profile;
        public bool CanFire { get; set; } = true;
        public event Action<WeaponFireProfile> Fired;

        public bool TryFire()
        {
            if (!CanFire || profile == null || Time.time < nextFireTime || WorkFolder.SUH._Scripts.Player.GameplayPause.IsPaused)
            {
                SoundManager.Instance.PlayPowerEmpty();
                return false;
            }

            nextFireTime = Time.time + profile.FireInterval / (upgrades != null ? upgrades.Multiplier(WorkFolder.SUH._Scripts.UserInterface.Selection.UpgradeType.FireRate) : 1);
            if (feedbacks != null)
                for (int i = 0; i < feedbacks.Length; i++)
                    if (feedbacks[i] != null)
                        feedbacks[i].Play(profile);

            Fired?.Invoke(profile);
            SoundManager.Instance.StartLaser();
            return true;
        }

        public void SetProfile(WeaponFireProfile newProfile)
        {
            profile = newProfile;
            nextFireTime = 0f;
        }
    }
}
