using Unity.Cinemachine;
using UnityEngine;
using WorkFolder.SUH._Scripts.Enemies.FSM;
using WorkFolder.SUH._Scripts.Enemies.FSM.SlimeState;

namespace WorkFolder.SUH._Scripts.Enemies
{
    public enum SlimeEnemyState
    {
        MoveToCore = 0,
        ChasePlayer = 1,
        AttackPlayer = 2,
        Dead = 3
    }

    public class SlimeEnemy : AbstractEnemy
    {
        [field: SerializeField] public EnemyStateMachine _stateMachine { get; protected set; }
        [field: SerializeField] public Vector2 JumpForce { get; protected set; }
            
        protected void Awake()
        {
            _stateMachine = new EnemyStateMachine();
            _stateMachine.Initialize(this);
            _stateMachine.AddState((int)SlimeEnemyState.MoveToCore, new SlimeMoveToCoreState(
                this, _stateMachine, Animator.StringToHash("MOVE")));
            _stateMachine.AddState((int)SlimeEnemyState.ChasePlayer, new SlimeChasePlayerState(
            this, _stateMachine, Animator.StringToHash("CHASE")));
            _stateMachine.AddState((int)SlimeEnemyState.AttackPlayer, new SlimeAttackPlayerState(
                this, _stateMachine, Animator.StringToHash("ATTACK")));
            _stateMachine.AddState((int)SlimeEnemyState.Dead, new SlimeDeadState(
                this, _stateMachine, Animator.StringToHash("DEAD")));
        }

        protected void Start()
        {
            _stateMachine.ChangeState((int)SlimeEnemyState.MoveToCore);
        }

        public override void AnimationEndTrigger()
        {
        }
    }
}