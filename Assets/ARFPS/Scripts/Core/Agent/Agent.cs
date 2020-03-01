using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARFPS {


    /*
     * AI를 가진 애들??   
     */   
    public class Agent : Dispatcher
    {
        protected IAgentManager m_Manager;

        public int type;
        public int score;
        public int demage; // demage to Opponent
        public ARAnchor anchor;

        protected override void Awake()
        {
            base.Awake();
            m_Manager = Binder<IAgentManager>.Bind();
            //Debug.Log("m_Manager Bind:" + m_Manager);
        }

        protected virtual void Start()
        {
            // Awake 가 Initialize 보다 먼저 호출됨 
            //Debug.Log("[Start] m_Manager: " + m_Manager);
            m_Manager?.OnCreated?.Invoke(this);
            //Store.Get("Agent").dispatch("OnCreat3ed");
            //AgentStore.dispatch("OnCreat3ed");
        }


        protected virtual void OnDestroy()
        {
            m_Manager?.OnDestroyed?.Invoke(this);
            Binder<IAgentManager>.Unbind();
        }

        // Awake 가 Initialize 보다 먼저 호출됨 
        public virtual void Initialize()
        {
            //Debug.Log("[Initialize] manager: " + manager);
            //if (manager != null)
            //{
            //if (m_Manager.GetPlayer() != null)
            //{
            //    transform.LookAt(m_Manager.GetPlayer().transform.position);
            //}
            //}

        }

        public virtual void Uninitialize()
        {

        }

        public void KillSelf()
        {
            Destroy(transform.root.gameObject);
        }
    }
}


