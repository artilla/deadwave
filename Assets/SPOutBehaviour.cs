using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

public class SPOutBehaviour : StateMachineBehaviour
{
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        Debug.Log("SPOutBehaviour name: " + animator.gameObject.name);
        if ( animator.gameObject.name.Equals("Weapons") || animator.gameObject.name.Equals("Shop"))
        {
            MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0);
        }  
    }
}
