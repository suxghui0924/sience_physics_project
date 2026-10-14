using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies
{
    // Keep the file's original spelling so existing Unity script GUIDs remain valid.
    public class AnimationEndTrriger : MonoBehaviour
    {
        [SerializeField] private AbstractEnemy owner;
        private void Awake() { if (owner == null) owner = GetComponentInParent<AbstractEnemy>(); }
        public void AnimationEndTrigger() { if (owner != null) owner.AnimationEndTrigger(); }
    }
}
