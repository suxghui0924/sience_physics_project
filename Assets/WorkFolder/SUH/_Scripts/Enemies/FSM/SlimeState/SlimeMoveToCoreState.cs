namespace WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState
{
    public class SlimeMoveToCoreState : EnemyState
    {
        private SlimeEnemy Slime => (SlimeEnemy)_owner;
        public SlimeMoveToCoreState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash) : base(owner, machine, animationHash) { }
        public override void Enter() { base.Enter(); Slime.SelectCore(); Slime.PlayMovement(); }
        public override void Update()
        {
            if (Slime.SelectPlayer()) { _machine.ChangeState(1); return; }
            Slime.SelectCore();
            if (Slime.InAttackRange() && Slime.CanAttack) _machine.ChangeState(2);
        }
        public override void FixedUpdate() { Slime.HopTowardsTarget(); }
    }
}
