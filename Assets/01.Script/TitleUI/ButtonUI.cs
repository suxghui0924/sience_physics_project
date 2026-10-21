using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonUI : MonoBehaviour
{
    public GameObject SettingPanel;
    private void Start()
    {
        
    }
    public void GameStart()
    {
        SceneManager.LoadScene(3);
    }
    public void Setting()
    {
        SettingPanel.SetActive(true);
    }
    public void SettingQuit()
    {
        SettingPanel.SetActive(false);
    }
    public void Exit()
    {
        Application.Quit();
    }
}
