using DG.Tweening;
using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    public sealed class EmissionPulseFeedback : WeaponFireFeedback
    {
        [SerializeField] private Renderer[] targetRenderers;
        [SerializeField] private string emissionColorProperty = "_EmissionColor";
        [SerializeField] private Ease attackEase = Ease.OutQuad;
        [SerializeField] private Ease releaseEase = Ease.OutSine;

        private MaterialPropertyBlock[] propertyBlocks;
        private Color[] sourceEmissionColors;
        private Sequence pulseSequence;
        private int emissionColorId;

        private void Awake()
        {
            emissionColorId = Shader.PropertyToID(
                string.IsNullOrWhiteSpace(emissionColorProperty) ? "_EmissionColor" : emissionColorProperty);
            int count = targetRenderers?.Length ?? 0;
            propertyBlocks = new MaterialPropertyBlock[count];
            sourceEmissionColors = new Color[count];

            for (int i = 0; i < count; i++)
            {
                propertyBlocks[i] = new MaterialPropertyBlock();
                Renderer target = targetRenderers[i];
                if (target == null) continue;
                Material material = target.sharedMaterial;
                sourceEmissionColors[i] = material != null && material.HasProperty(emissionColorId)
                    ? material.GetColor(emissionColorId)
                    : Color.black;
            }
        }

        public override void Play(WeaponFireProfile profile)
        {
            if (profile == null) return;

            pulseSequence?.Kill();
            float intensity = profile.BaseEmissionIntensity;
            ApplyIntensity(intensity, profile.BaseEmissionIntensity);
            pulseSequence = DOTween.Sequence()
                .Append(DOTween.To(() => intensity, value =>
                {
                    intensity = value;
                    ApplyIntensity(value, profile.BaseEmissionIntensity);
                }, profile.PeakEmissionIntensity, profile.EmissionAttackDuration).SetEase(attackEase))
                .Append(DOTween.To(() => intensity, value =>
                {
                    intensity = value;
                    ApplyIntensity(value, profile.BaseEmissionIntensity);
                }, profile.BaseEmissionIntensity, profile.EmissionReleaseDuration).SetEase(releaseEase))
                .SetTarget(this);
        }

        private void ApplyIntensity(float intensity, float baseIntensity)
        {
            float multiplier = Mathf.Pow(2f, intensity - baseIntensity);
            for (int i = 0; i < sourceEmissionColors.Length; i++)
            {
                Renderer target = targetRenderers[i];
                if (target == null) continue;
                Color source = sourceEmissionColors[i];
                Color emission = new Color(
                    source.r * multiplier,
                    source.g * multiplier,
                    source.b * multiplier,
                    source.a);
                target.GetPropertyBlock(propertyBlocks[i]);
                propertyBlocks[i].SetColor(emissionColorId, emission);
                target.SetPropertyBlock(propertyBlocks[i]);
            }
        }

        private void OnDisable()
        {
            pulseSequence?.Kill();
            if (targetRenderers == null || propertyBlocks == null) return;
            for (int i = 0; i < sourceEmissionColors.Length; i++)
            {
                Renderer target = targetRenderers[i];
                if (target == null) continue;
                target.GetPropertyBlock(propertyBlocks[i]);
                propertyBlocks[i].SetColor(emissionColorId, sourceEmissionColors[i]);
                target.SetPropertyBlock(propertyBlocks[i]);
            }
        }
    }
}
