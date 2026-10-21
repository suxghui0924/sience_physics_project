using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.HealthSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface.Died;
using WorkFolder.SUH._Scripts.UserInterface.Selection;
using WorkFolder.SUH._Scripts.UserInterface.Story;

namespace WorkFolder.SUH.Editor
{
    [InitializeOnLoad]
    public static class StoryQuizValidation
    {
        private const string Key = "SUH.StoryQuizValidation";
        private const string Folder = "Assets/WorkFolder/SUH/.Validation~/";
        private static IEnumerator routine;
        private static double deadline;
        private static int frame = -1;
        [Serializable] private class Backup { public SceneSetup[] scenes; }
        static StoryQuizValidation()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += Restore;
        }
        [MenuItem("SUH/Validate Story Quizzes (Play Mode)")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save edited scenes before validation.");
            Directory.CreateDirectory(Folder);
            SessionState.SetString(Key + ".scenes", JsonUtility.ToJson(new Backup { scenes = EditorSceneManager.GetSceneManagerSetup() }));
            EditorSceneManager.OpenScene(StoryQuizSetup.ScenePath);
            SessionState.SetBool(Key, true);
            EditorApplication.isPaused = false;
            EditorApplication.EnterPlaymode();
        }
        public static void ApplyAndRun() { StoryQuizSetup.Apply(); Run(); }
        private static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || !Application.isPlaying || EditorApplication.isCompiling) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            try
            {
                if (routine == null) { routine = Validate(); deadline = EditorApplication.timeSinceStartup + 150; }
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Quiz validation timed out.");
                if (routine.MoveNext()) return;
                File.WriteAllText(Folder + "quiz-test-result.txt", "PASS: real MainScene Play Mode; three clickable choices; blocked advance/skip; incorrect-answer hint and retry; one-time scoring; disabled wrong choice; explanation acknowledgement; combat pause/resume; upgrade/lesson sequencing; capacity reward; three waves; ending score; restart resets learning; lobby restores time scale. UI captures: quiz-question.png, quiz-hint.png, quiz-correct.png, quiz-4x3.png, quiz-result.png.\n");
                SessionState.SetInt(Key + ".exit", 0);
            }
            catch (Exception e)
            {
                File.WriteAllText(Folder + "quiz-test-result.txt", "FAIL: " + e);
                Debug.LogException(e);
                SessionState.SetInt(Key + ".exit", 1);
            }
            SessionState.SetBool(Key, false);
            routine = null;
            EditorApplication.ExitPlaymode();
        }
        private static void Restore(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string json = SessionState.GetString(Key + ".scenes", "");
            if (string.IsNullOrEmpty(json)) return;
            SessionState.EraseString(Key + ".scenes");
            var scenes = JsonUtility.FromJson<Backup>(json).scenes;
            if (scenes != null && scenes.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(scenes);
            if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Key + ".exit", 1));
        }
        private static IEnumerator Validate()
        {
            yield return null;
            var story = UnityEngine.Object.FindFirstObjectByType<StoryCanvas>();
            var waves = UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            var flow = UnityEngine.Object.FindFirstObjectByType<GameIntroduction>();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
            var energy = player.GetComponentInChildren<LaserEnergy>();
            var selection = UnityEngine.Object.FindFirstObjectByType<SelectionCanvas>();
            var progression = player.GetComponent<PlayerProgression>();
            var dialog = Get<TMP_Text>(story, "dialogText");
            var buttons = Get<Button[]>(story, "answerButtons");
            Check(story.IsRunning && GameplayPause.IsPaused && Time.timeScale == 0 && waves.CurrentWave == 0, "Introduction pauses combat");
            Check(buttons.Length == 3 && buttons.All(b => b != null), "Exactly three wired answer buttons");
            Check(!Get<GameObject>(story, "quizRoot").activeSelf, "No choices during narration");
            story.Skip(); yield return null;
            Check(story.AwaitingAnswer && buttons.All(b => b.gameObject.activeInHierarchy), "Skip stops on first quiz");
            int questionIndex = story.LineIndex;
            story.Advance(); story.Skip();
            Check(story.LineIndex == questionIndex && waves.CurrentWave == 0 && !energy.CanShoot, "Cannot bypass quiz or fire during quiz");
            Capture(story, "quiz-question.png", 1920, 1080);
            Click(buttons[0]); yield return null;
            Check(story.AwaitingAnswer && dialog.text.Contains("힌트:") && !buttons[0].interactable && story.HintsUsed == 1 && story.LearningScore == 0, "Wrong answer shows hint without progressing");
            Click(buttons[0]); yield return null;
            Check(story.HintsUsed == 1, "Disabled answer cannot repeat hint scoring");
            Capture(story, "quiz-hint.png", 1920, 1080);
            Click(buttons[1]); yield return null;
            Check(!story.AwaitingAnswer && story.QuestionsSolved == 1 && story.LearningScore == 5 && GameplayPause.IsPaused, "Correct answer after hint scores five and keeps explanation paused");
            Check(!story.Answer(1) && story.LearningScore == 5, "No duplicate reward from repeated answer");
            story.Skip(); Check(story.IsRunning, "Explanation must be acknowledged");
            Capture(story, "quiz-correct.png", 1920, 1080);
            story.Advance(); yield return null;
            Check(!story.IsRunning && waves.CurrentWave == 1 && Time.timeScale == 1 && !GameplayPause.IsPaused, "Acknowledgement starts combat");
            waves.enabled = false; // Advance spawn timers explicitly to exercise all waves without waiting for aiming.
            for (int wave = 1; wave <= 3; wave++)
            {
                int expected = 5 + (wave - 1) * 2;
                for (int n = 0; n < expected; n++)
                {
                    Due(waves);
                    var enemy = UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsSortMode.None).Single(e => !e.IsDead);
                    enemy.enabled = false;
                    // Keep the final kill's level-up open while attempting to advance the wave.
                    if (n == expected - 1) progression.AddExperience(progression.RequiredExperience - progression.Experience);
                    enemy.GetComponent<EnemyHealth>().TakeDamage(int.MaxValue, player.gameObject);
                    if (selection.IsOpen)
                    {
                        Due(waves);
                        Check(!story.IsRunning, "Upgrade modal defers intermission story");
                        while (selection.IsOpen) { selection.Choose(0); yield return null; }
                    }
                    yield return null;
                }
                Due(waves); yield return null;
                Check(story.IsRunning && GameplayPause.IsPaused, "Cleared wave opens chapter");
                if (wave == 3) break;
                story.Skip(); yield return null;
                Check(story.AwaitingAnswer && buttons.All(b => b.interactable), "Next chapter resets three answer buttons");
                if (wave == 2) Capture(story, "quiz-4x3.png", 1024, 768);
                int capacityBefore = energy.MaxEnergy;
                Click(buttons[wave == 1 ? 2 : 0]); yield return null;
                Check(story.QuestionsSolved == wave + 1 && story.LearningScore == 5 + wave * 10, "First try grants ten points");
                story.Advance(); yield return null;
                Check(!story.IsRunning && !GameplayPause.IsPaused && energy.CurrentEnergy == energy.MaxEnergy, "Lesson reward restores energy and releases pause");
                if (wave == 1) Check(energy.MaxEnergy == capacityBefore + 30, "Capacity lesson grants thirty once");
                Due(waves); yield return null;
                Check(waves.CurrentWave == wave + 1, "Next combat wave starts");
            }
            Check(flow.IsFinished && waves.CurrentWave == 3 && story.QuestionsSolved == 3 && story.FirstTryCorrect == 2 && story.HintsUsed == 1 && story.LearningScore == 25, "Three-wave learning result is accurate");
            story.Advance(); yield return null;
            Capture(story, "quiz-result.png", 1920, 1080);
            Due(waves); Check(waves.CurrentWave == 3, "No fourth wave after completion");
            var navigation = UnityEngine.Object.FindObjectsByType<Died>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            navigation.Restart(); yield return null;
            while (UnityEngine.Object.FindFirstObjectByType<GameIntroduction>() == flow) yield return null;
            yield return null;
            var restarted = UnityEngine.Object.FindFirstObjectByType<StoryCanvas>();
            Check(restarted.IsRunning && restarted.QuestionsSolved == 0 && restarted.LearningScore == 0, "Restart resets lesson progress");
            navigation = UnityEngine.Object.FindObjectsByType<Died>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            navigation.ReturnToLobby(); yield return null;
            while (SceneManager.GetActiveScene().name != "TitleScene") yield return null;
            Check(!GameplayPause.IsPaused && Time.timeScale == 1, "Lobby clears all pause owners");
        }
        private static void Click(Button button)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position)
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Check(hits.Count > 0 && hits[0].gameObject == button.gameObject, "Answer button receives pointer raycast");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }
        private static void Capture(StoryCanvas story, string name, int width, int height)
        {
            // Render the real camera and uGUI into a texture without desktop automation.
            var camera = Camera.main;
            var canvas = story.GetComponent<Canvas>();
            var oldMode = canvas.renderMode;
            var oldCamera = canvas.worldCamera;
            float oldDistance = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            // Overlay UI normally bypasses the world's pixel-dither pass. Disable only
            // that pass during the offscreen camera capture to keep text representative.
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            var effects = renderer.rendererFeatures.Where(f => f != null && f.isActive && f.name.Contains("FullScreen")).ToArray();
            try
            {
                foreach (var effect in effects) effect.SetActive(false);
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                foreach (var text in story.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Folder + name, image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                foreach (var text in story.GetComponentsInChildren<TMP_Text>()) Check(!text.isTextOverflowing, "Text fits: " + text.name);
            }
            finally
            {
                foreach (var effect in effects) effect.SetActive(true);
                canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Canvas.ForceUpdateCanvases();
            }
        }
        private static void Due(WaveManager waves) { Physics.SyncTransforms(); Set(waves, "nextActionTime", Time.time - 1); typeof(WaveManager).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(waves, null); }
        private static T Get<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
        private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
        private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
