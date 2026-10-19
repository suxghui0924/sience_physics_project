using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SoundSettings : MonoBehaviour
{
    public AudioMixer mixer;
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;
    private const float minDb = -80f;
    private void Start()
    {
        masterSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
        bgmSlider.value = PlayerPrefs.GetFloat("BGMVolume", 1f);
        sfxSlider.value = PlayerPrefs.GetFloat("SFXVolume", 1f);

        masterSlider.onValueChanged.AddListener(SetMaster);
        bgmSlider.onValueChanged.AddListener(SetBGM);
        sfxSlider.onValueChanged.AddListener(SetSFX);

        SetMaster(masterSlider.value);
        SetBGM(bgmSlider.value);
        SetSFX(sfxSlider.value);
    }
    private void SetMaster(float value)
    {
        SetVolume("MasterVolume", value);
    }
    private void SetBGM(float value)
    {
        SetVolume("BGMVolume", value);
    }
    private void SetSFX(float value)
    {
        SetVolume("SFXVolume", value);
    }
    void SetVolume(string parameter, float value)
    {
        if(value <= 0.0001f)
        {
            mixer.SetFloat(parameter, -80f);
        }
        else
        {
            float volume = Mathf.Log10(value) * 20f;
            mixer.SetFloat(parameter, volume);
        }
        PlayerPrefs.SetFloat(parameter, value);
    }
}
