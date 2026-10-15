using System.Linq;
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

            // SlimeMonster uses one integer State parameter (0: Walk, 1: Attack,
            // 2: Hit, 3: Dead). Keep the FSM and Animator contract in sync even
            // when the state does not expose the old bool parameter.
            if (value && animator.parameters.Any(parameter =>
                    parameter.nameHash == Animator.StringToHash("State") &&
                    parameter.type == AnimatorControllerParameterType.Int))
            {
                int state = _animationHash == Animator.StringToHash("ATTACK") ? 1 :
                            _animationHash == Animator.StringToHash("DEAD") ? 3 : 0;
                animator.SetInteger("State", state);
                return;
            }

            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == _animationHash && parameter.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool(_animationHash, value);
        }
    }
}
