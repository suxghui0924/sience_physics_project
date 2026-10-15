using UnityEngine;
using WorkFolder.SUH._Scripts.UserInterface.Interface;

namespace WorkFolder.SUH._Scripts.UserInterface.Selection
{
    public class SelectionCanvas : MonoBehaviour, ISelectionCanvasSender
    {
        [SerializeField] private GameObject _canvas;
        [SerializeField] private GameObject _prefabs;
        [SerializeField] private UpgradeSO[] _upgradeSO;
        public void CanvasOpender()
        {
            ShowSkill();
            _canvas.SetActive(true);
        }

        private void ShowSkill()
        {
            Instantiate(_prefabs, _canvas.transform);
        }

        public void CanvasCloser()
        {
            _canvas.SetActive(false);
        }
    }
}