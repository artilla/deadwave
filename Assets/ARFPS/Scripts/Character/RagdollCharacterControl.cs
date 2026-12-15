using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RagdollCharacterControl : MonoBehaviour {

    Animator _animator; // The animator for the character
    CapsuleCollider _capsuleCollider;
    Rigidbody _rigidbody;
    List<Rigidbody> _rigids = new List<Rigidbody>();

    private float colliderHeight;
    bool _onGround = true;
    protected bool _firstAnimatorFrame = true;  // needed for prevent changing position in first animation frame

    protected void Awake()
    {
        _animator = GetComponent<Animator>();
        _capsuleCollider = GetComponentInChildren<CapsuleCollider>();
        _rigidbody = GetComponent<Rigidbody>();

        colliderHeight = _capsuleCollider.height;
        MakeRagdoll();
    }


	// Use this for initialization
	void Start () {
        ActivateRagdoll(false);
    }

	// Update is called once per frame
	void Update () {
		
	}

    private void FixedUpdate()
    {
        ApplyCapsuleHeight();
        //ApplyExtraTurnRotation(currentAnimation);       // this is in addition to root rotation in the animations
        //ConvertMoveInput();             // converts the relative move vector into local turn & fwd values

        //// control and velocity handling is different when grounded and airborne:
        //if (_onGround)
        //    HandleGroundedVelocities(currentAnimation);
        //else
            //HandleAirborneVelocities();

        UpdateAnimator(); // send input and other state parameters to the animator
    }

    private void MakeRagdoll() 
    {
        //Get all the rigid bodies that belong to the ragdoll
        Rigidbody[] rigidBodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody rigid in rigidBodies)
        {
            if (rigid.transform == transform)
                continue;

            _rigids.Add(rigid);
        }
    }

    private void ActivateRagdoll(bool activate)
    {
        foreach (var rigid in _rigids)
        {
            rigid.isKinematic = false;
            rigid.useGravity = false;
            Collider partColider = rigid.GetComponent<Collider>();
            partColider.isTrigger = false;
            //partColider.isTrigger = !activate;
            //if (activate)
            //{
            //    rigid.isKinematic = false;
            //    rigid.useGravity = false;
            //} else
            //{
            //    rigid.useGravity = true;
            //    rigid.isKinematic = true;
            //}
        }
    }

    protected void ApplyCapsuleHeight()
    {
        float capsuleY = colliderHeight;
        _capsuleCollider.height = capsuleY;
        var c = _capsuleCollider.center;
        c.y = capsuleY / 2f;
        _capsuleCollider.center = c;
    }

    private void UpdateAnimator()
    {
        // Here we tell the animator what to do based on the current states and inputs.

        // update the animator parameters
        //_animator.SetFloat(_animatorForward, _forwardAmount, 0.1f, Time.deltaTime);
        //_animator.SetFloat(_animatorTurn, _turnAmount, 0.1f, Time.deltaTime);
        //_animator.SetBool(_animatorOnGround, _onGround);
        //if (!_onGround) // if flying
        //{
        //    _animator.SetFloat(_animatorJump, CharacterVelocity.y);
        //}
        //else
        //{
        //    // calculate which leg is behind, so as to leave that leg trailing in the jump animation
        //    // (This code is reliant on the specific run cycle offset in our animations,
        //    // and assumes one leg passes the other at the normalized clip times of 0.0 and 0.5)
        //    float runCycle = Mathf.Repeat(
        //            _animator.GetCurrentAnimatorStateInfo(0).normalizedTime + RunCycleLegOffset, 1);

        //    float jumpLeg = (runCycle < 0.5f ? 1 : -1) * _forwardAmount;
        //    _animator.SetFloat(_animatorJumpLeg, jumpLeg);
        //}
    }

    protected void UpdatePlayerPosition(Vector3 deltaPos)
    {
        Debug.Log("deltaPos: " + deltaPos);
        Vector3 finalVelocity = deltaPos / Time.deltaTime;
        //if (!_jumpPressed)
        //{
        finalVelocity.y = _rigidbody.linearVelocity.y;
        //}
        //else
        //{
        //    _jumpStartedTime = Time.time;
        //}
        //_airVelocity = finalVelocity;       // i need this to correctly detect player velocity in air mode
        _rigidbody.linearVelocity = finalVelocity;
    }

    #region Ground Check

    /// <summary>
    /// every FixedUpdate _groundChecker resets to false,
    /// and if collision with ground found till next FixedUpdate,
    /// the character on a ground
    /// </summary>
    bool _groundChecker;
    float _jumpStartedTime;

    void ProccessOnCollisionOccured(Collision collision)
    {
        // if collision comes from botton, that means
        // that character on the ground
        float charBottom =
            transform.position.y +
            _capsuleCollider.center.y - _capsuleCollider.height / 2 +
            _capsuleCollider.radius * 0.8f;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.point.y < charBottom && !contact.otherCollider.transform.IsChildOf(transform))
            {
                _groundChecker = true;
                Debug.DrawRay(contact.point, contact.normal, Color.blue);
                break;
            }
        }
    }

    void OnCollisionStay(Collision collision)
    {
        ProccessOnCollisionOccured(collision);
    }

    void OnCollisionEnter(Collision collision)
    {
        ProccessOnCollisionOccured(collision);
    }

    protected bool PlayerTouchGound()
    {
        bool grounded = _groundChecker;
        _groundChecker = false;
        // if the character is on the ground and
        // half of second was passed, return true
        return grounded & (_jumpStartedTime + 0.5f < Time.time);
    }

    //void OnAnimatorMove()
    //{
    //    Debug.Log("OnAnimatorMove: " + _animator.deltaPosition);
    //    if (Time.deltaTime < Mathf.Epsilon)
    //        return;

    //    Vector3 deltaPos = Vector3.zero;
    //    Vector3 deltaGravity = Physics.gravity * Time.deltaTime;
    //    //_airVelocity += deltaGravity;

    //    if (_onGround)
    //    {
    //        deltaPos = _animator.deltaPosition;
    //        deltaPos.y -= 5f * Time.deltaTime;
    //    }
    //    //else
    //    //{
    //    //    deltaPos = _airVelocity * Time.deltaTime;
    //    //}

    //    if (_firstAnimatorFrame)
    //    {
    //        // if Animator just started, Animator move character
    //        // so you need to zeroing movement
    //        deltaPos = new Vector3(0f, deltaPos.y, 0f);
    //        _firstAnimatorFrame = false;
    //    }

    //    UpdatePlayerPosition(deltaPos);

    //    // apply animator rotation
    //    transform.rotation *= _animator.deltaRotation;
    //    //_jumpPressed = false;
    //}
    #endregion


}
