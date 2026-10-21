using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ProjectOverlook.Combat.Weapons;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH._Scripts.Player
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent, RequireComponent(typeof(WeaponFireEmitter))]
    public sealed class LaserEnergy : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxEnergy = 100;
        [SerializeField, Min(1)] private int costPerShot = 2;
        [SerializeField] private int currentEnergy;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private CoreHealth core;
        [SerializeField, Min(0)] private float rechargeDistance = 3f;
        [SerializeField, Min(1)] private float rechargeCooldown = 5f;
        private float lastRechargeTime = float.NegativeInfinity;
        private WeaponFireEmitter emitter;
        private PlayerUpgrades upgrades;
        private float storedEnergy;
        private float ShotCost => costPerShot / (upgrades != null ? upgrades.Multiplier(UserInterface.Selection.UpgradeType.EnergyEfficiency) : 1);
        private LaserBeam[] beams;
        private LineRenderer[] lines;
        public int CurrentEnergy => currentEnergy;
        public int MaxEnergy => maxEnergy;
        public float RechargeCooldown => Mathf.Max(1f, rechargeCooldown - (upgrades != null ? upgrades.Bonus(UserInterface.Selection.UpgradeType.RechargeCooldown) : 0f));
        // Scaled game time freezes the cooldown during story and upgrade selection.
        public float RechargeCooldownRemaining => Mathf.Max(0f, RechargeCooldown - (Time.time - lastRechargeTime));
        public bool CanShoot => !GameplayPause.IsPaused && isActiveAndEnabled && player != null && player.isActiveAndEnabled && !player.IsDead && storedEnergy >= ShotCost;
        public event Action<int, int> EnergyChanged;

        private void Awake()
        {
            maxEnergy = Mathf.Max(1, maxEnergy);
            costPerShot = Mathf.Clamp(costPerShot, 1, maxEnergy);
            currentEnergy = maxEnergy;
            storedEnergy = maxEnergy;
            upgrades = GetComponentInParent<PlayerUpgrades>();
            emitter = GetComponent<WeaponFireEmitter>();
            if (player == null) player = GetComponentInParent<PlayerHealth>();
            if (core == null) core = FindFirstObjectByType<CoreHealth>();
            beams = player != null ? player.GetComponentsInChildren<LaserBeam>(true) : Array.Empty<LaserBeam>();
            lines = new LineRenderer[beams.Length];
            for (int i = 0; i < beams.Length; i++) lines[i] = beams[i].GetComponent<LineRenderer>();
        }
        private void OnEnable() { emitter.Fired += OnFired; }
        private void OnDisable()
        {
            if (emitter != null) { emitter.Fired -= OnFired; emitter.CanFire = false; }
            SetBeamVisible(false);
        }
        private void Start() { ApplyFireGate(); }
        private void Update()
        {
            if (!GameplayPause.IsPaused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) TryRecharge();
            ApplyFireGate();
        }
        private void OnFired(WeaponFireProfile profile)
        {
            storedEnergy = Mathf.Max(0, storedEnergy - ShotCost);
            currentEnergy = Mathf.CeilToInt(storedEnergy);
            ApplyFireGate();
            EnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }
        public bool CanRecharge()
        {
            return !GameplayPause.IsPaused && storedEnergy < maxEnergy && RechargeCooldownRemaining <= 0f && IsInRechargeRange();
        }
        public bool IsInRechargeRange()
        {
            if (!isActiveAndEnabled || player == null || !player.isActiveAndEnabled || player.IsDead || core == null || core.IsDead || !core.isActiveAndEnabled) return false;
            var coreCollider = core.GetComponent<Collider>();
            var playerCollider = player.GetComponent<Collider>();
            Vector3 point = coreCollider != null ? coreCollider.ClosestPoint(player.transform.position) : core.transform.position;
            Vector3 playerPoint = playerCollider != null ? playerCollider.ClosestPoint(point) : player.transform.position;
            return Vector3.Distance(playerPoint, point) <= rechargeDistance + (upgrades != null ? upgrades.Bonus(UserInterface.Selection.UpgradeType.RechargeRange) : 0);
        }
        public bool TryRecharge()
        {
            if (!CanRecharge()) return false;
            currentEnergy = maxEnergy;
            storedEnergy = maxEnergy;
            lastRechargeTime = Time.time;
            ApplyFireGate();
            EnergyChanged?.Invoke(currentEnergy, maxEnergy);
            return true;
        }
        private void ApplyFireGate()
        {
            bool allowed = CanShoot;
            emitter.CanFire = allowed;
            SetBeamVisible(allowed);
        }
        private void SetBeamVisible(bool allowed)
        {
            if (beams == null) return;
            for (int i = 0; i < beams.Length; i++)
            {
                if (beams[i] != null) beams[i].enabled = allowed;
                if (lines[i] != null) lines[i].enabled = allowed;
            }
        }
        
        public void AddEnergy(int amount)
        {
            if (amount <= 0) return;

            int next = Mathf.Clamp(currentEnergy + amount, 0, maxEnergy);
            if (next == currentEnergy) return;

            currentEnergy = next;
            storedEnergy = Mathf.Min(maxEnergy, storedEnergy + amount);
            ApplyFireGate();
            EnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }
        public void IncreaseCapacity(int amount)
        {
            if (amount <= 0) return;
            maxEnergy += amount;
            storedEnergy += amount;
            currentEnergy = Mathf.CeilToInt(storedEnergy);
            ApplyFireGate();
            EnergyChanged?.Invoke(currentEnergy, maxEnergy);
        }

    }
}
