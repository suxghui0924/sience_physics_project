using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState
{
    public class SlimeAttackPlayerState : EnemyState
    {
        private SlimeEnemy Slime => (SlimeEnemy)_owner;
        private float enteredAt;
        private bool hit;
        public SlimeAttackPlayerState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash) : base(owner, machine, animationHash) { }
        public override void Enter()
        {
            base.Enter();
            enteredAt = Time.time;
            hit = false;
            Slime.LastAttackTime = enteredAt;
            Slime.StopMoving();
            Slime.PlayAttack();
        }
        public override void Update()
        {
            float elapsed = Time.time - enteredAt;
            if (!hit && elapsed >= Slime.AttackWindup)
            {
                hit = true;
                Slime.DealAttackDamage();
            }
            // An absent animation event must never leave the enemy stuck attacking.
            if (elapsed >= Slime.AttackDuration || (hit && _endTriggerCall))
                _machine.ChangeState(Slime.SelectPlayer(true) ? 1 : 0);
        }
    }
}
