using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResolutionSettings : MonoBehaviour
{
    public int val;
    public TMP_Dropdown dropdown;
    private void Update()
    {
        val = dropdown.value;
    }
    
    public void ChangeResolution()
    {
        if (dropdown.value == 0)
        {
            Screen.SetResolution(1920, 1080, Screen.fullScreen);
        }
        else if (dropdown.value == 1)
        {
            Screen.SetResolution(1600, 900, Screen.fullScreen);
        }
        else if (dropdown.value == 2)
        {
            Screen.SetResolution(1280, 720, Screen.fullScreen);
        }
    }

}
