
using UnityEngine;
using UnityEngine.Audio;

namespace _01.Script
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup bgmGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Sound Effects")]
        [SerializeField] private AudioClip uiClick;
        [SerializeField] private AudioClip uiHover;
        [SerializeField] private AudioClip textTyping;
        [SerializeField] private AudioClip laser;
        [SerializeField] private AudioClip powerEmpty;
        [SerializeField] private AudioClip waveClear;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip charge;

        [Header("Sound Settings")]
        [SerializeField, Min(0f)]
        private float typingSoundInterval = 0.04f;

        [SerializeField, Min(0f)]
        private float powerEmptyInterval = 0.3f;

        [Header("BGM")]
        [SerializeField] private AudioClip[] lobbyMusics;
        [SerializeField] private AudioClip[] gameMusics;

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private AudioSource _laserSource;
        private AudioSource _chargeSource;

        private AudioClip[] _currentPlaylist;
        private int _lastMusicIndex = -1;

        private float _lastTypingTime = float.NegativeInfinity;
        private float _lastPowerEmptyTime = float.NegativeInfinity;

        public float MasterVolume { get; private set; } = 1f;
        public float BGMVolume { get; private set; } = 1f;
        public float SFXVolume { get; private set; } = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 저장된 볼륨 읽기
            MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
            BGMVolume = PlayerPrefs.GetFloat("BGMVolume", 1f);
            SFXVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);

            _bgmSource = CreateSource(bgmGroup);
            _sfxSource = CreateSource(sfxGroup);
            _laserSource = CreateSource(sfxGroup);
            _chargeSource = CreateSource(sfxGroup);

            _laserSource.clip = laser;
            _laserSource.loop = true;

            _chargeSource.clip = charge;
            _chargeSource.loop = true;
        }

        private void Start()
        {
            SetMasterVolume(MasterVolume);
            SetBGMVolume(BGMVolume);
            SetSFXVolume(SFXVolume);
        }

        private void Update()
        {
            if (_currentPlaylist != null && !_bgmSource.isPlaying)
                PlayRandomBGM();
        }

        private AudioSource CreateSource(AudioMixerGroup group)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;

            return source;
        }

        // =========================
        // SFX
        // =========================

        public void PlayUIClick() => PlaySFX(uiClick);

        public void PlayUIHover() => PlaySFX(uiHover);

        public void PlayHit() => PlaySFX(hit);

        public void PlayWaveClear() => PlaySFX(waveClear);

        public void PlayPowerEmpty()
        {
            if (Time.unscaledTime - _lastPowerEmptyTime < powerEmptyInterval)
                return;

            if (powerEmpty == null)
                return;

            _lastPowerEmptyTime = Time.unscaledTime;
            PlaySFX(powerEmpty);
        }

        public void PlayTextTyping()
        {
            if (Time.unscaledTime - _lastTypingTime < typingSoundInterval)
                return;

            if (textTyping == null)
                return;

            _lastTypingTime = Time.unscaledTime;
            PlaySFX(textTyping);
        }

        // 공백, 줄바꿈에는 효과음 재생 안 함
        public void PlayTextTyping(char character)
        {
            if (char.IsWhiteSpace(character))
                return;

            PlayTextTyping();
        }

        private void PlaySFX(AudioClip clip)
        {
            if (clip == null)
                return;

            _sfxSource.PlayOneShot(clip);
        }

        // =========================
        // Laser
        // =========================

        public void StartLaser()
        {
            if (laser == null || _laserSource.isPlaying)
                return;

            _laserSource.Play();
        }

        public void StopLaser()
        {
            _laserSource.Stop();
        }

        // =========================
        // Charge
        // =========================

        public void StartCharge()
        {
            if (charge == null || _chargeSource.isPlaying)
                return;

            _chargeSource.Play();
        }

        public void StopCharge()
        {
            _chargeSource.Stop();
        }

        // =========================
        // BGM
        // =========================

        public void StartLobbyBGM()
        {
            SetPlaylist(lobbyMusics);
        }

        public void StartGameBGM()
        {
            SetPlaylist(gameMusics);
        }

        public void StopBGM()
        {
            _currentPlaylist = null;
            _lastMusicIndex = -1;
            _bgmSource.Stop();
        }

        public void StopLobbyBGM() => StopBGM();

        public void StopGameBGM() => StopBGM();

        private void SetPlaylist(AudioClip[] playlist)
        {
            if (_currentPlaylist == playlist && _bgmSource.isPlaying)
                return;

            _bgmSource.Stop();
            _currentPlaylist = playlist;
            _lastMusicIndex = -1;

            PlayRandomBGM();
        }

        private void PlayRandomBGM()
        {
            if (_currentPlaylist == null || _currentPlaylist.Length == 0)
            {
                StopBGM();
                return;
            }

            int validCount = 0;

            // 비어 있지 않은 클립 개수
            for (int i = 0; i < _currentPlaylist.Length; i++)
            {
                if (_currentPlaylist[i] != null)
                    validCount++;
            }

            if (validCount == 0)
            {
                Debug.LogWarning("BGM 목록에 유효한 AudioClip이 없습니다.");
                StopBGM();
                return;
            }

            int candidates = validCount;

            if (validCount > 1 &&
                _lastMusicIndex >= 0 &&
                _lastMusicIndex < _currentPlaylist.Length &&
                _currentPlaylist[_lastMusicIndex] != null)
            {
                candidates--;
            }

            int pick = Random.Range(0, candidates);
            int selectedIndex = -1;

            for (int i = 0; i < _currentPlaylist.Length; i++)
            {
                if (_currentPlaylist[i] == null)
                    continue;

                if (candidates < validCount && i == _lastMusicIndex)
                    continue;

                if (pick-- == 0)
                {
                    selectedIndex = i;
                    break;
                }
            }

            if (selectedIndex < 0)
            {
                StopBGM();
                return;
            }

            _lastMusicIndex = selectedIndex;

            _bgmSource.clip = _currentPlaylist[selectedIndex];
            _bgmSource.loop = false;
            _bgmSource.Play();
        }

        // =========================
        // Volume (0 ~ 1)
        // =========================

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            ApplyVolume("MasterVolume", MasterVolume);
        }

        public void SetBGMVolume(float value)
        {
            BGMVolume = Mathf.Clamp01(value);
            ApplyVolume("BGMVolume", BGMVolume);
        }

        public void SetSFXVolume(float value)
        {
            SFXVolume = Mathf.Clamp01(value);
            ApplyVolume("SFXVolume", SFXVolume);
        }

        private void ApplyVolume(string parameter, float value)
        {
            if (mixer == null)
                return;

            float db = value <= 0f
                ? -80f
                : Mathf.Log10(value) * 20f;

            if (!mixer.SetFloat(parameter, db))
            {
                Debug.LogWarning(
                    $"AudioMixer 파라미터를 찾을 수 없습니다: {parameter}");
                return;
            }

            PlayerPrefs.SetFloat(parameter, value);
        }

        public void SaveVolumeSettings()
        {
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveVolumeSettings();
        }

        private void OnApplicationQuit()
        {
            SaveVolumeSettings();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
