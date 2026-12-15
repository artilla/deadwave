using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestOnAnimatorMove : MonoBehaviour
{
    public Animator _animator;
    public Rigidbody _rigidbody;

    // Start is called before the first frame update
    void Start()
    {
        _animator = GetComponent<Animator>();
        _rigidbody = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnAnimatorMove()
    {
        if( Time.deltaTime > Mathf.Epsilon )
        {
            //transform.position += (_animator.deltaPosition);
            _rigidbody.linearVelocity = (_animator.deltaPosition / Time.deltaTime);
            //transform.rotation = (_animator.deltaRotation);
        }
    }
}
