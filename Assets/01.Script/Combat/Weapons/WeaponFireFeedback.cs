using UnityEngine;

namespace ProjectOverlook.Combat.Weapons
{
    public abstract class WeaponFireFeedback : MonoBehaviour
    {
        public abstract void Play(WeaponFireProfile profile);
    }
}
