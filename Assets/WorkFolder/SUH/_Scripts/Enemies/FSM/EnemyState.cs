using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies.FSM
{
    public abstract class EnemyState : MonoBehaviour
    {
        protected AbstractEnemy _owner;
        protected EnemyStateMachine _machine;

        protected int _animationHash;
        protected bool _endTriggerCall;

        public EnemyState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash)
        {
            _owner = owner;
            _machine = machine;
            _animationHash = animationHash;
        }

        public virtual void Enter()
        {
            
        }

        public virtual void Update()
        {
            
        }

        public virtual void Exit()
        {
            
        }
    }
}