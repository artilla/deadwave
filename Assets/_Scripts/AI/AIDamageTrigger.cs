using UnityEngine;
using System.Collections;

using ARFPS;

namespace DeadWave
{
	public class AIDamageTrigger : MonoBehaviour
	{
		// Inspector Variables
		[SerializeField] string _parameter = "";
		[SerializeField] int    _bloodParticlesBurstAmount = 10;
		[SerializeField] float  _damageAmount = 0.1f;
		[SerializeField] bool   _doDamageSound = true;
		[SerializeField] bool   _doPainSound = true;

		// Private Variables
		Agent _agent;
        ZombieHandler _zombie;
        bool _mouth;

        bool CanContact()
        {
            if (_animator && (!_zombie || _zombie.CanMakeContact(_mouth))) return true;
            _firstContact = false;
            return false;
        }

        void OnDisable() => _firstContact = false;
		AIStateMachine  _stateMachine = null;
		Animator        _animator = null;

		int _parameterHash = -1;

		//GameSceneManager	_gameSceneManager	= null;
		private bool _firstContact = false;

		void Start()
		{
			// Cache state machine and animator references
			_agent = GetComponentInParent<Agent>();
			_zombie = _agent as ZombieHandler;
            _mouth = _parameter == "Mouth";
            _stateMachine = GetComponentInParent<AIStateMachine>();

			if (_stateMachine != null)
				_animator = _stateMachine.animator;

			// Generate parameter hash for more efficient parameter lookups from the animator
			_parameterHash = Animator.StringToHash(_parameter);
		}

		//void OnCollisionEnter(Collision col)
  //      {
  //          //Debug.Log("[hit] [OnCollisionEnter]");
  //          OnTriggerEnter(col.collider);
		//}

		//void OnCollisionStay(Collision col)
		//{
		//	OnTriggerStay(col.collider);
		//}

		void OnTriggerEnter(Collider col)
		{
            //Debug.Log("[hit] [OnTriggerEnter] name: " + col.name + ", tag " + col.tag);
            if (!CanContact())
                return;

			if (col.gameObject.CompareTag("Player") && _animator.GetFloat(_parameterHash) > 0.9f)
				_firstContact = true;
		}

		void OnTriggerStay(Collider col)
		{
			if (!CanContact())
                return;

			if( _stateMachine.boneControlType != AIBoneControlType.Animated ) {
				return;
            }

			// If this is the player object and our parameter is set for damage
			if (col.gameObject.CompareTag("Player") && _animator.GetFloat(_parameterHash) > 0.9f)
			{
				Dispatcher dispatcher = col.gameObject.GetComponent<Dispatcher>();
                if( dispatcher )
                {
					//dispatcher.Dispatch("TakeDamage", (transform, damage : _damageAmount, damageSound: _doDamageSound && _firstContact, PainSound: _doPainSound));
					// Preserve the prefab's relative contact damage, including weaker limbs.
                    float scale = _agent ? DayRules.ContactScale(_agent.damage) : 1f;
                    dispatcher.Dispatch("TakeDamage", new object[] { transform, _damageAmount * scale, _doDamageSound && _firstContact, _doPainSound });
				}
				_firstContact = false;
			}
		}
	}
}
