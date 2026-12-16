using UnityEngine;
using System.Collections;
using System;

namespace DeadWave
{
	public enum RiseType
	{
        None = 0,
		Arise_2 = 1,
		Arise_3,
		Arise_4,
		ReanimateFromBack,
		ReanimateFromFront,
	}

	public class AIZombieState_Rise : AIZombieState
	{
		// Inspector Assigned
		[SerializeField] RiseType _riseType = RiseType.None;

		private int _riseLayerIndex         = -1;
		private int _reanimateFromBackHash  = Animator.StringToHash("Reanimate From Back");
		private int _reanimateFromFrontHash = Animator.StringToHash("Reanimate From Front");
		private int _riseHash               = Animator.StringToHash("RiseType");

		// Mandatory Overrides
		public override AIStateType GetStateType() { return AIStateType.Rise; }
		public override void        OnEnterState()
		{
            //Debug.Log("[AI] OnEnterState " + this.GetType());

            base.OnEnterState();
			if (_zombieStateMachine == null)
				return;

			var animator = _zombieStateMachine.animator;
			_riseLayerIndex = animator && animator.runtimeAnimatorController
				? animator.GetLayerIndex("Cinematic") : -1;
			if (_riseLayerIndex < 0) return;

			// Configure State Machine
			_zombieStateMachine.NavAgentControl(false, false);
			_zombieStateMachine.speed = 0;
			_zombieStateMachine.seeking = 0;
			_zombieStateMachine.feeding = false;
			_zombieStateMachine.attackType = 0;
			_zombieStateMachine.ClearTarget();

			// LHSG
			_zombieStateMachine.TriggerCollider.enabled = false;

			if ( _riseType == RiseType.None ) {
				_riseType = (RiseType)UnityEngine.Random.Range(1, Enum.GetNames(typeof(RiseType)).Length);

			}
			//Debug.Log("[ai] _riseType: " + _riseType);
			switch (_riseType)
			{
				case RiseType.ReanimateFromBack:
					_zombieStateMachine.animator.SetTrigger(_reanimateFromBackHash);
					break;
				case RiseType.ReanimateFromFront:
					_zombieStateMachine.animator.SetTrigger(_reanimateFromFrontHash);
					break;
				default:
					_zombieStateMachine.animator.SetInteger(_riseHash, (int)_riseType);
					break;
			}
			_zombieStateMachine.SetLayerActive("Base Layer", false);
		}

		public override void OnExitState()
		{
			_riseType = RiseType.None;
			if (_riseLayerIndex < 0) return;
			_zombieStateMachine.animator.SetInteger(_riseHash, (int)_riseType);
			_zombieStateMachine.SetLayerActive("Base Layer", true);
		}

		public override AIStateType OnUpdate()
		{
            var animator = _zombieStateMachine.animator;
            if (_riseLayerIndex < 0 || !animator || _riseLayerIndex >= animator.layerCount ||
                animator.GetCurrentAnimatorStateInfo(_riseLayerIndex).normalizedTime >= 0.99f)
            {
				return AIStateType.Idle;
			} 
			return AIStateType.Rise;
		}

		public override void OnAnimatorIKUpdated()
		{
		}
	}

}