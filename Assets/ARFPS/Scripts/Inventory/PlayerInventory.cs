using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SIS;
using ARZombieShooter;

namespace ARFPS
{
    public class PlayerInventory : MonoBehaviour
    {

        [SerializeField] List<WeaponID> compartments = new List<WeaponID>();
        [SerializeField] private int space;

        public Action OnWeaponStateChanged;

        private int selWeaponIndex = -1;
        IGameManager gameManager;

        public bool IsSelect { get; internal set; }
        public List<WeaponID> Compartments
        {
            get { return compartments; }
        }

        private void Awake()
        {
            gameManager = Binder<IGameManager>.Bind();
            List<string> allPurchased = DBManager.GetAllPurchased(true);
            Debug.Log("[IAP][Start] allPurchased: " + allPurchased);
            foreach (string item in allPurchased)
            {
                Debug.Log("[IAP] item: " + item);
            }
            List<IAPObject> items = IAPManager.GetIAPObjectsInGroup("Armory");
            foreach (IAPObject item in items)
            {
                Debug.Log("[IAP] item: " + item);
                WeaponID weaponID = gameManager.GameConfig.weapons.Find(weapon => weapon.Id.Equals(item.id));
                if(weaponID)
                {
                    compartments.Add(weaponID);
                }
            }

        }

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
