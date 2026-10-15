using UnityEngine;

namespace WorkFolder.SUH._Scripts.UserInterface.Selection
{
    [CreateAssetMenu(fileName = "upgrade data", menuName = "SO/Upgrade Data", order = 0)]
    public class UpgradeSO : ScriptableObject
    {
        public UpgradeType UpgradeType;
        public string Title;
        public string Decs;
        public float Mutiply;
    }
}