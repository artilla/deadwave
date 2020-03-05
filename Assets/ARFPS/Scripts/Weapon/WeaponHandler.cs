using System;
using System.Collections;
using System.Collections.Generic;
using LHGame.Core;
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

        private bool        _deactivating = false;
        private Dispatcher  _owner;

        public bool deactivating
        {
            get { return _deactivating;  }
        }

        public Dispatcher Owner
        {
            get => _owner;
            set => _owner = value;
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
            _deactivating = true;
            StartCoroutine(Retract());
        }

        IEnumerator Retract()
        {
            TakeIn();
            yield return new WaitForSeconds(0.5f);
            gameObject.SetActive(false);
            _deactivating = false;
        }
    }

}