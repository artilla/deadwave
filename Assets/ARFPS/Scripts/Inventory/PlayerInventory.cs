using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARFPS
{
    public class PlayerInventory : MonoBehaviour
    {

        [SerializeField] List<WeaponID> compartments = new List<WeaponID>();
        [SerializeField] private int space;

        public Action OnWeaponStateChanged;

        private int selWeaponIndex = -1;

        public bool IsSelect { get; internal set; }
        public List<WeaponID> Compartments
        {
            get { return compartments; }
        }

        // Use this for initialization
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {

        }

        public WeaponID SelectWeapon(int index = 0)
        {
            if( index < compartments.Count )
            {
                selWeaponIndex = index;
                return compartments[index];
            }
            return null;
        }

        public object GetActiveWeapon()
        {
            return compartments[selWeaponIndex];
        }

        public int GetActiveIndex()
        {
            return selWeaponIndex;
        }
    }
}
