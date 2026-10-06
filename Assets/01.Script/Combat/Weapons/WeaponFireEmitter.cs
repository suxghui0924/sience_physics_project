using System;
using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    public sealed class WeaponFireEmitter : MonoBehaviour
    {
        [SerializeField] private WeaponFireProfile profile;
        [SerializeField] private WeaponFireFeedback[] feedbacks;

        private float nextFireTime;

        public WeaponFireProfile Profile => profile;
        public bool CanFire { get; set; } = true;
        public event Action<WeaponFireProfile> Fired;

        public bool TryFire()
        {
            if (!CanFire || profile == null || Time.time < nextFireTime)
                return false;

            nextFireTime = Time.time + profile.FireInterval;
            if (feedbacks != null)
                for (int i = 0; i < feedbacks.Length; i++)
                    if (feedbacks[i] != null)
                        feedbacks[i].Play(profile);

            Fired?.Invoke(profile);
            return true;
        }

        public void SetProfile(WeaponFireProfile newProfile)
        {
            profile = newProfile;
            nextFireTime = 0f;
        }
    }
}
