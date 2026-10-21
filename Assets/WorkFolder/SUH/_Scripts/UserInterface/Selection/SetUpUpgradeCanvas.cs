using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.UserInterface.Selection
{
    public sealed class SetUpUpgradeCanvas : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button button;
        private System.Func<int, bool> choose;
        private int index;
        private void Awake() { button.onClick.AddListener(Clicked); }
        private void OnDestroy() { if (button != null) button.onClick.RemoveListener(Clicked); }
        private void Clicked() { choose?.Invoke(index); }
        public void Bind(UpgradeSO skill, float scale, int owned, int slot, System.Func<int, bool> callback)
        {
            index = slot;
            choose = callback;
            title.text = skill.Title;
            description.text = skill.DescribeEffect(scale) + "\n" +
                (owned == 0 ? $"[{slot + 1}] 선택" : $"재획득 · 효과 50%\n[{slot + 1}] 선택");
            if (status != null) status.gameObject.SetActive(false);
            button.interactable = true;
        }
    }
}
