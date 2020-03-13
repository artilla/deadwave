using UnityEngine;
using System.Collections;

namespace DeadWave
{
	public class AISensor : MonoBehaviour
	{
		// Private
		private AIStateMachine _parentStateMachine = null;
		public AIStateMachine parentStateMachine { set { _parentStateMachine = value; } }


        // AI Trigger(AI Senor) <--->   Player
        //                              Video Aggravator
        //                              Audio Aggravator : Sound Emiiter
        //                              AI Trigger : LeftHand, RightHand, MouthTrigger 
		void OnTriggerEnter(Collider col)
		{
            //Debug.Log("[AI] OnTriggerEnter root.tag: " + col.transform.root.tag + ", layer: " + col.gameObject.layer + ", name: " + col.gameObject.name);
            if (_parentStateMachine != null)
            {
				// AIZombieState.OnTriggerEvent();
				_parentStateMachine.OnTriggerEvent(AITriggerEventType.Enter, col);
			}
		}

        void OnTriggerStay(Collider col)
        {
            if (_parentStateMachine != null)
                _parentStateMachine.OnTriggerEvent(AITriggerEventType.Stay, col);
        }

        void OnTriggerExit(Collider col)
		{
			//Debug.Log("[AI] OnTriggerExit root.tag: " + col.transform.root.tag);
			if (_parentStateMachine != null)
				_parentStateMachine.OnTriggerEvent(AITriggerEventType.Exit, col);
		}

	}
}
