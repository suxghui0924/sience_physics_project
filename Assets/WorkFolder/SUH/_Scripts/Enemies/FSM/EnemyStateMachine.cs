using System;
using System.Collections.Generic;

namespace WorkFolder.SUH._Scripts.Enemies.FSM
{
    public class EnemyStateMachine
    {
        public EnemyState CurrentState { get; private set; }
        public Dictionary<int, EnemyState> StateDictionary { get; private set; }
        private AbstractEnemy _owner;
        public void Initialize(AbstractEnemy enemy)
        {
            _owner = enemy;
            StateDictionary = new Dictionary<int, EnemyState>();
            CurrentState = null;
        }
        public void ChangeState(int stateIndex, bool forceMode = false)
        {
            if (CurrentState != null && CurrentState.IsTerminal) return;
            if ((!_owner.CanStateChanged || _owner.IsDead) && !forceMode) return;
            if (!StateDictionary.TryGetValue(stateIndex, out var next))
                throw new ArgumentOutOfRangeException(nameof(stateIndex));
            if (CurrentState == next) return;
            CurrentState?.Exit();
            CurrentState = next;
            CurrentState.Enter();
        }
        public void AddState(int stateIndex, EnemyState state) { StateDictionary.Add(stateIndex, state); }
        public void UpdateCurrentState() { CurrentState?.Update(); }
        public void FixedUpdateCurrentState() { CurrentState?.FixedUpdate(); }
        public void AnimationEndTrigger() { CurrentState?.AnimationEndTrigger(); }
    }
}
