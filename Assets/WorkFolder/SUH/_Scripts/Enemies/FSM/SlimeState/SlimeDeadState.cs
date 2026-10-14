namespace WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState
{
    public class SlimeDeadState : EnemyState
    {
        public override bool IsTerminal => true;
        public SlimeDeadState(AbstractEnemy owner, EnemyStateMachine machine, int animationHash) : base(owner, machine, animationHash) { }
        public override void Enter() { base.Enter(); ((SlimeEnemy)_owner).EnterDeath(); }
    }
}
