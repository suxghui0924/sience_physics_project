using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.UserInterface.Interface;

namespace WorkFolder.SUH._Scripts.UserInterface.Selection
{
    public sealed class SelectionCanvas : MonoBehaviour, ISelectionCanvasSender
    {
        [SerializeField] private GameObject _canvas;
        [SerializeField] private UpgradeCatalog catalog;
        [SerializeField] private PlayerProgression progression;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private SetUpUpgradeCanvas[] cards;
        private readonly List<UpgradeSO> offered = new List<UpgradeSO>();
        private bool choosing;
        private int openedFrame;
        public IReadOnlyList<UpgradeSO> Offered => offered;
        public bool IsOpen => choosing;
        private void OnEnable() { if (progression != null) progression.LevelGained += CanvasOpender; }
        private void OnDisable()
        {
            if (progression != null) progression.LevelGained -= CanvasOpender;
            CanvasCloser();
        }
        public void CanvasOpender()
        {
            if (choosing || progression.PendingChoices <= 0) return;
            choosing = true;
            GameplayPause.Acquire(this);
            _canvas.SetActive(true);
            RollChoices();
        }
        private void RollChoices()
        {
            offered.Clear();
            var pool = new List<UpgradeSO>();
            if (catalog != null && catalog.upgrades != null)
                foreach (var skill in catalog.upgrades) if (skill != null && !pool.Contains(skill)) pool.Add(skill);
            if (pool.Count == 0)
            {
                Debug.LogError("Upgrade catalog has no skills.", this);
                CanvasCloser();
                return;
            }
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(pool.Count > 0);
                if (pool.Count == 0) continue;
                int index = Random.Range(0, pool.Count);
                var skill = pool[index];
                pool.RemoveAt(index);
                offered.Add(skill);
                cards[i].Bind(skill, upgrades.NextEffectScale(skill), upgrades.Count(skill), i, Choose);
            }
            openedFrame = Time.frameCount;
        }
        public bool Choose(int index)
        {
            if (!choosing || index < 0 || index >= offered.Count || progression.PendingChoices <= 0) return false;
            if (!upgrades.Apply(offered[index])) return false;
            progression.ConsumeChoice();
            if (progression.PendingChoices > 0) RollChoices();
            else CanvasCloser();
            return true;
        }
        public void CanvasCloser()
        {
            choosing = false;
            if (_canvas != null) _canvas.SetActive(false);
            GameplayPause.Release(this);
        }
        private void Update()
        {
            if (!choosing || Time.frameCount <= openedFrame || Keyboard.current == null) return;
            var keyboard = Keyboard.current;
            if (keyboard.digit1Key.wasPressedThisFrame) Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) Choose(2);
            else if (keyboard.digit4Key.wasPressedThisFrame) Choose(3);
        }
    }
}
