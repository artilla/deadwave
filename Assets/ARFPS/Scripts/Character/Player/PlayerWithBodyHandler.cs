using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public class PlayerWithBodyHandler : PlayerHandler
    {
        //[SerializeField] private AudioClip m_HitSound;
        //[SerializeField] private AudioClip m_DeadSound;

        private AudioSource m_AudioSource;
        private GameObject m_PainFade;

        // Use this for initialization
        void Start()
        {
            m_AudioSource = GetComponent<AudioSource>();
            m_PainFade = GameObject.FindGameObjectWithTag("PainFade");
        }

        // Update is called once per frame
        void Update()
        {
        }

        //public void OnDamage()
        //{
        //    if (m_AudioSource != null && m_HitSound != null)
        //    {
        //        //m_AudioSource.clip = m_HitSound;
        //        m_AudioSource.PlayOneShot(m_HitSound, 0.5f);
        //    }
        //}
    }
}