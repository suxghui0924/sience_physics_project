namespace WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState
{
    public class SlimeChasePlayerState : EnemyState
    {
        private SlimeEnemy Slime => (SlimeEnemy)_owner;
        public SlimeChasePlayerState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash) : base(owner, machine, animationHash) { }
        public override void Enter() { base.Enter(); Slime.PlayMovement(); }
        public override void Update()
        {
            if (!Slime.SelectPlayer(true)) { _machine.ChangeState(0); return; }
            if (Slime.InAttackRange() && Slime.CanAttack) _machine.ChangeState(2);
        }
        public override void FixedUpdate() { Slime.HopTowardsTarget(); }
    }
}
