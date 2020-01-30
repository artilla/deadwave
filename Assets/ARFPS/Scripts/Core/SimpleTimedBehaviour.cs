using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
	public class SimpleTimedBehaviour : MonoBehaviour
	{
        Action m_Callback;

        float m_Time, m_CurrentTime;
        bool repeating = false;
        bool active = false;

        protected void StartTimer(float newTime, Action onElapsed = null, bool repeating = false,  bool immediately = false)
        {
            SetTime(newTime);
            if (immediately)
            {
                m_CurrentTime = newTime;
            }
            else
            {
                m_CurrentTime = 0f;
            }
            m_Callback += onElapsed;
            this.repeating = repeating;
            this.active = true;
        }

        protected void ResumeTimer(Timer timer)
		{
            this.active = true;
		}

		protected void PauseTimer()
		{
            this.active = false;
		}

        protected bool AssessTime(float deltaTime)
        {
            m_CurrentTime += deltaTime;
            if (m_CurrentTime >= m_Time)
            {
                FireEvent();
                return true;
            }
            return false;
        }

        public void Reset()
        {
            m_CurrentTime = 0;
        }

        public void FireEvent()
        {
            m_Callback.Invoke();
        }

        public void SetTime(float newTime)
        {
            m_Time = newTime;

            if (newTime <= 0)
            {
                m_Time = 0.1f;
            }
        }

        protected virtual void Update()
		{
            if( this.active && this.AssessTime(Time.deltaTime))
            {
                if (repeating)
                {
                    Reset();
                }
            }
        }
	}
}