using UnityEngine;
using UnityEngine.XR.ARFoundation;
using DarkTonic.PoolBoss;

namespace ARFPS
{


    /*
     * AI를 가진 애들??   
     */
    public class Agent : Dispatcher
    {
        protected IAgentManager m_Manager;

        public int      type;
        public int      score;
        public int      damage; // demage to Opponent
        public ARAnchor anchor;

        private Vector3 origin;

        protected override void Awake()
        {
            base.Awake();
            m_Manager = Binder<IAgentManager>.Bind();
            //Debug.Log("m_Manager Bind:" + m_Manager);
        }

        //protected virtual void Start()
        //{
        //    // Awake 가 Initialize 보다 먼저 호출됨 
        //    //Debug.Log("[Start] m_Manager: " + m_Manager);
        //    //m_Manager?.OnCreated?.Invoke(this);
        //    //Store.Get("Agent").dispatch("OnCreat3ed");
        //    //AgentStore.dispatch("OnCreat3ed");
        //}

        protected virtual void OnDestroy()
        {
            Binder<IAgentManager>.Unbind();
        }

        // Awake 가 Initialize 보다 먼저 호출됨 
        public virtual void Initialize()
        {
            // save position for reset
            origin = transform.position;
            m_Manager?.OnCreated?.Invoke(this);
            //Debug.Log("[Initialize] manager: " + manager);
            //if (manager != null)
            //{
            //if (m_Manager.GetPlayer() != null)
            //{
            //    transform.LookAt(m_Manager.GetPlayer().transform.position);
            //}
            //}

        }

        public virtual void Uninitialize(bool self = false)
        {
            // Pool을 사용하면 OnDestroy가 호출되지 않는다
            //Debug.Log("[agent] Uninitialize manager: " + m_Manager + ", OnDestroyed:  " + m_Manager.OnDestroyed);
            if( !self ) {
                m_Manager.OnDestroyed.Invoke(this);
            }
        }

        public virtual void Reset()
        {
            transform.position = new Vector3(origin.x, transform.position.y, origin.z);
        }

        public void KillSelf()
        {
            Uninitialize(true);
            PoolBoss.Despawn(transform.root);
        }
    }
}


