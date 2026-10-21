using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.UserInterface;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class WaveValidation
    {
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        private const string Session = "SUH.WaveValidation";
        [Serializable] private class SceneBackup { public SceneSetup[] scenes; }
        static WaveValidation()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "waves-test.request"))
            {
                File.Delete(Folder + "waves-test.request");
                Run();
                return;
            }
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Session, false)) return;
            var intro = UnityEngine.Object.FindFirstObjectByType<WorkFolder.SUH._Scripts.UserInterface.Story.StoryCanvas>();
            if (intro != null && intro.IsRunning) intro.Skip();
            var manager = UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            if (manager == null || manager.CurrentWave == 0) return;
            SessionState.SetBool(Session, false);
            try
            {
                ValidateRuntime(manager);
                File.WriteAllText(Folder + "waves-test-result.txt",
                    "PASS (Unity Play Mode): attack advances through different sprites; repeated hits preserve Attack; " +
                    "portal position matches spawn; pending spawns included in count; early kill cannot skip wave; " +
                    "one survivor blocks advance; final death counts once; corpse cleanup does not gate progress; " +
                    "wave two grows to seven; HUD updates and resubscribes; core death stops spawning.\n");
            }
            catch (Exception e)
            {
                File.WriteAllText(Folder + "waves-test-result.txt", "FAIL: " + e);
                Debug.LogException(e);
            }
            finally { EditorApplication.ExitPlaymode(); }
        }

        [MenuItem("SUH/Validate Waves (Play Mode)")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    File.WriteAllText(Folder + "waves-test-result.txt", "BLOCKED: Save edited scenes before running Play Mode validation.");
                    return;
                }
            SessionState.SetString(Session + ".scenes", JsonUtility.ToJson(new SceneBackup { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            EditorSceneManager.OpenScene("Assets/09.Scenes/MainScene.unity", OpenSceneMode.Single);
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string json = SessionState.GetString(Session + ".scenes", "");
            if (string.IsNullOrEmpty(json)) return;
            SessionState.EraseString(Session + ".scenes");
            SessionState.SetBool(Session, false);
            EditorSceneManager.RestoreSceneManagerSetup(JsonUtility.FromJson<SceneBackup>(json).scenes);
        }

        private static void ValidateRuntime(WaveManager manager)
        {
            manager.enabled = false; // Advance timers explicitly, independent of editor frame rate.
            Check(manager.CurrentWave == 1 && manager.RemainingEnemies == 5, "Wave one starts with five including queued enemies");
            var hud = UnityEngine.Object.FindFirstObjectByType<WaveHUD>();
            var waveText = Get<TMP_Text>(hud, "waveText");
            var remainingText = Get<TMP_Text>(hud, "remainingEnemiesText");
            Check(waveText.text == "1 웨이브" && remainingText.text == "남은 적 5 명", "Initial HUD");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/WorkFolder/SUH/_Animations/SlimeMonster/SlimeAttack.anim");
            Check(!clip.isLooping && !AnimationUtility.GetAnimationEvents(clip).Any(e => e.functionName == "PlayAttack"), "Attack does not loop or call itself");

            SpawnNow(manager);
            var first = Alive().Single();
            first.enabled = false;
            var portal = manager.GetComponentsInChildren<Transform>().Single(t => t.name == "PortalVFX(Clone)");
            Check(Vector3.Distance(first.transform.position, portal.TransformPoint(Get<Vector3>(manager, "enemySpawnOffset"))) < 0.01f, "Enemy emerges at visible portal centre");
            var animation = first.GetComponentInChildren<SlimeSpriteAnimation>();
            var animator = animation.GetComponent<Animator>();
            var renderer = animation.GetComponent<SpriteRenderer>();
            animation.PlayHit();
            animation.PlayAttack();
            animator.Update(0);
            var sprite = renderer.sprite;
            animator.Update(0.3f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") && renderer.sprite != sprite, "Attack reaches a later sprite");
            animation.PlayHit(); animation.PlayHit();
            animator.Update(0.1f);
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"), "Repeated damage cannot hide attack");

            first.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue);
            Check(manager.RemainingEnemies == 4 && manager.PendingSpawns == 4, "Early kill retains unspawned count");
            Set(manager, "nextActionTime", Time.time + 100f);
            Invoke(manager, "Update");
            Check(manager.CurrentWave == 1, "No live enemies while pending cannot clear wave");
            for (int i = 0; i < 4; i++) SpawnNow(manager);
            Check(manager.RemainingEnemies == 4 && manager.PendingSpawns == 0, "Spawning leaves remaining total unchanged");
            var enemies = Alive();
            foreach (var enemy in enemies) enemy.enabled = false;
            foreach (var enemy in enemies.Take(3)) enemy.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue);
            SpawnNow(manager);
            Check(manager.CurrentWave == 1 && manager.RemainingEnemies == 1, "A survivor blocks advance even after timer expires");
            var last = enemies.Last().GetComponent<EnemyHealth>();
            last.TakeDamage(int.MaxValue); last.TakeDamage(int.MaxValue);
            Check(manager.RemainingEnemies == 0 && remainingText.text == "남은 적 0 명", "Final kill counted exactly once before corpse destruction");
            Invoke(manager, "Update");
            Check(manager.CurrentWave == 1, "Intermission keeps completed wave number");
            SpawnNow(manager);
            Check(manager.CurrentWave == 2 && manager.RemainingEnemies == 7, "Only full clear starts larger wave two");
            Check(waveText.text == "2 웨이브" && remainingText.text == "남은 적 7 명", "Next wave HUD");
            hud.enabled = false; hud.enabled = true;
            Check(remainingText.text == "남은 적 7 명", "HUD resynchronizes after reenable");
            var core = Get<CoreHealth>(manager, "core");
            core.TakeDamage(int.MaxValue);
            SpawnNow(manager);
            Check(manager.PendingSpawns == 7 && !portal.gameObject.activeSelf, "Game over stops portal spawning");
        }

        private static SlimeEnemy[] Alive() => UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsSortMode.None).Where(s => !s.IsDead).ToArray();
        private static void SpawnNow(WaveManager manager)
        {
            if (manager.PendingSpawns > 0)
                foreach (var enemy in Alive()) enemy.transform.position += Vector3.right * 20;
            Physics.SyncTransforms();
            Set(manager, "nextActionTime", Time.time - 1); Invoke(manager, "Update");
        }
        private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Invoke(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
