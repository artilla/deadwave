using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

public class SPInBehaviour : StateMachineBehaviour
{
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        Debug.Log("SPInBehaviour name: " + animator.gameObject.name + ", length:" + stateInfo.length);
        if ( animator.gameObject.name.Equals("Weapons"))
        {
            MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, stateInfo.length*2);
        }  
    }
}
