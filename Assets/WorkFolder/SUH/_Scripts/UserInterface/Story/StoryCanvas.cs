using System;
using _01.Script;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using WorkFolder.SUH._Scripts.Player;

namespace WorkFolder.SUH._Scripts.UserInterface.Story
{
    public sealed class StoryCanvas : MonoBehaviour
    {
        [SerializeField] private DialogStory story;
        [SerializeField] private TMP_Text ownerText;
        [SerializeField] private TMP_Text dialogText;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private StoryCinematic cinematic;
        [SerializeField] private GameObject quizRoot;
        [SerializeField] private Button[] answerButtons;
        [SerializeField] private GameObject skipButton;
        private StoryLine[] activeLines;
        private float charactersPerSecond;
        private bool awaitingAnswer;
        private bool showingExplanation;
        private bool usedHint;
        private Vector2 arrowOrigin;
        private Action completed;
        private float shownCharacters;
        private float elapsed;
        private int lineIndex;
        private int openedFrame;
        public bool IsRunning { get; private set; }
        public int LineIndex => lineIndex;
        public bool AwaitingAnswer => awaitingAnswer;
        public int QuestionsSolved { get; private set; }
        public int FirstTryCorrect { get; private set; }
        public int HintsUsed { get; private set; }
        public int LearningScore => FirstTryCorrect * 10 + (QuestionsSolved - FirstTryCorrect) * 5;
        private void Awake()
        {
            if (arrow != null) arrowOrigin = arrow.anchoredPosition;
            if (answerButtons == null) return;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                int index = i;
                answerButtons[i].onClick.AddListener(() => Answer(index));
            }
        }
        public void ResetLearningProgress() { QuestionsSolved = FirstTryCorrect = HintsUsed = 0; }
        public void Begin(Action onCompleted)
        { Begin(story, onCompleted); }
        public void Begin(DialogStory chapter, Action onCompleted)
        { Begin(chapter != null ? chapter.lines : null, onCompleted, chapter != null ? chapter.charactersPerSecond : 32); }
        public void Begin(StoryLine[] lines, Action onCompleted, float speed = 32)
        {
            if (IsRunning) return;
            activeLines = lines;
            charactersPerSecond = Mathf.Max(1, speed);
            completed = onCompleted;
            gameObject.SetActive(true);
            GameplayPause.Acquire(this);
            IsRunning = true;
            lineIndex = 0;
            elapsed = 0;
            if (cinematic != null) cinematic.Begin();
            if (activeLines == null || activeLines.Length == 0) { Finish(); return; }
            ShowLine();
        }
        private void ShowLine()
        {
            var line = activeLines[lineIndex];
            awaitingAnswer = line.quiz != null && line.quiz.IsValid;
            showingExplanation = usedHint = false;
            ownerText.text = line.speaker?.Split('·')[0].Trim();
            SetText(line.text, awaitingAnswer);
            if (quizRoot != null) quizRoot.SetActive(awaitingAnswer);
            if (skipButton != null) skipButton.SetActive(!awaitingAnswer);
            if (arrow != null) arrow.gameObject.SetActive(!awaitingAnswer);
            if (awaitingAnswer)
            {
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    answerButtons[i].interactable = true;
                    answerButtons[i].GetComponentInChildren<TMP_Text>().text = line.quiz.answers[i];
                }
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            }
            if (cinematic != null) cinematic.Focus(line.focus);
        }
        private void SetText(string text, bool immediately = false)
        {
            dialogText.text = text;
            dialogText.maxVisibleCharacters = 0;
            dialogText.ForceMeshUpdate();
            shownCharacters = immediately ? dialogText.textInfo.characterCount : 0;
            dialogText.maxVisibleCharacters = Mathf.FloorToInt(shownCharacters);
            openedFrame = Time.frameCount;
        }
        public bool Answer(int index)
        {
            if (!IsRunning || !awaitingAnswer || Time.frameCount <= openedFrame || index < 0 || index >= 3 || !answerButtons[index].interactable) return false;
            var line = activeLines[lineIndex];
            if (index != line.quiz.correctAnswer)
            {
                if (!usedHint) HintsUsed++;
                usedHint = true;
                answerButtons[index].interactable = false;
                ownerText.text = "정비사";
                SetText("다시 생각해 보세요.\n" + line.text + "\n힌트: " + line.quiz.hint, true);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                return false;
            }
            awaitingAnswer = false;
            showingExplanation = true;
            QuestionsSolved++;
            if (!usedHint) FirstTryCorrect++;
            ownerText.text = "정비사";
            quizRoot.SetActive(false);
            if (arrow != null) arrow.gameObject.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            SetText($"정답! +{(usedHint ? 5 : 10)}점\n" + line.quiz.explanation, true);
            return true;
        }
        private void Update()
        {
            if (!IsRunning) return;
            elapsed += Time.unscaledDeltaTime;
            int previousCount = dialogText.maxVisibleCharacters;
            shownCharacters += Time.unscaledDeltaTime * charactersPerSecond;
            int currentCount = Mathf.Min(
                dialogText.textInfo.characterCount,
                Mathf.FloorToInt(shownCharacters));
            dialogText.maxVisibleCharacters = currentCount;
            for (int i = previousCount; i < currentCount; i++)
            {
                char character = dialogText.textInfo.characterInfo[i].character;

                SoundManager.Instance?.PlayTextTyping(character);
            }
            if (arrow != null) arrow.anchoredPosition = arrowOrigin + Vector2.up * (Mathf.Sin(elapsed * 5f) * 8f);
            bool typing = dialogText.maxVisibleCharacters < dialogText.textInfo.characterCount;
            if (promptText != null) promptText.text = awaitingAnswer ? "가운데 버튼 세 개 중 정답을 클릭하세요" : typing ? "[Space / Enter] 대사 바로 보기" : showingExplanation ? "해설을 읽고 대화창 클릭 / Space로 계속" : "대화창 클릭 / Space로 다음 대사";
            var keyboard = Keyboard.current;
            if (Time.frameCount > openedFrame && keyboard != null &&
                (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) Advance();
        }
        public void Advance()
        {
            if (!IsRunning || awaitingAnswer || Time.frameCount == openedFrame) return;
            if (dialogText.maxVisibleCharacters < dialogText.textInfo.characterCount)
            {
                shownCharacters = dialogText.textInfo.characterCount;
                dialogText.maxVisibleCharacters = dialogText.textInfo.characterCount;
                return;
            }
            lineIndex++;
            if (lineIndex >= activeLines.Length) Finish(); else ShowLine();
        }
        public void Skip()
        {
            if (!IsRunning || awaitingAnswer || showingExplanation) return;
            // Skipping narrative never skips an unanswered learning checkpoint.
            for (int i = lineIndex; i < activeLines.Length; i++)
                if (activeLines[i].quiz != null && activeLines[i].quiz.IsValid)
                { lineIndex = i; ShowLine(); return; }
            Finish();
        }
        private void Finish()
        {
            IsRunning = false;
            if (cinematic != null) cinematic.End();
            GameplayPause.Release(this);
            gameObject.SetActive(false);
            var callback = completed;
            completed = null;
            callback?.Invoke();
        }
        private void OnDisable()
        {
            IsRunning = awaitingAnswer = showingExplanation = false;
            if (quizRoot != null) quizRoot.SetActive(false);
            GameplayPause.Release(this);
            if (cinematic != null) cinematic.End();
            if (arrow != null) arrow.anchoredPosition = arrowOrigin;
        }
    }
}
