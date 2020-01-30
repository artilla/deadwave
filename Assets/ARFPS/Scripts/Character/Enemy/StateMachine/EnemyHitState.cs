using UnityEngine;
using System.Collections;

namespace ARFPS {
    public class EnemyHitState : EnemyBaseState
    {
        private bool isCalled = false;

        [StateEnterMethod("Base Layer.hit")]
        public void EastEnter()
        {
            Debug.Log("Enter/Hit");
            isCalled = false;
        }

        [StateUpdateMethod("Base Layer.hit")]
        public void EastUpdate()
        {
            //GameInfoScreen.SetInfo("anim", "" + animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            //Debug.Log(animator.parameterCount + ":" + animator.parameters);
            if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1.0f && !isCalled)
            {
                //GameInfoScreen.SetInfo("normalizedTime", "" + animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
                //Debug.Log("time2: " + animator.GetCurrentAnimatorStateInfo(0).normalizedTime); 
                if (handler != null)
                {
                    handler.ChangeState(States.walk);
                    isCalled = true;
                }
            }
        }

        [StateExitMethod("Base Layer.hit")]
        public void ExitStateName()
        {
            //TLog.Log("Exit/Hit " + animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        }

    }    
}

