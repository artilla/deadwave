using UnityEngine;
using System.Collections;

namespace ARFPS {
    public class EnemyDeadState : EnemyBaseState
    {

        [StateEnterMethod("Base Layer.dead")]
        public void EastEnter()
        {
            Debug.Log("Enter/Dead");
            //m_Capsule.enabled = false;
        }

        [StateUpdateMethod("Base Layer.dead")]
        public void EastUpdate()
        {
        }

    }

}
