using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Enemies.FSM
{
    public class EnemyStateMachine : MonoBehaviour
    {
        public EnemyState CurrentState { get; private set; }
        public Dictionary<int, EnemyState> StateDictionary;

        private AbstractEnemy _owner;

        public void Initialize(AbstractEnemy enemy)
        {
            _owner = enemy;
            StateDictionary = new Dictionary<int, EnemyState>();
        }
        
        public void ChangeState(int stateIndex, bool forceMode = false)
        {
            if (!_owner.CanStateChanged && !forceMode) return; 
            if (_owner.IsDead) return;

            CurrentState?.Exit();
            CurrentState = StateDictionary[stateIndex];
            CurrentState.Enter();
        }

        public void AddState(int stateIndex, EnemyState state)
        {
            StateDictionary.Add(stateIndex, state);
        }
        
        public void UpdateCurrentState()
        {
            CurrentState?.Update();
        }
    }
}