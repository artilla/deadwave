using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public abstract class WeaponHandler : MonoBehaviour
    {
        public WeaponID m_WeaponID;

        private Dispatcher owner;
        public Dispatcher Owner
        {
            get => owner;
            set => owner = value;
        }

        protected abstract void TakeOut();
        //{
        //    Debug.Log("[WeaponHandler/TakeOut]");
        //}

        protected abstract void TakeIn();
        //{
        //    Debug.Log("[WeaponHandler/TakeIn]");
        //}

        public void ActivateTakeOut()
        {
            gameObject.SetActive(true);
            TakeOut();
        }

        public void Deactivate()
        {
            //TakeIn();
            //gameObject.SetActive(false);
            StartCoroutine(Retract());
        }

        IEnumerator Retract()
        {
            TakeIn();
            yield return new WaitForSeconds(0.5f);
            gameObject.SetActive(false);
        }

        void Update()
        {
        }
    }

}