using UnityEngine;
using System.Collections;

namespace DeadWave
{

	public class AIZombieState_Attack : AIZombieState
	{
		// Inspector Assigned
		[SerializeField] [Range(0, 10)] float _speed = 0.0f;
		[SerializeField] float _stoppingDistance = 1.0f;
		[SerializeField] float _slerpSpeed = 5.0f;

		// Mandatory Overrides
		public override AIStateType GetStateType() { return AIStateType.Attack; }

		// Default Handlers
		public override void OnEnterState()
		{
            Debug.Log("[AI] OnEnterState " + this.GetType());

            base.OnEnterState();
			if (_zombieStateMachine == null)
				return;

			// Configure State Machine
			_zombieStateMachine.NavAgentControl(true, false);
			_zombieStateMachine.seeking = 0;
			_zombieStateMachine.feeding = false;
			_zombieStateMachine.attackType = Random.Range(1, 100); ;
			_zombieStateMachine.speed = _speed;

		}

		public override void OnExitState()
		{
			_zombieStateMachine.attackType = 0;
		}

		public override AIStateType OnUpdate()
		{
			Vector3 targetPos;
			Quaternion newRot;

            if( _pause )
            {
				return AIStateType.Attack;
			}

			if (Vector3.Distance(_zombieStateMachine.transform.position, _zombieStateMachine.targetPosition) < _stoppingDistance)
				_zombieStateMachine.speed = 0;
			else
				_zombieStateMachine.speed = _speed;

			// Do we have a visual threat that is the player
			if (_zombieStateMachine.VisualThreat.type == AITargetType.Visual_Player)
			{
				// Set new target
				_zombieStateMachine.SetTarget(_stateMachine.VisualThreat);

				// If we are not in melee range any more than fo back to pursuit mode
				if (!_zombieStateMachine.inMeleeRange) return AIStateType.Pursuit;

				if (!_zombieStateMachine.useRootRotation)
				{
					// Keep the zombie facing the player at all times
					targetPos = _zombieStateMachine.targetPosition;
					targetPos.y = _zombieStateMachine.transform.position.y;
					newRot = Quaternion.LookRotation(targetPos - _zombieStateMachine.transform.position);
					_zombieStateMachine.transform.rotation = Quaternion.Slerp(_zombieStateMachine.transform.rotation, newRot, Time.deltaTime * _slerpSpeed);
				}

				_zombieStateMachine.attackType = Random.Range(1, 100);

				return AIStateType.Attack;
			}

			// PLayer has stepped outside out FOV or hidden so face in his/her direction and then
			// drop back to Alerted mode to give the AI a chance to re-aquire target
			if (!_zombieStateMachine.useRootRotation)
			{
				targetPos = _zombieStateMachine.targetPosition;
				targetPos.y = _zombieStateMachine.transform.position.y;
				newRot = Quaternion.LookRotation(targetPos - _zombieStateMachine.transform.position);
				_zombieStateMachine.transform.rotation = newRot;
			}

			// Stay in Patrol State
			return AIStateType.Alerted;
		}

		public AIStateType OnUpdate1()
		{
			Vector3 targetPos;
			Quaternion newRot;

			if (Vector3.Distance(_zombieStateMachine.transform.position, _zombieStateMachine.targetPosition) < _stoppingDistance)
				_zombieStateMachine.speed = 0;
			else
				_zombieStateMachine.speed = _speed;

			//Debug.Log("[ai] VisualThreat.type: " + _zombieStateMachine.VisualThreat.type + ", inMeleeRange: " + _zombieStateMachine.inMeleeRange + ", distance: " + Vector3.Distance(_zombieStateMachine.transform.position, _zombieStateMachine.targetPosition));
			// Do we have a visual threat that is the player
			if (_zombieStateMachine.VisualThreat.type == AITargetType.Visual_Player)
			{
				// Set new target
				_zombieStateMachine.SetTarget(_stateMachine.VisualThreat);

				// If we are not in melee range any more than fo back to pursuit mode
				if (!_zombieStateMachine.inMeleeRange) return AIStateType.Pursuit;

				if (!_zombieStateMachine.useRootRotation)
				{
					// Keep the zombie facing the player at all times
					targetPos = _zombieStateMachine.targetPosition;
					targetPos.y = _zombieStateMachine.transform.position.y;
					newRot = Quaternion.LookRotation(targetPos - _zombieStateMachine.transform.position);
					_zombieStateMachine.transform.rotation = Quaternion.Slerp(_zombieStateMachine.transform.rotation, newRot, Time.deltaTime * _slerpSpeed);
				}

				_zombieStateMachine.attackType = 30; // Random.Range(1, 100);

				return AIStateType.Attack;
			}

			// PLayer has stepped outside out FOV or hidden so face in his/her direction and then
			// drop back to Alerted mode to give the AI a chance to re-aquire target
			if (!_zombieStateMachine.useRootRotation)
			{
				targetPos = _zombieStateMachine.targetPosition;
				targetPos.y = _zombieStateMachine.transform.position.y;
				newRot = Quaternion.LookRotation(targetPos - _zombieStateMachine.transform.position);
				_zombieStateMachine.transform.rotation = newRot;
			}

            //_zombieStateMachine.attackType = 30; // Random.Range(1, 100);
            //return AIStateType.Attack;
            // Stay in Patrol State
            return AIStateType.Alerted;
        }
	}

}