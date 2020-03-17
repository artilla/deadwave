using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LHGame.Core;

namespace ARFPS
{
    public class Health : MonoBehaviour
    {

        //[SerializeField] private int m_Health;
        //[SerializeField] private int m_MaxHealth;

        [SerializeField] EventValue m_HealthValue = new EventValue();

        public int Value {
            get { return (int)m_HealthValue.m_Value; }
            set { m_HealthValue.m_Value = value; }
        }
        //public int MaxHealth { get { return m_MaxHealth; } set { m_MaxHealth = value; } }
        //public float HealthPercent { get { return ((float)Value / m_MaxHealth) * 100; } }
        public bool IsAlive { get { return (m_HealthValue.m_Value > 0) ? true : false; } }


        private void Awake()
        {
            //health.Initialize("PlayerHealth");
        }

        public void ApplyHeal(int heal)
        {
            this.ApplyHeal((float)heal);
        }

        public void ApplyHeal(float heal)
        {
            m_HealthValue += (int)heal;
            Debug.Log("m_HealthValue: " + m_HealthValue.m_Value);
        }

        public void ApplyDamage(int damage)
        {
            this.ApplyDamage((float)damage);
        }

        public void ApplyDamage(float damage)
        {
            m_HealthValue -= (int)damage;
            Debug.Log("m_HealthValue: " + m_HealthValue.m_Value);
        }

        public void ApplyDeltaDamage(float amount)
        {
            m_HealthValue.Set(Mathf.Max(m_HealthValue.m_Value - (amount * Time.deltaTime), 0.0f));
        }

        public void Fill(bool update = true)
        {
            m_HealthValue.m_Value = m_HealthValue.m_MaxValue;
            if( update )
            {
                m_HealthValue.Update();
            }
        }
    }
}
