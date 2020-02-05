using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SIS;
using ARZombieShooter;
using com.ootii.Messages;

namespace ARFPS
{
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private int space;
        [SerializeField] List<ItemID> compartments = new List<ItemID>();
        public List<ItemID> Ammos;
        public List<ItemID> Weapons; // equipped weapon

        public Action OnWeaponStateChanged;

        private int selWeaponIndex = -1;
        IGameManager gameManager;

        public bool IsSelect { get; internal set; }
        public List<ItemID> Compartments
        {
            get { return compartments; }
        }

        private void Awake()
        {
            gameManager = Binder<IGameManager>.Bind();

            // load
            LoadInventory();

            List<string> allPurchased = DBManager.GetAllPurchased(true);
            Debug.Log("[IAP][Start] allPurchased: " + allPurchased);
            foreach (string item in allPurchased)
            {
                Debug.Log("[IAP] item: " + item);
            }

            // bullet은 이것으로 얻어 올 수 없기 때문에 save를 따로 구현 해야한다.
            List<string> selected = DBManager.GetSelectedGroup("Armory");
            List<IAPObject> armory = IAPManager.GetPurchasedIAPObjectsInGroup("Armory");
            List<ItemID> weapons = gameManager.GameConfig.GetItemsByType(ItemType.Weapon);
            foreach (IAPObject item in armory)
            {
                Debug.Log("[IAP] item: " + item);
                ItemID weaponID = weapons.Find(t => t.Id.Equals(item.id));
                Debug.Log("[IAP] item weaponID: " + weaponID);
                if (weaponID)
                {
                    var temp = compartments.Find(t => t.Id == item.id);
                    if( temp == null )
                    {
                        compartments.Add(weaponID);
                        Weapons.Add(weaponID);
                    }
                }
            }

            List<(string, int)> list = DBManager.GetAllPlayerData();
            List<ItemID> ammos = gameManager.GameConfig.GetItemsByType(ItemType.Ammo);
            foreach (var item in list)
            {
                Debug.Log("[IAP] item: " + item);
                ItemID ammoID = ammos.Find(t => t.Id.Equals(item.Item1));
                Debug.Log("[IAP] item ammoID: " + ammoID);
                if (ammoID)
                {
                    var temp = compartments.Find(t => t.Id == item.Item1);
                    if( temp == null )
                    {
                        ammoID.Usage = item.Item2;
                        compartments.Add(ammoID);
                        Ammos.Add(ammoID);
                    } else 
                    {
                        temp.Usage += item.Item2;
                    }
                    DBManager.RemovePlayerData(item.Item1);
                }
            }
            SaveInventory();
        }

        private void LoadInventory()
        {
            Debug.Log("[Inventory] Load");
            try
            {
                compartments = ES3.Load<List<ItemID>>("PlayerInventory");
                List<ItemID> weapons = gameManager.GameConfig.GetItemsByType(ItemType.Weapon);
                List<ItemID> ammos = gameManager.GameConfig.GetItemsByType(ItemType.Ammo);
                foreach (var item in compartments)
                {
                    Debug.Log("[Inventory]" + item.Id + ", " + item.Usage);
                    ItemID weaponID = weapons.Find(t => t.Id.Equals(item.Id));
                    if (weaponID)
                    {
                        Weapons.Add(weaponID);
                    }
                    else
                    {
                        ItemID ammoID = ammos.Find(t => t.Id.Equals(item.Id));
                        if (ammoID)
                        {
                            Ammos.Add(item);
                        }
                    }
                }
            } catch(Exception e)
            {
                Debug.Log(e);
            }
        }

        private void SaveInventory()
        {
            Debug.Log("[Inventory] Save");
            foreach (var item in compartments)
            {
                Debug.Log("[Inventory]" + item.Id + ", " + item.Usage);
            }
            ES3.Save<List<ItemID>>("PlayerInventory", compartments);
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
            if( index < Weapons.Count )
            {
                selWeaponIndex = index;
                return Weapons[index];
            }
            return null;
        }

        public ItemID GetActiveWeapon()
        {
            return Weapons[selWeaponIndex];
        }

        public int GetActiveIndex()
        {
            return selWeaponIndex;
        }

        public int GetWeaponAmmo(string weaponId)
        {
            var ammo = Ammos.Find(t => t.RefId.Equals(weaponId));
            if( ammo )
            {
                return ammo.Usage;
            }
            return 0;
        }

        public void SetAmmo(string productId, float value)
        {
            ItemID ammo = Ammos.Find(t => t.Id.Equals(productId));
            ammo.Usage += (int)value;
            // Notify WeaponManager to Update
            //MessageDispatcher.SendMessage(null, "Weapon", , 0);
            // performance에 영향이 있을 것 같음. level 완료 후에 저장하는 것으로...
            //SaveInventory();
        }

        public void UpdateCurrentWeaponAmmo(float value)
        {
            ItemID ammo = Ammos.Find(t => t.RefId.Equals(GetActiveWeapon().Id));
            if(ammo)
            {
                ammo.Usage = (int)value;
            }
            //SaveInventory();
        }
    }
}
