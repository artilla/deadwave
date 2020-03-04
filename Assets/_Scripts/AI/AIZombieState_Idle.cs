using UnityEngine;
using System.Collections;

namespace DeadWave
{
	public class AIZombieState_Idle : AIZombieState
	{
		// Inspector Assigned 
		[SerializeField] Vector2 _idleTimeRange = new Vector2(10.0f, 60.0f);

		// Private
		float _idleTime = 0.0f;
		float _timer    = 0.0f;

		public override AIStateType GetStateType()
		{
			return AIStateType.Idle;
		}

		public override void OnEnterState()
		{
            Debug.Log("[AI] OnEnterState " + this.GetType());
            base.OnEnterState();
			if (_zombieStateMachine == null)
				return;

			// Set Idle Time
            // todo: test
			_idleTime = 5f; // Random.Range(_idleTimeRange.x, _idleTimeRange.y);
			_timer      = 0.0f;

			// Configure State Machine
			_zombieStateMachine.NavAgentControl(true, false);
			_zombieStateMachine.speed = 0;
			_zombieStateMachine.seeking = 0;
			_zombieStateMachine.feeding = false;
			_zombieStateMachine.attackType = 0;
            // idle로 오면 이전 추적을 reset한다
			_zombieStateMachine.ClearTarget();
			// LHSG arise에서 false이기 때문에 
			_zombieStateMachine.TriggerCollider.enabled = true;
        }

        //public override AIStateType OnUpdate()
        //{
        //    if( gameObject.name.Contains("(1)") ) {
        //        _zombieStateMachine.speed = 1;
        //    }
        //    return AIStateType.Idle;
        //}

        public override AIStateType OnUpdate()
        {
            if (_zombieStateMachine == null)
                return AIStateType.Idle;

            //if (gameObject.name.Contains("(1)"))
            //{
            //_zombieStateMachine.speed = 0.1f;
            //return AIStateType.Idle;
            //}

            if (_zombieStateMachine.VisualThreat.type == AITargetType.Visual_Player)
            {
                _zombieStateMachine.SetTarget(_zombieStateMachine.VisualThreat);
                return AIStateType.Pursuit;
            }

            if (_zombieStateMachine.VisualThreat.type == AITargetType.Visual_Light)
            {
                _zombieStateMachine.SetTarget(_zombieStateMachine.VisualThreat);
                return AIStateType.Alerted;
            }

            if (_zombieStateMachine.AudioThreat.type == AITargetType.Audio)
            {
                _zombieStateMachine.SetTarget(_zombieStateMachine.AudioThreat);
                return AIStateType.Alerted;
            }

            if (_zombieStateMachine.VisualThreat.type == AITargetType.Visual_Food)
            {
                _zombieStateMachine.SetTarget(_zombieStateMachine.VisualThreat);
                return AIStateType.Pursuit;
            }

            _timer += Time.deltaTime;

            // Patrol if idle time has been exceeded
            if (_timer > _idleTime)
            {
                if (_zombieStateMachine.navAgent)
                {
                    _zombieStateMachine.navAgent.SetDestination(_zombieStateMachine.GetRandomWaypointPosition(false));
                    _zombieStateMachine.navAgent.isStopped = true;
                }
                return AIStateType.Alerted;
            }

            return AIStateType.Idle;
        }
    }

}