using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface;
using WorkFolder.SUH._Scripts.UserInterface.Died;
using WorkFolder.SUH._Scripts.UserInterface.Selection;
using WorkFolder.SUH._Scripts.UserInterface.Story;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class GameplayValidation
    {
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        private const string Key = "SUH.GameplayValidation";
        [Serializable] private class Backup { public SceneSetup[] scenes; }
        private static IEnumerator routine;
        private static double deadline;
        static GameplayValidation() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += Restore; }
        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || File.Exists(Folder + "gameplay-setup.request")) return;
            if (!EditorApplication.isPlaying && !Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "gameplay-test.request"))
            { File.Delete(Folder + "gameplay-test.request"); Run(); return; }
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false)) return;
            try
            {
                if (routine == null) { routine = Validate(); deadline = EditorApplication.timeSinceStartup + 90; }
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Gameplay validation timed out.");
                if (routine.MoveNext()) return;
                File.WriteAllText(Folder + "gameplay-test-result.txt", "PASS: real Play Mode intro/pause/typewriter/arrow/Cinemachine; 21 editable SOs and 100%/50% repeat effects; kill XP, overflow and queued level choices; four distinct offers; player/target/EXP gauges; portal Z=170 and blocked-exit spawn retry; enemy collision isolation; actual restart and TitleScene navigation with time scale reset.\nScreenshots: gameplay-story.png, gameplay-selection.png, gameplay-combat.png.\n");
            }
            catch (Exception e) { File.WriteAllText(Folder + "gameplay-test-result.txt", "FAIL: " + e); Debug.LogException(e); }
            SessionState.SetBool(Key, false); routine = null; EditorApplication.ExitPlaymode();
        }
        [MenuItem("SUH/Validate Gameplay Progression (Play Mode)")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            if (EditorApplication.isPlaying || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { File.WriteAllText(Folder + "gameplay-test-result.txt", "BLOCKED: save edited scenes first."); return; }
            SessionState.SetString(Key + ".scenes", JsonUtility.ToJson(new Backup { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            EditorSceneManager.OpenScene("Assets/09.Scenes/MainScene.unity");
            SessionState.SetBool(Key, true); EditorApplication.isPaused = false; EditorApplication.EnterPlaymode();
        }
        private static void Restore(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string json = SessionState.GetString(Key + ".scenes", ""); if (string.IsNullOrEmpty(json)) return;
            SessionState.EraseString(Key + ".scenes"); SessionState.SetBool(Key, false); routine = null;
            EditorSceneManager.RestoreSceneManagerSetup(JsonUtility.FromJson<Backup>(json).scenes);
        }
        private static IEnumerator Validate()
        {
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            yield return null;
            var story = UnityEngine.Object.FindFirstObjectByType<StoryCanvas>();
            Check(story != null && story.IsRunning && GameplayPause.IsPaused && Time.timeScale == 0, "Intro opens and pauses gameplay");
            var waves = UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            Check(waves.CurrentWave == 0, "No enemies before introduction finishes");
            var arrow = Get<RectTransform>(story, "arrow"); Vector2 arrowBefore = arrow.anchoredPosition;
            var camera = Camera.main; Vector3 cameraBefore = camera.transform.position;
            var dialog = Get<TMP_Text>(story, "dialogText");
            var lanes = story.GetComponentsInChildren<LaneScroll>(); Check(lanes.Length == 2, "Story has two scrolling lanes");
            var stripe = Get<RectTransform>(lanes[0], "stripe"); Vector2 stripeBefore = stripe.anchoredPosition;
            float until = Time.unscaledTime + 1.1f;
            float arrowTravel = 0;
            while (Time.unscaledTime < until)
            {
                arrowTravel = Mathf.Max(arrowTravel, Vector2.Distance(arrowBefore, arrow.anchoredPosition));
                yield return null;
            }
            Check(dialog.maxVisibleCharacters > 0 && dialog.maxVisibleCharacters <= dialog.textInfo.characterCount, "Unscaled typewriter");
            Check(arrowTravel > 0.01f, "Arrow ping-pong at time scale zero");
            Check(Vector2.Distance(stripeBefore, stripe.anchoredPosition) > 0.01f, "Lane moves during pause");
            Check(Vector3.Distance(cameraBefore, camera.transform.position) > 0.1f, "Cinemachine frames turret during pause");
            story.Advance(); yield return null;
            ScreenCapture.CaptureScreenshot(Folder + "gameplay-story.png"); yield return null; yield return null;
            story.Skip(); yield return null;
            if (story.AwaitingAnswer)
            {
                Check(GameplayPause.IsPaused && waves.CurrentWave == 0, "Skip preserves required learning checkpoint");
                var introduction = Get<DialogStory>(story, "story");
                Check(story.Answer(introduction.lines[story.LineIndex].quiz.correctAnswer), "Introduction quiz accepts correct answer");
                yield return null;
                story.Advance(); yield return null;
            }
            Check(!GameplayPause.IsPaused && Time.timeScale == 1 && waves.CurrentWave == 1, "Intro releases gameplay and starts wave");
            waves.enabled = false;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            var progression = player.GetComponent<PlayerProgression>();
            var stats = player.GetComponent<PlayerUpgrades>();
            var weapon = player.GetComponentInChildren<PlayerWeaponDamage>();
            var hud = UnityEngine.Object.FindFirstObjectByType<PlayerCombatHUD>();
            var selection = UnityEngine.Object.FindFirstObjectByType<SelectionCanvas>();
            var hpFill = Get<Image>(hud, "healthFill"); var targetFill = Get<Image>(hud, "targetFill"); var xpFill = Get<Image>(hud, "experienceFill");
            Check(hpFill.fillAmount == 1 && targetFill.fillAmount == 0 && xpFill.fillAmount == 0, "Initial gauges");
            player.TakeDamage(20); Check(Mathf.Approximately(hpFill.fillAmount, (float)player.CurrentHp / player.MaxHp), "Player HP gauge follows damage");

            Due(waves);
            var enemy = Alive().Single(); enemy.enabled = false;
            Check(Mathf.Abs(enemy.transform.position.z - 170) < 0.01f, "Visible portal spawn centre fixed at Z 170");
            int pending = waves.PendingSpawns; Due(waves);
            Check(waves.PendingSpawns == pending && Alive().Length == 1, "Occupied portal delays next spawn without decrement");
            int enemyLayer = LayerMask.NameToLayer("Enemy"); Check(enemy.gameObject.layer == enemyLayer && Physics.GetIgnoreLayerCollision(enemyLayer, enemyLayer), "Enemies cannot launch one another by collision");
            weapon.SetTarget(enemy.GetComponent<EnemyHealth>());
            enemy.GetComponent<EnemyHealth>().TakeDamage(25, player.gameObject);
            Check(targetFill.fillAmount > 0 && targetFill.fillAmount < 1, "Damaged target HP shown");
            enemy.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue, player.gameObject);
            Check(targetFill.fillAmount == 0 && progression.Experience == 20 && progression.Level == 1, "Kill zeros target and grants XP");
            enemy.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue, player.gameObject);
            Check(progression.Experience == 20, "No duplicate XP on repeated death");
            weapon.SetTarget(null); Check(targetFill.fillAmount == 0, "No target remains zero");
            for (int i = 0; i < 2; i++)
            {
                Due(waves); var victim = Alive().Single(); victim.enabled = false;
                victim.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue, player.gameObject);
            }
            yield return null;
            Check(progression.Level == 2 && progression.Experience == 0 && selection.IsOpen && Time.timeScale == 0, "Three kills open level two choice and reset XP fill");
            Check(selection.Offered.Count == 4 && selection.Offered.Distinct().Count() == 4, "Four distinct skill offers");
            until = Time.unscaledTime + 1;
            while (Time.unscaledTime < until) yield return null;
            ScreenCapture.CaptureScreenshot(Folder + "gameplay-selection.png"); yield return null; yield return null;
            var chosen = selection.Offered[0]; int beforeCount = stats.Count(chosen);
            Check(selection.Choose(0) && stats.Count(chosen) == beforeCount + 1 && !selection.IsOpen && Time.timeScale == 1, "Choice applies and resumes");
            Check(!selection.Choose(0), "Closed selection cannot grant extra skill");
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>("Assets/WorkFolder/SUH/_GameModule/SO/UpgradeCatalog.asset");
            Check(catalog.upgrades.Length == Enum.GetValues(typeof(UpgradeType)).Length && catalog.upgrades.Select(u => u.UpgradeType).Distinct().Count() == catalog.upgrades.Length, "Catalog covers all distinct SO effect types");
            foreach (var skill in catalog.upgrades)
            {
                float before = stats.Bonus(skill.UpgradeType);
                float scale = stats.NextEffectScale(skill);
                Check(stats.Apply(skill) && Mathf.Approximately(stats.Bonus(skill.UpgradeType) - before, skill.Mutiply * scale), skill.Title + " first/next amount");
                before = stats.Bonus(skill.UpgradeType);
                Check(stats.Apply(skill) && Mathf.Approximately(stats.Bonus(skill.UpgradeType) - before, skill.Mutiply * 0.5f), skill.Title + " repeat is exactly half base");
            }
            Check(player.MaxHp >= 145 && player.GetComponentInChildren<LaserEnergy>().MaxEnergy >= 145, "Max HP and capacitor upgrades applied");
            Check(weapon.RollDamage() >= 32, "Laser damage upgrade affects damage output");
            int xpBefore = progression.Experience;
            progression.AddExperience(progression.RequiredExperience + progression.RequiredExperience + 30 + 7);
            Check(progression.Level == 4 && progression.Experience == xpBefore + 7 && progression.PendingChoices == 2, "XP overflow queues each earned choice");
            selection.Choose(0); Check(selection.IsOpen && progression.PendingChoices == 1, "First queued choice keeps pause");
            selection.Choose(0); Check(!selection.IsOpen && progression.PendingChoices == 0 && !GameplayPause.IsPaused, "Last queued choice resumes");
            ScreenCapture.CaptureScreenshot(Folder + "gameplay-combat.png"); yield return null; yield return null;

            // Exercise the actual death-screen routes, including fresh run state.
            var died = UnityEngine.Object.FindObjectsByType<Died>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            died.Restart();
            yield return null;
            while (UnityEngine.Object.FindFirstObjectByType<PlayerProgression>() == progression) yield return null;
            yield return null;
            var restarted = UnityEngine.Object.FindFirstObjectByType<PlayerProgression>();
            Check(SceneManager.GetActiveScene().name == "MainScene" && restarted.Level == 1 && restarted.Experience == 0, "Restart resets run progression");
            var restartedStory = UnityEngine.Object.FindFirstObjectByType<StoryCanvas>();
            Check(restartedStory != null && restartedStory.IsRunning, "Restart includes introduction");
            died = UnityEngine.Object.FindObjectsByType<Died>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            died.ReturnToLobby(); yield return null;
            while (SceneManager.GetActiveScene().name != "TitleScene") yield return null;
            Check(Time.timeScale == 1 && !GameplayPause.IsPaused, "TitleScene loaded with pause cleared");
        }
        private static SlimeEnemy[] Alive() => UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsSortMode.None).Where(e => !e.IsDead).ToArray();
        private static void Due(WaveManager waves) { Physics.SyncTransforms(); Set(waves, "nextActionTime", Time.time - 1); Invoke(waves, "Update"); }
        private static T Get<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
        private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        private static void Invoke(object obj, string name) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, null);
        private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
