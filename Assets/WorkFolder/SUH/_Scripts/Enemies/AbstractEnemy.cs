using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies
{
    public abstract class AbstractEnemy : MonoBehaviour
    {
        [field: SerializeField] public int Damage { get; private set; }
        [field: SerializeField] public int Cooldown { get; private set; }
        [field: SerializeField] public float KnockbackPower { get; private set; }
        
        public float LastAttackTime { get; set; }

        public Collider whatIsTarget;
        public Transform targetTrm = null;

        public bool CanStateChanged { get; protected set; } = true;
        public bool IsDead { get; set; }


        public GameObject TryGetPlayer()
        {
            return GameObject.FindWithTag("Player");
        }
        
        public abstract void AnimationEndTrigger(); //애니메이션 클립이 종료되었을 때 실행한다.
    }
}