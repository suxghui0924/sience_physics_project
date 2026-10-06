using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    public enum WeaponArchetype { Assault, Sniper }

    [CreateAssetMenu(fileName = "WeaponFireProfile", menuName = "Project OVERLOOK/Weapon Fire Profile")]
    public sealed class WeaponFireProfile : ScriptableObject
    {
        [Header("Fire")]
        [SerializeField] private WeaponArchetype archetype = WeaponArchetype.Assault;
        [SerializeField, Min(0.01f)] private float shotsPerSecond = 8f;
        [SerializeField] private bool automatic = true;

        [Header("Emission Pulse")]
        [SerializeField, Min(0f)] private float baseEmissionIntensity = 8f;
        [SerializeField, Min(0f)] private float peakEmissionIntensity = 10f;
        [SerializeField, Min(0f)] private float emissionAttackDuration = 0.025f;
        [SerializeField, Min(0f)] private float emissionReleaseDuration = 0.1f;

        public WeaponArchetype Archetype => archetype;
        public bool Automatic => automatic;
        public float FireInterval => 1f / Mathf.Max(0.01f, shotsPerSecond);
        public float BaseEmissionIntensity => baseEmissionIntensity;
        public float PeakEmissionIntensity => peakEmissionIntensity;
        public float EmissionAttackDuration => emissionAttackDuration;
        public float EmissionReleaseDuration => emissionReleaseDuration;
    }
}
