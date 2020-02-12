using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestRootMotion : MonoBehaviour
{
    public Animator animator;

    public bool useRootPosition = true;
    public bool useRootRotation = true;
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
        if (useRootPosition)
        {
            transform.position += animator.deltaPosition;
        }
        if (useRootRotation)
        {
            transform.rotation *= animator.deltaRotation;
        }
    }
}
