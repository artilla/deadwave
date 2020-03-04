using UnityEngine;
using System.Collections;

namespace ARFPS {
    public class EnemyIdleState : EnemyBaseState
    {
        private float time = 0.0f;
        private bool isCalled = false;

        [StateEnterMethod("Base Layer.idle")]
        public void EastEnter()
        {
            Debug.Log("Idle/Enter");
            isCalled = false;
            time = Time.time;
        }

        [StateUpdateMethod("Base Layer.idle")]
        public void EastUpdate()
        {
            if (Time.time - time > handler.IdleTime && !isCalled)
            {
                isCalled = true;
                if (handler != null)
                {
                    if (handler.CheckAttack())
                    {
                        handler.ChangeToAttack();
                        //animator.SetTrigger("Attack");
                        //Debug.Log("idle/set attack");

                    }
                    else
                    {
                        if(handler.SetDestination()) {
                            //handler.ChangeState(States.walk);   
                        } else {
                            //handler.ChangeState(States.idle);   
                        }
                        //Debug.Log("idle/set walk");
                    }
                }
            }
        }

        [StateExitMethod("Base Layer.idle")]
        public void ExitStateName()
        {
            //Debug.Log("Idle/Exit");
        }

    }    
}

