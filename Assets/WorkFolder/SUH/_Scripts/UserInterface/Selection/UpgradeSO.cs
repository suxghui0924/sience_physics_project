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
        public string Unit = "%";
        public string EffectLabel;
        public string DescribeEffect(float scale)
        {
            string sign = UpgradeType == UpgradeType.RechargeCooldown ? "-" : "+";
            return $"{EffectLabel} {sign}{Mutiply * scale:0.##}{Unit}";
        }
        public string Describe(float scale)
        {
            return $"{Decs}\n\n{DescribeEffect(scale)}";
        }
    }
}
