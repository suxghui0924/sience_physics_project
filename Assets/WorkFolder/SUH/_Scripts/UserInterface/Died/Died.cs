using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.UserInterface.Interface;

namespace WorkFolder.SUH._Scripts.UserInterface.Died
{
    public class Died : MonoBehaviour, IDiedCanvasSender
    {
        [SerializeField] private string restartScene = "Assets/09.Scenes/MainScene.unity";
        [SerializeField] private string lobbyScene = "Assets/09.Scenes/TitleScene.unity";
        private bool loading;
        public void CanvasOpender() { gameObject.SetActive(true); }
        public void CanvasCloser() { gameObject.SetActive(false); }
        public void Restart() { Load(restartScene); }
        public void ReturnToLobby() { Load(lobbyScene); }
        private void Load(string path)
        {
            if (loading) return;
            loading = true;
            Player.GameplayPause.ResetForSceneLoad();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#if UNITY_EDITOR
            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            if (!Application.CanStreamedLevelBeLoaded(path))
            {
                loading = false;
                Debug.LogError("Scene is missing from the build scene list: " + path, this);
                return;
            }
            SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }
    }
}
