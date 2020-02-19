using UnityEngine;
using System.Collections;

namespace DeadWave
{

	public class MeleeZoneTrigger : MonoBehaviour
	{
		void OnTriggerEnter(Collider col)
		{
            AIStateMachine machine = col.transform.root.GetComponent<AIStateMachine>();
            //Debug.Log("[melee] [OnTriggerEnter] " + machine);
            if (machine)
            {
                machine.inMeleeRange = true;
            }
        }

		void OnTriggerExit(Collider col)
		{
            AIStateMachine machine = col.transform.root.GetComponent<AIStateMachine>();
            if (machine)
            {
                machine.inMeleeRange = false;
            }
        }
	}
}