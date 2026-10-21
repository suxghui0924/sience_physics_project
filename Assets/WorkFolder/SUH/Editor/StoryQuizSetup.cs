using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface.Story;
using WorkFolder.SUH._Scripts.UserInterface.Died;

namespace WorkFolder.SUH.Editor
{
    public static class StoryQuizSetup
    {
        private const string Data = "Assets/WorkFolder/SUH/_GameModule/SO/Story/";
        public const string ScenePath = "Assets/09.Scenes/MainScene.unity";

        [MenuItem("SUH/Apply Story Learning Quizzes")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before setup.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("Save MainScene before applying quiz setup.");
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var story = all.Select(t => t.GetComponent<StoryCanvas>()).First(x => x != null);
                var flow = all.Select(t => t.GetComponent<GameIntroduction>()).First(x => x != null);
                var dialog = story.transform.Find("Dialog/Context/Dialog Text").GetComponent<TMP_Text>();
                var canvas = story.GetComponent<Canvas>();
                canvas.sortingOrder = 30;
                var scaler = story.GetComponent<CanvasScaler>();
                scaler.matchWidthOrHeight = 1; // Keep the bottom dialogue and central choices apart on widescreen.
                dialog.enableAutoSizing = true;
                dialog.fontSizeMin = 28;
                dialog.fontSizeMax = 36;
                var root = story.transform.Find("Quiz Choices") as RectTransform;
                if (root == null)
                {
                    root = new GameObject("Quiz Choices", typeof(RectTransform)).GetComponent<RectTransform>();
                    root.SetParent(story.transform, false);
                }
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
                root.anchoredPosition = new Vector2(0, 190);
                root.sizeDelta = new Vector2(920, 294);
                root.SetAsLastSibling();
                var buttons = new Button[3];
                var textColor = new Color(0.28f, 0.22f, 0.17f);
                for (int i = 0; i < 3; i++)
                {
                    var child = root.Find("Answer " + (i + 1));
                    var obj = child != null ? child.gameObject : new GameObject("Answer " + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                    var rect = (RectTransform)obj.transform;
                    rect.SetParent(root, false);
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(920, 86);
                    rect.anchoredPosition = new Vector2(0, 102 - i * 102);
                    var image = obj.GetComponent<Image>();
                    image.color = Color.white;
                    buttons[i] = obj.GetComponent<Button>();
                    buttons[i].targetGraphic = image;
                    var colors = buttons[i].colors;
                    colors.normalColor = new Color(1f, 0.93f, 0.76f);
                    colors.highlightedColor = new Color(1f, 0.81f, 0.39f);
                    colors.selectedColor = colors.highlightedColor;
                    colors.pressedColor = new Color(0.91f, 0.69f, 0.29f);
                    colors.disabledColor = new Color(0.61f, 0.56f, 0.46f);
                    colors.fadeDuration = 0.12f;
                    buttons[i].colors = colors;
                    // Mouse-only choices: Space/Enter remains dialogue advance, never an accidental answer.
                    buttons[i].navigation = new Navigation { mode = Navigation.Mode.None };
                    var label = obj.GetComponentInChildren<TMP_Text>();
                    if (label == null)
                    {
                        label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                        label.transform.SetParent(rect, false);
                    }
                    label.font = dialog.font;
                    label.fontSize = 32;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 26;
                    label.fontSizeMax = 32;
                    label.color = textColor;
                    label.alignment = TextAlignmentOptions.Center;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.raycastTarget = false;
                    label.text = "선택지 " + (i + 1);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = new Vector2(24, 10);
                    label.rectTransform.offsetMax = new Vector2(-24, -10);
                }
                root.gameObject.SetActive(false);
                var opening = Chapter("LearningOpening", new[]
                {
                    Line("관제실", "어서 와, 축전기는 처음이지?\n세 번의 방어와 세 번의 정비로 콜로세움을 지켜 주세요. 목표 시간은 약 5분입니다.", StoryFocus.Turret),
                    Line("정비사", "축전기는 두 극판에 크기가 같고 부호가 반대인 전하를 저장하며 전기 에너지를 저장합니다.\n코어에서 충전하고, 레이저를 쏠 때 방전합니다.", StoryFocus.Core),
                    Line("정비사", "WASD 이동 · 마우스 조준 · 왼쪽 버튼 발사\n코어 가까이에서 E 충전 · Shift 달리기 · Space 점프 · Ctrl 대시\n전기량 게이지와 충전 대기시간은 게임용으로 단순화한 수치입니다.", StoryFocus.Turret),
                    Line("관제실", "포탈에서 나오는 적을 모두 처치하세요. 당신이나 코어의 체력이 0이면 실패합니다.\n레벨이 오르면 업그레이드 네 개 중 하나를 고릅니다. 정비 퀴즈는 중앙 버튼 세 개로 답하세요.", StoryFocus.Portal),
                    Quiz("발사 준비! 저장된 전기 에너지로 레이저를 쏘는 과정은 무엇일까요?", new[] { "충전", "방전", "정전용량 증가" }, 1,
                        "에너지를 저장하면 충전, 저장된 에너지를 사용하면 무엇일까요?",
                        "저장된 전기 에너지를 사용하는 과정은 방전입니다.\n카메라 플래시도 충전한 에너지를 순간적으로 사용합니다. 이제 첫 방어를 시작하세요.", StoryFocus.Turret)
                });
                var capacity = Chapter("LearningCapacity", new[]
                {
                    Line("관제실", "첫 방어 성공! 더 오래 발사할 수 있도록 축전기를 개량합시다.", StoryFocus.Core),
                    Line("정비사", "같은 물질을 사이에 둔 평행판 축전기는 극판 면적이 클수록, 간격이 좁을수록 정전용량이 커집니다.\n전압을 일정하게 유지하면 저장 전하량도 늘어납니다.", StoryFocus.Turret),
                    Quiz("간격과 사이 물질을 그대로 두고 정전용량을 늘리려면 무엇을 바꿔야 할까요?", new[] { "극판 면적을 줄인다", "극판 면적을 그대로 둔다", "극판 면적을 넓힌다" }, 2,
                        "극판 면적이 클수록 더 많은 전하를 저장할 수 있습니다.",
                        "극판 면적을 넓히면 정전용량이 커집니다.\n개량 보상: 최대 게이지 +30, 에너지 완충! 다음 방어에서 더 오래 발사해 보세요.", StoryFocus.Turret)
                });
                var voltage = Chapter("LearningVoltage", new[]
                {
                    Line("관제실", "두 번째 방어 성공! 마지막 공격에 앞서 극판 사이의 간격을 조정합니다.", StoryFocus.Core),
                    Line("정비사", "전지에 연결해 전압을 일정하게 유지하고, 극판 면적과 사이 물질은 바꾸지 않습니다.\n간격을 줄이면 정전용량이 커집니다. 저장 전하량은 정전용량과 전압의 곱입니다.", StoryFocus.Turret),
                    Quiz("이 조건에서 극판 간격을 줄이면 저장 전하량과 전압은 어떻게 될까요?", new[] { "전하량 증가 · 전압 일정", "전하량 일정 · 전압 감소", "전하량 감소 · 전압 증가" }, 0,
                        "전지가 전압을 일정하게 유지합니다. 정전용량이 커지면 전하량도 늘어납니다.",
                        "전압이 일정하므로 정전용량과 저장 전하량이 증가합니다.\n전지에서 분리한 경우와는 조건이 다릅니다. 에너지를 완충했습니다. 마지막 방어를 시작하세요!", StoryFocus.Turret)
                });
                Set(story, "story", opening);
                Set(story, "quizRoot", root.gameObject);
                Set(story, "skipButton", story.transform.Find("Skip Button").gameObject);
                Array(story, "answerButtons", buttons);
                Array(flow, "lessonChapters", new[] { capacity, voltage });
                Set(flow, "energy", all.Select(t => t.GetComponent<LaserEnergy>()).First(x => x != null));
                Set(flow, "player", all.Select(t => t.GetComponent<PlayerHealth>()).First(x => x != null));
                Set(flow, "navigation", all.Select(t => t.GetComponent<Died>()).First(x => x != null));
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Story learning: three quizzes, three central answer buttons and three-wave ending wired.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        private static DialogStory Chapter(string name, StoryLine[] lines)
        {
            string path = Data + name + ".asset";
            var chapter = AssetDatabase.LoadAssetAtPath<DialogStory>(path);
            if (chapter != null) return chapter; // Preserve subsequent Inspector edits.
            chapter = ScriptableObject.CreateInstance<DialogStory>();
            chapter.lines = lines;
            chapter.charactersPerSecond = 42;
            AssetDatabase.CreateAsset(chapter, path);
            return chapter;
        }
        private static StoryLine Line(string speaker, string text, StoryFocus focus) => new StoryLine { speaker = speaker, text = text, focus = focus };
        private static StoryLine Quiz(string text, string[] answers, int correct, string hint, string explanation, StoryFocus focus) => new StoryLine
        {
            speaker = "정비사 · 개념 확인", text = text, focus = focus,
            quiz = new StoryQuiz { answers = answers, correctAnswer = correct, hint = hint, explanation = explanation }
        };
        private static void Set(UnityEngine.Object obj, string field, UnityEngine.Object value)
        { var data = new SerializedObject(obj); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Array(UnityEngine.Object obj, string field, UnityEngine.Object[] values)
        {
            var data = new SerializedObject(obj); var array = data.FindProperty(field); array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
