using UnityEngine;
using System.Collections;

namespace DeadWave
{

	public class MeleeZoneTrigger : MonoBehaviour
	{
		void OnTriggerEnter(Collider col)
		{
            AIStateMachine machine = col.transform.root.GetComponent<AIStateMachine>();
            //Debug.Log("[ai] [OnTriggerEnter] " + col.transform.root.name);
            if (machine)
            {
                machine.inMeleeRange = true;
            }
        }

		void OnTriggerExit(Collider col)
		{
            //Debug.Log("[ai] [OnTriggerExit] " + col.transform.root.name);
            AIStateMachine machine = col.transform.root.GetComponent<AIStateMachine>();
            if (machine)
            {
                machine.inMeleeRange = false;
            }
        }
	}
}