using UnityEngine;
using UnityEngine.SceneManagement;

namespace _01.Script.TitleUI
{
    public class ButtonUI : MonoBehaviour
    {
        public GameObject SettingPanel;
        private void Start()
        {
        
        }
        public void GameStart()
        {
            SceneManager.LoadScene(0);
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
}
