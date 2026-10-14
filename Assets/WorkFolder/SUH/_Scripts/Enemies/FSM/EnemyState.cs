using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies.FSM
{
    public abstract class EnemyState
    {
        protected readonly AbstractEnemy _owner;
        protected readonly EnemyStateMachine _machine;
        protected readonly int _animationHash;
        protected bool _endTriggerCall;
        public virtual bool IsTerminal => false;
        protected EnemyState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash)
        { _owner = owner; _machine = machine; _animationHash = animationHash; }
        public virtual void Enter() { _endTriggerCall = false; SetAnimation(true); }
        public virtual void Update() { }
        public virtual void FixedUpdate() { }
        public virtual void Exit() { SetAnimation(false); }
        public virtual void AnimationEndTrigger() { _endTriggerCall = true; }
        private void SetAnimation(bool value)
        {
            var animator = _owner.Animator;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == _animationHash && parameter.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool(_animationHash, value);
        }
    }
}
