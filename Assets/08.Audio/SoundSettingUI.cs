using UnityEngine;
using UnityEngine.UI;

namespace _01.Script
{
    public class SoundSettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;

        private SoundManager _soundManager;

        private void OnEnable()
        {
            _soundManager = SoundManager.Instance;
            if (_soundManager == null) return;

            InitializeSlider(
                masterSlider,
                _soundManager.MasterVolume);

            InitializeSlider(
                bgmSlider,
                _soundManager.BGMVolume);

            InitializeSlider(
                sfxSlider,
                _soundManager.SFXVolume);

            masterSlider.onValueChanged.AddListener(
                _soundManager.SetMasterVolume);

            bgmSlider.onValueChanged.AddListener(
                _soundManager.SetBGMVolume);

            sfxSlider.onValueChanged.AddListener(
                _soundManager.SetSFXVolume);
        }

        private void OnDisable()
        {
            if (_soundManager == null) return;

            masterSlider.onValueChanged.RemoveListener(
                _soundManager.SetMasterVolume);

            bgmSlider.onValueChanged.RemoveListener(
                _soundManager.SetBGMVolume);

            sfxSlider.onValueChanged.RemoveListener(
                _soundManager.SetSFXVolume);

            _soundManager.SaveVolumeSettings();
        }

        private void InitializeSlider(Slider slider, float value)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(value);
        }
    }
}