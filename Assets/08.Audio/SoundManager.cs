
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
        [SerializeField] private AudioClip laser;
        [SerializeField] private AudioClip waveClear;
        [SerializeField] private AudioClip hit;
        [SerializeField] private AudioClip charge;

        [Header("BGM")]
        [SerializeField] private AudioClip[] lobbyMusics;
        [SerializeField] private AudioClip[] gameMusics;

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private AudioSource _laserSource;
        private AudioSource _chargeSource;

        private AudioClip[] _currentPlaylist;
        private int _lastMusicIndex = -1;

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
            SetMasterVolume(
                PlayerPrefs.GetFloat("MasterVolume", 1f));

            SetBGMVolume(
                PlayerPrefs.GetFloat("BGMVolume", 1f));

            SetSFXVolume(
                PlayerPrefs.GetFloat("SFXVolume", 1f));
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

        // SFX
        public void PlayUIClick() => PlaySFX(uiClick);
        public void PlayHit() => PlaySFX(hit);
        public void PlayWaveClear() => PlaySFX(waveClear);

        private void PlaySFX(AudioClip clip)
        {
            if (clip != null)
                _sfxSource.PlayOneShot(clip);
        }

        // Laser
        public void StartLaser()
        {
            if (laser != null && !_laserSource.isPlaying)
                _laserSource.Play();
        }

        public void StopLaser()
        {
            _laserSource.Stop();
        }

        // Charge
        public void StartCharge()
        {
            if (charge != null && !_chargeSource.isPlaying)
                _chargeSource.Play();
        }

        public void StopCharge()
        {
            _chargeSource.Stop();
        }

        // BGM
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

            if (playlist == null || playlist.Length == 0)
            {
                StopBGM();
                return;
            }

            PlayRandomBGM();
        }

        private void PlayRandomBGM()
        {
            if (_currentPlaylist == null)
                return;

            int length = _currentPlaylist.Length;
            if (length == 0)
            {
                StopBGM();
                return;
            }

            int index = Random.Range(0, length);

            if (length > 1 && index == _lastMusicIndex)
            {
                index = (index + Random.Range(1, length)) % length;
            }

            _lastMusicIndex = index;

            AudioClip clip = _currentPlaylist[index];

            if (clip == null)
            {
                Debug.LogWarning("BGM 목록에 비어 있는 AudioClip이 있습니다.");
                StopBGM();
                return;
            }

            _bgmSource.clip = clip;
            _bgmSource.loop = false;
            _bgmSource.Play();
        }

        // Volume (0 ~ 1)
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
            if (mixer == null) return;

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

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
