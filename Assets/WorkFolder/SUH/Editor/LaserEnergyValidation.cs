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
                player.transform.position = core.transform.position;
                Physics.SyncTransforms();
                Check(energy.TryRecharge() && energy.CurrentEnergy == 100 && emitter.CanFire && fill.fillAmount == 1, "Nearby recharge restores energy, firing and HUD");
                Check(!energy.TryRecharge(), "Full gauge does not recharge again");
                Invoke(hud, "OnDisable");
                core.TakeDamage(core.CurrentHp);
                Check(!energy.CanRecharge(), "Destroyed core cannot recharge");
                Invoke(energy, "OnDisable");
                Check(!emitter.CanFire && player.GetComponentsInChildren<LaserBeam>(true).All(b => !b.enabled), "Disabling component closes firing gate and beam");
                File.WriteAllText(Folder + "energy-result.txt", "PASS: 50 real emitter shots, zero-energy shot blocked, independent HUD fill, hidden beam, far/near/full/dead-core recharge, disable gate, scene references.\n");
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
