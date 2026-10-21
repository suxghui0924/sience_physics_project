using UnityEngine;

namespace WorkFolder.SUH._Scripts.UserInterface.Selection
{
    [CreateAssetMenu(menuName = "SO/Upgrade Catalog")]
    public sealed class UpgradeCatalog : ScriptableObject
    {
        public UpgradeSO[] upgrades;
    }
}
