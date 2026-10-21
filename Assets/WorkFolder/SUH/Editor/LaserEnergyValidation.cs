using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ProjectOverlook.Combat.Weapons;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.UserInterface;
using WorkFolder.SUH._Scripts.UserInterface.Selection;

namespace WorkFolder.SUH.Editor
{
    public static class LaserEnergyValidation
    {
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        [InitializeOnLoadMethod]
        private static void RequestedCheck()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Folder + "energy.request")) return;
                File.Delete(Folder + "energy.request");
                Validate();
            };
        }
        [MenuItem("SUH/Validate Laser Energy")]
        public static void Validate()
        {
            Directory.CreateDirectory(Folder);
            var scene = EditorSceneManager.OpenPreviewScene("Assets/09.Scenes/MainScene.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var energy = roots.SelectMany(r => r.GetComponentsInChildren<LaserEnergy>(true)).Single();
                var player = energy.GetComponentInParent<PlayerHealth>();
                var core = (CoreHealth)new SerializedObject(energy).FindProperty("core").objectReferenceValue;
                var hud = roots.SelectMany(r => r.GetComponentsInChildren<CombatHUD>(true)).Single();
                Check(core != null && player != null, "Serialized player/core references");
                Invoke(player, "Awake"); Invoke(core, "Awake"); Invoke(energy, "Awake");
                var emitter = energy.GetComponent<WeaponFireEmitter>();
                // Isolate shot accounting from audiovisual feedback in the preview scene.
                var data = new SerializedObject(emitter);
                data.FindProperty("feedbacks").arraySize = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                Invoke(energy, "OnEnable"); Invoke(energy, "Start");
                Invoke(hud, "OnEnable"); Invoke(hud, "Start");
                Check(!energy.TryRecharge() && energy.RechargeCooldownRemaining == 0, "Full energy does not start cooldown");
                var fill = (Image)new SerializedObject(hud).FindProperty("laserFill").objectReferenceValue;
                int hp = core.CurrentHp;
                for (int i = 0; i < 50; i++)
                {
                    typeof(WeaponFireEmitter).GetField("nextFireTime", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(emitter, -1f);
                    Check(emitter.TryFire(), "Charged shot " + i);
                }
                Check(energy.CurrentEnergy == 0 && !energy.CanShoot && !emitter.TryFire(), "Shot 51 rejected at zero energy");
                Check(fill.fillAmount == 0 && core.CurrentHp == hp, "Energy UI drains independently of core HP");
                Check(player.GetComponentsInChildren<LaserBeam>(true).All(b => !b.enabled && !b.GetComponent<LineRenderer>().enabled), "Empty beam hidden");
                player.transform.position = core.transform.position + Vector3.right * 10000;
                Physics.SyncTransforms();
                Check(!energy.TryRecharge(), "Out-of-range recharge rejected");
                Check(energy.RechargeCooldownRemaining == 0, "Failed distant recharge does not start cooldown");
                player.transform.position = core.transform.position;
                Physics.SyncTransforms();
                Check(energy.TryRecharge() && energy.CurrentEnergy == 100 && emitter.CanFire && fill.fillAmount == 1, "Nearby recharge restores energy, firing and HUD");
                Check(!energy.TryRecharge(), "Full gauge does not recharge again");
                float initialCooldown = energy.RechargeCooldown;
                Check(Mathf.Abs(energy.RechargeCooldownRemaining - initialCooldown) < 0.1f, "Successful recharge starts cooldown");
                var lastRecharge = typeof(LaserEnergy).GetField("lastRechargeTime", BindingFlags.NonPublic | BindingFlags.Instance);
                float successfulTime = (float)lastRecharge.GetValue(energy);
                typeof(WeaponFireEmitter).GetField("nextFireTime", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(emitter, -1f);
                Check(emitter.TryFire() && energy.CurrentEnergy < energy.MaxEnergy, "Firing remains available during recharge cooldown");
                Check(!energy.CanRecharge() && !energy.TryRecharge() && (float)lastRecharge.GetValue(energy) == successfulTime, "Repeated recharge rejected without extending cooldown");
                var stats = player.GetComponent<PlayerUpgrades>();
                Invoke(stats, "Awake");
                var skill = AssetDatabase.LoadAssetAtPath<UpgradeSO>("Assets/WorkFolder/SUH/_GameModule/SO/Upgrades/RechargeCooldown.asset");
                Check(skill != null && skill.UpgradeType == UpgradeType.RechargeCooldown, "Cooldown SO is available");
                Check(stats.Apply(skill) && Mathf.Approximately(energy.RechargeCooldown, Mathf.Max(1f, initialCooldown - skill.Mutiply)), "First upgrade reduces cooldown by full seconds");
                Check(stats.Apply(skill) && Mathf.Approximately(energy.RechargeCooldown, Mathf.Max(1f, initialCooldown - skill.Mutiply * 1.5f)), "Duplicate cooldown effect is halved");
                Check(energy.RechargeCooldownRemaining <= energy.RechargeCooldown, "Upgrade also shortens the running cooldown");
                lastRecharge.SetValue(energy, Time.time - energy.RechargeCooldown - 0.01f);
                GameplayPause.Acquire(energy);
                try { Check(!energy.TryRecharge(), "Paused gameplay cannot recharge even after cooldown"); }
                finally { GameplayPause.Release(energy); }
                Check(energy.TryRecharge() && energy.CurrentEnergy == energy.MaxEnergy, "Recharge resumes after expiry");
                for (int i = 0; i < 30; i++) stats.Apply(skill);
                Check(energy.RechargeCooldown >= 1f, "Stacked upgrades preserve minimum cooldown");
                var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>("Assets/WorkFolder/SUH/_GameModule/SO/UpgradeCatalog.asset");
                Check(catalog.upgrades.Contains(skill), "Cooldown upgrade participates in selection");
                Invoke(hud, "OnDisable");
                core.TakeDamage(core.CurrentHp);
                Check(!energy.IsInRechargeRange(), "Destroyed core is not a recharge source");
                Invoke(energy, "OnDisable");
                Check(!emitter.CanFire && player.GetComponentsInChildren<LaserBeam>(true).All(b => !b.enabled), "Disabling component closes firing gate and beam");
                File.WriteAllText(Folder + "energy-result.txt", "PASS: 50 emitter shots, empty gate/HUD/beam, range/full/dead-core checks, successful-only recharge cooldown, firing during cooldown, rejected retry, expiry, pause gate, full/half upgrade stacking, minimum cooldown and catalog registration.\n");
            }
            catch (Exception e) { File.WriteAllText(Folder + "energy-result.txt", "FAIL: " + e); Debug.LogException(e); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private static void Invoke(object target, string name)
        { target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null); }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
