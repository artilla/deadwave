using UnityEngine;
using System.Collections;

namespace ARFPS {
    public class EnemyRunState : EnemyBaseState
    {
        bool isCalled = false;
        [StateEnterMethod("Base Layer.run")]
        public void EastEnter()
        {
            Debug.Log("Enter/Run");
            isCalled = false;
            //animator.speed = 2;
            //animator.SetBool("Walk", false);
        }

        [StateUpdateMethod("Base Layer.run")]
        public void EastUpdate()
        {
            if (handler != null)
            {
                handler.SetDestination();
                if (!animator.IsInTransition(0) && handler.CheckAttack())
                {
                    //TLog.Log("set attack");
                    isCalled = true;
                    handler.ChangeToAttack();
                    //animator.SetTrigger("Attack");
                    //animator.SetBool("Attack", true);
                }
            }
        }

        [StateExitMethod("Base Layer.run")]
        public void ExitStateName()
        {
            //TLog.Log("Exit/Walk");
            if (handler != null)
            {
                handler.idleTime = Random.Range(0.0f, 3.0f);
            }
        }

    }    
}

