using System;
using System.Collections;
using System.Collections.Generic;
using LHGame.Core;
using MoreMountains.NiceVibrations;
using UnityEngine;

namespace ARFPS
{
    public abstract class WeaponHandler : MonoBehaviour
    {
        public ItemID       m_WeaponID;

        public float        force = 500f;
        public float        damage = 50f;
        public float        range = 100f;
        public int          soundRadius = 1;

        public EventValue   m_Ammo        = new EventValue("Ammo", 200);
        public EventValue   m_CurrentAmmo = new EventValue("CurrentAmmo", 20);
        public int          ClipSize = 20;

        protected Animation myanimation;
        private Dispatcher  _owner;
        private int         _remainBullets;

        public int Bullets
        {
            get { return _remainBullets;  }
            set { _remainBullets = value; }
        }

        public Dispatcher Owner
        {
            get => _owner;
            set => _owner = value;
        }

        public void ReserveClip(PlayerInventory inventory)
        {
            inventory.SetWeaponAmmo(m_WeaponID.RefId, m_CurrentAmmo.m_Value, true);
            _remainBullets = (int)m_CurrentAmmo.m_Value;
            m_CurrentAmmo.m_Value = 0;
        }

        public void RestoreClip(PlayerInventory inventory)
        {
            m_Ammo.m_Value = inventory.GetWeaponAmmo(m_WeaponID.RefId);
            if (m_CurrentAmmo.m_Value == 0)
            {
                int clip = _remainBullets;
                if (_remainBullets == 0) {
                    clip = ClipSize;
                }
                m_CurrentAmmo.Set(0 + (Mathf.Clamp(clip, clip, m_Ammo.m_Value)));
                m_Ammo -= Mathf.Clamp(clip, clip, m_Ammo.m_Value);

                inventory.UpdateCurrentWeaponAmmo(m_Ammo.m_Value);
            }
        }

        protected abstract void TakeOut();
        //{
        //    Debug.Log("[WeaponHandler/TakeOut]");
        //}

        protected abstract IEnumerator TakeIn();
        //{
        //    Debug.Log("[WeaponHandler/TakeIn]");
        //}

        public void ActivateTakeOut()
        {
            gameObject.SetActive(true);
            StartCoroutine(Extract());
        }

        public IEnumerator Deactivate()
        {
            //Retract();
            // reloading 중에 take in 하면 오류 발생
            if (myanimation.isPlaying) {
                yield return new WaitForSeconds(myanimation.clip.length);
            }
            yield return TakeIn();
            gameObject.SetActive(false);
        }

        IEnumerator Extract()
        {
            if (myanimation.isPlaying) {
                yield return new WaitForSeconds(myanimation.clip.length);
            }
            TakeOut();
        }

        //IEnumerator Retract()
        //{
        //    // reloading 중에 take in 하면 오류 발생
        //    if (myanimation.isPlaying) {
        //        yield return new WaitForSeconds(myanimation.clip.length);
        //    }
        //    yield return TakeIn();
        //    gameObject.SetActive(false);
        //}

        public virtual void TriggerLightImpact()
        {
            MMVibrationManager.Haptic(HapticTypes.LightImpact);
        }

        public virtual void TriggerMediumImpact()
        {
            MMVibrationManager.Haptic(HapticTypes.MediumImpact);
        }

        public virtual void TriggerHeavyImpact()
        {
            MMVibrationManager.Haptic(HapticTypes.HeavyImpact);
        }
    }

}