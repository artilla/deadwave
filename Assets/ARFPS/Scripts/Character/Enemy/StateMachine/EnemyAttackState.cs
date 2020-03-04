using UnityEngine;
using System.Collections;
using System;

namespace ARFPS {
    public class EnemyAttackState : EnemyBaseState
    {
        bool isCalled = false;
        public float attackTimeOffset = 0.1f;
        public AudioClip[] AudioClips;
        
        private void Reset()
        {
            isCalled = false;
        }

        [StateEnterMethod("Base Layer.attack")]
        public void AttackEnter()
        {
            Debug.Log("[Attack] Enter");
            Reset();
        }

        [StateUpdateMethod("Base Layer.attack")]
        public void EastUpdate()
        {
            if (handler != null)
            {
                if (!animator.IsInTransition(0))
                {
                    handler.SetDestination();
                    double delta = animator.GetCurrentAnimatorStateInfo(0).normalizedTime - Math.Floor(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
                    if (delta >= attackTimeOffset && !isCalled)
                    {
                        isCalled = true;
                        handler.Attack();
                    }
                    // Debug.Log("[Attack] " + animator.GetCurrentAnimatorStateInfo(0).normalizedTime + " : " + animator.IsInTransition(0) + " : " + isCalled);
                    if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 0.99f)
                    {
                        if (handler.CheckAttack())
                        {
                            // Debug.Log("[Attack] SetTrigger");
                            handler.ChangeToAttack(true);
                            //animator.Play("attack", 0, 0f);
                            isCalled = false;
                        }
                        else
                        {
                            //handler.ChangeState(States.idle);
                        }
                    }
                }
                else
                {
                    Reset();
                }
            }
            //GameInfoScreen.SetInfo("normalizedTime", animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        }

        [StateExitMethod("Base Layer.attack")]
        public void ExitStateName()
        {
            Debug.Log("[Attack] Exit");
            if (handler != null)
            {
                handler.IdleTime = 0.1f;
            }

        }

    }

}
