using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestOmniZombie : MonoBehaviour
{
    public Animator animator;

    // Start is called before the first frame update
    void Start()
    {
        animator = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    protected virtual void OnAnimatorMove()
    {
        Debug.Log("[OnAnimatorMove] " + transform.position.ToString("F4") + ", " + transform.rotation.ToString("F4"));
        Debug.Log("animator.rootPosition: " + animator.rootPosition + ", rootRotation: " + animator.rootRotation);
        Debug.Log("animator.bodyPosition: " + animator.bodyPosition + ", bodyRotation: " + animator.bodyRotation);
        Debug.Log("animator.deltaPosition: " + animator.deltaPosition.ToString("F4") + ", deltaRotation: " + animator.deltaRotation.ToString("F4"));
        var pos = transform.position + animator.deltaPosition;
        var rot = transform.rotation * animator.deltaRotation;
        //transform.position = pos;
        //transform.rotation *= animator.deltaRotation;
        //transform.forward = animator.deltaRotation * transform.forward;
        transform.SetPositionAndRotation(pos, rot);
    }
}
