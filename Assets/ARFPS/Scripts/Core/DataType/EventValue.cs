using System;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

namespace LHGame.Core
{
    [Serializable]
    public class EventValue
    {
        public string m_Name;
        public float m_Value;
        // for slider
        public float m_MaxValue = 100;
        public float m_MinValue = 0;

        public float Percent { get { return ((float)m_Value / (m_MaxValue - m_MinValue) * 100); } }

        public EventValue()
        {

        }

        public EventValue(string name, float value)
        {
            this.m_Name = name;
            this.m_Value = value;
        }

        public void Initialize(string name)
        {
            this.m_Name = name;
        }

        public static EventValue operator +(EventValue left, float right) {
            left.m_Value += right;
            if (left.m_Value > left.m_MaxValue)
            {
                left.m_Value = left.m_MaxValue;
            }
            MessageDispatcher.SendMessage(null, left.m_Name, left.m_Value, 0);
            return left;
        }

        public static EventValue operator -(EventValue left, float right)
        {
            left.m_Value -= right;
            if(left.m_Value < left.m_MinValue)
            {
                left.m_Value = left.m_MinValue;
            }
            //Debug.Log("EventValue: " + left.m_Name + ", " + left.m_Value);
            MessageDispatcher.SendMessage(null, left.m_Name, left.m_Value, 0);
            return left;
        }

        public void Set(float value)
        {
            this.m_Value = value;
            Update();
        }

        public void Update()
        {
            MessageDispatcher.SendMessage(null, m_Name, m_Value, 0);
        }
    }
}
