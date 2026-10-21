using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.Player;

public class ButtonUI : MonoBehaviour
{
    public GameObject SettingPanel;
    private void Start()
    {
        // A run can end while a dialogue/upgrade pause owner is still alive.
        // Always make the title scene a clean starting point.
        GameplayPause.ResetForSceneLoad();
    }
    public void GameStart()
    {
        GameplayPause.ResetForSceneLoad();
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
