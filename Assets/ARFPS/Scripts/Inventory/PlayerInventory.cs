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

        [SerializeField] List<ItemID> compartments = new List<ItemID>();
        [SerializeField] private int space;

        public Action OnWeaponStateChanged;

        private int selWeaponIndex = -1;
        IGameManager gameManager;

        public bool IsSelect { get; internal set; }
        public List<ItemID> Compartments
        {
            get { return compartments; }
        }

        public List<ItemID> Bullets;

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
            List<ItemID> weapons = gameManager.GameConfig.GetItemsByType(ItemType.Weapon);
            foreach (IAPObject item in items)
            {
                Debug.Log("[IAP] item: " + item);
                ItemID weaponID = weapons.Find(weapon => weapon.Id.Equals(item.id));
                Debug.Log("[IAP] item weaponID: " + weaponID);
                if (weaponID)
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

        public ItemID SelectWeapon(int index = 0)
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

        internal void SetBullet(string productId, float value)
        {
            throw new NotImplementedException();
        }
    }
}
