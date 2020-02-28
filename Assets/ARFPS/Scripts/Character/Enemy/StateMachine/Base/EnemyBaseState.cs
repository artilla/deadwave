using UnityEngine;

namespace ARFPS {
    public class EnemyBaseState : MonoBehaviour
    {

        [HideInInspector]
        public GameObject NPC;
        [HideInInspector]
        public Animator animator;
        [HideInInspector]
        public CapsuleCollider m_Capsule;
        [HideInInspector]
        public CharacterHandler handler;

        private void Awake()
        {
            NPC = transform.gameObject;
            animator = NPC.GetComponent<Animator>();
            //m_Capsule = NPC.GetComponent<CapsuleCollider>();
            handler = NPC.GetComponent<CharacterHandler>();
        }
    }

}
