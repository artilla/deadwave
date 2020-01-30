using System.Collections;
using System.Collections.Generic;
using ARFPS;
using UnityEngine;

namespace ARFPS
{
    public class ZombieDogHandler : EnemyHandler
    {
        void OnAnimatorMove()
        {
            Animator animator = GetComponent<Animator>();

            //Debug.Log("Runspeed: " + animator.GetFloat("Runspeed") + ", forward:" + transform.forward);
            if (animator)
            {
                //Debug.Log("animator.deltaPosition: " + animator.deltaPosition + ", forward:" + transform.forward);
                Vector3 newPosition = transform.position;
                newPosition.z += animator.GetFloat("Runspeed") * Time.deltaTime * transform.forward.z ;
                newPosition.x += animator.GetFloat("Runspeed") * Time.deltaTime * transform.forward.x;
                transform.position = newPosition;
                //transform.position = newPosition; // animator.rootPosition;
            }
        }
    }
}
