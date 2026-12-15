using System;
using System.Collections;
using System.Collections.Generic;
using BzKovSoft.ActiveRagdoll;
using UnityEngine;

using DeadWave;

public class TestOmniZombie : MonoBehaviour
{
	public int _seeking = 0;
	public bool _feeding = false;
	public bool _crawling = false;
	public int _attackType = 0;
	public float _speed = 0.0f;
	public float _isScreaming = 0.0f;

	public AIStateType _currentStateType;

    [SerializeField] [Range(0.0f, 1.0f)] float _satisfaction = 1.0f;

	[SerializeField] float _depletionRate = 0.1f;

	[SerializeField]
	Rigidbody _ragdollRigid;
	[SerializeField]
	RigidbodyTurnoffType _rigidbodyTurnoffType;

	// Hashes
	private int		_speedHash		=	Animator.StringToHash("Speed");
	private int 	_seekingHash 	= 	Animator.StringToHash("Seeking");
	private int 	_feedingHash	=	Animator.StringToHash("Feeding");
	private int		_attackHash		=	Animator.StringToHash("Attack");
	private int 	_crawlingHash	=	Animator.StringToHash("Crawling");
	private int     _screamingHash	=	Animator.StringToHash("Screaming");
	private int		_screamHash		=	Animator.StringToHash("Scream");
	private int		_hitTriggerHash 		=   Animator.StringToHash("Hit");
	private int		_hitTypeHash			=	Animator.StringToHash("HitType");
	private int		_lowerBodyDamageHash	=   Animator.StringToHash("Lower Body Damage");
	private int		_upperBodyDamageHash	=	Animator.StringToHash("Upper Body Damage");
	private int		_reanimateFromBackHash	=	Animator.StringToHash("Reanimate From Back");
	private int		_reanimateFromFrontHash =   Animator.StringToHash("Reanimate From Front");		
	private int		_stateHash				=	Animator.StringToHash("State");
	private int		_upperBodyLayer			=	-1;
	private int		_lowerBodyLayer			=	-1;

    public Animator _animator;

    // Start is called before the first frame update
    void Start()
    {
		_animator = GetComponent<Animator>();
		//CharacterMovement();
		EnableRigids(false);
		ResolveMainColliders(true);
    }

	private void CharacterMovement()
	{
		// Cache an initialize components
		var _rigidbody = GetComponent<Rigidbody>();
		if (_rigidbody == null)
		{
			Debug.LogError(
				string.Format(
					"CharacterMovement: No 'Rigidbody' found for '{0}' game object.\n" +
					"Please add a 'Rigidbody' component to '{0}' game object",
					name));

			return;
		}

		_rigidbody.useGravity = false;
		_rigidbody.isKinematic = false;
		_rigidbody.freezeRotation = true;

		// Attempt to validate frictionless material

		var aCollider = GetComponent<Collider>();
		if (aCollider == null)
			return;

		var physicMaterial = aCollider.sharedMaterial;
		if (physicMaterial != null)
			return;

		physicMaterial = new PhysicsMaterial("Frictionless")
		{
			dynamicFriction = 0.0f,
			staticFriction = 0.0f,
			bounciness = 0.0f,
			frictionCombine = PhysicsMaterialCombine.Multiply,
			bounceCombine = PhysicsMaterialCombine.Average
		};

		aCollider.material = physicMaterial;

		Debug.LogWarning(
			string.Format(
				"CharacterMovement: No 'PhysicMaterial' found for '{0}'s Collider, a frictionless one has been created and assigned.\n" +
				"Please add a Frictionless 'PhysicMaterial' to '{0}' game object.",
				name));
	}

	private void ResolveMainColliders(bool offCollision)
	{
		var mainCollider = GetComponent<Collider>();
		if (mainCollider == null)
			return;

		var colliders = GetComponentsInChildren<Collider>();
		for (int i = 0; i < colliders.Length; i++)
		{
			var collider = colliders[i];
			if (collider == mainCollider)
				continue;

			Physics.IgnoreCollision(mainCollider, collider, offCollision);
			collider.isTrigger = !offCollision;
		}

	}

	private void EnableRigids(bool enable)
	{
		var rigids = _ragdollRigid.GetComponentsInChildren<Rigidbody>();

		for (int i = 0; i < rigids.Length; i++)
		{
			var rigid = rigids[i];
			if (rigid.transform == transform)
				continue;

			switch (_rigidbodyTurnoffType)
			{
				case RigidbodyTurnoffType.IsKinimatic:
					rigid.isKinematic = !enable;
					break;
				case RigidbodyTurnoffType.DetectCollisions:
					rigid.detectCollisions = enable;
					break;
				case RigidbodyTurnoffType.Full:
					rigid.isKinematic = !enable;
					rigid.detectCollisions = enable;
					break;
				default: throw new InvalidOperationException();
			}
		}

	}

	// Update is called once per frame
	void Update()
    {
		if (_animator != null)
		{
			_animator.SetFloat(_speedHash, _speed);
			_animator.SetBool(_feedingHash, _feeding);
			_animator.SetInteger(_seekingHash, _seeking);
			_animator.SetInteger(_attackHash, _attackType);
			_animator.SetInteger(_stateHash, (int)_currentStateType);

			// Are we screaming or not
			//_isScreaming = IsLayerActive("Cinematic") ? 0.0f : _animator.GetFloat(_screamingHash);

		}

		_satisfaction = Mathf.Max(0, _satisfaction - ((_depletionRate * Time.deltaTime) / 100.0f) * Mathf.Pow(_speed, 3.0f));
	}

    protected virtual void OnAnimatorMove()
    {
        Debug.Log("[OnAnimatorMove] " + transform.position.ToString("F4") + ", " + transform.rotation.ToString("F4"));
        Debug.Log("animator.rootPosition: " + _animator.rootPosition + ", rootRotation: " + _animator.rootRotation);
        Debug.Log("animator.bodyPosition: " + _animator.bodyPosition + ", bodyRotation: " + _animator.bodyRotation);
        Debug.Log("animator.deltaPosition: " + _animator.deltaPosition.ToString("F4") + ", deltaRotation: " + _animator.deltaRotation.ToString("F4"));
        var pos = transform.position + _animator.deltaPosition;
        var rot = transform.rotation * _animator.deltaRotation;
        //transform.position = pos;
        //transform.rotation *= animator.deltaRotation;
        //transform.forward = animator.deltaRotation * transform.forward;
        transform.SetPositionAndRotation(pos, rot);
    }
}
