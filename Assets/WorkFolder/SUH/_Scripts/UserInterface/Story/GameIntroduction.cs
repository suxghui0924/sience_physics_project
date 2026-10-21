using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.HealthSystem;

namespace WorkFolder.SUH._Scripts.UserInterface.Story
{
    public sealed class GameIntroduction : MonoBehaviour
    {
        [SerializeField] private StoryCanvas story;
        [SerializeField] private WaveManager waves;
        [SerializeField] private DialogStory[] lessonChapters;
        [SerializeField] private LaserEnergy energy;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private Died.Died navigation;
        private float startedAt;
        private bool finished;
        public bool IsFinished => finished;
        private void OnEnable() { if (waves != null) waves.WaveCleared += OnWaveCleared; }
        private void OnDisable()
        {
            if (waves != null) waves.WaveCleared -= OnWaveCleared;
            GameplayPause.Release(this);
        }
        private void Start()
        {
            startedAt = Time.unscaledTime;
            story.ResetLearningProgress();
            story.Begin(waves.StartWaves);
        }
        private void OnWaveCleared(int wave)
        {
            if (finished || lessonChapters == null || lessonChapters.Length == 0 || (player != null && player.IsDead)) return;
            if (wave <= lessonChapters.Length)
            {
                story.Begin(lessonChapters[wave - 1], () =>
                {
                    if (energy == null) return;
                    // The second lesson demonstrates increased storage capacity.
                    if (wave == 1) energy.IncreaseCapacity(30);
                    energy.AddEnergy(energy.MaxEnergy);
                });
                return;
            }
            finished = true;
            waves.StopWaves();
            GameplayPause.Acquire(this);
            int seconds = Mathf.FloorToInt(Time.unscaledTime - startedAt);
            story.Begin(new[]
            {
                new StoryLine { speaker = "관제실 · 방어 성공", focus = StoryFocus.Core,
                    text = $"방어 성공! 세 번의 방어를 완료했습니다.\n학습 점수 {story.LearningScore} / 30 · 처음에 맞힌 문제 {story.FirstTryCorrect} / 3\n힌트를 본 문제 {story.HintsUsed}개 · 진행 시간 {seconds / 60}분 {seconds % 60}초" },
                new StoryLine { speaker = "정비사 · 오늘의 발견", focus = StoryFocus.Turret,
                    text = "충전은 에너지를 저장하고, 방전은 저장한 에너지를 사용하는 과정입니다.\n극판 면적이 클수록, 간격이 좁을수록 정전용량이 커집니다." },
                new StoryLine { speaker = "정비사 · 임무 완료", focus = StoryFocus.Turret,
                    text = "전압이 일정하면 정전용량이 커질수록 저장 전하량도 증가합니다.\n카메라 플래시도 충전한 에너지를 순간적으로 사용합니다.\n대화창을 누르면 로비로 돌아갑니다." }
            }, () => { if (navigation != null) navigation.ReturnToLobby(); });
        }
    }
}
