namespace WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState
{
    public class SlimeMoveToCoreState : EnemyState
    {
        private SlimeEnemy Slime => (SlimeEnemy)_owner;
        public SlimeMoveToCoreState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash) : base(owner, machine, animationHash) { }
        public override void Enter() { base.Enter(); Slime.SelectCore(); Slime.PlayMovement(); }
        public override void Update()
        {
            // The core is the default objective. A slime only changes to player
            // pursuit after OnAttacked explicitly provokes it; proximity alone
            // must not pull every spawn away from the core.
            Slime.SelectCore();
            if (Slime.InAttackRange() && Slime.CanAttack) _machine.ChangeState(2);
        }
        public override void FixedUpdate() { Slime.HopTowardsTarget(); }
    }
}
