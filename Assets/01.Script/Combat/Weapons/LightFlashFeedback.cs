using DG.Tweening;
using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    [RequireComponent(typeof(Light))]
    public sealed class LightFlashFeedback : WeaponFireFeedback
    {
        [SerializeField] private Light targetLight;
        [SerializeField, Min(0f)] private float peakIntensity;

        private Tween flashTween;
        private float resolvedPeakIntensity;

        private void Awake()
        {
            if (targetLight == null)
                targetLight = GetComponent<Light>();

            resolvedPeakIntensity = peakIntensity > 0f
                ? peakIntensity
                : targetLight.intensity;
            targetLight.intensity = 0f;
            targetLight.enabled = false;
        }

        public override void Play(WeaponFireProfile profile)
        {
            if (targetLight == null || profile == null)
                return;

            flashTween?.Kill();
            targetLight.enabled = true;
            targetLight.intensity = 0f;

            flashTween = DOTween.Sequence()
                .Append(targetLight.DOIntensity(
                    resolvedPeakIntensity, profile.EmissionAttackDuration))
                .Append(targetLight.DOIntensity(
                    0f, profile.EmissionReleaseDuration))
                .OnComplete(() => targetLight.enabled = false)
                .SetTarget(this);
        }

        private void OnDisable()
        {
            flashTween?.Kill();
            if (targetLight == null) return;
            targetLight.intensity = 0f;
            targetLight.enabled = false;
        }
    }
}
