using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SIS;
using ARZombieShooter;
using com.ootii.Messages;
using LHGame.Core;
using Beebyte.Obfuscator;

namespace ARFPS
{
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private int        space;
        [SerializeField] private ItemID     defaultWeapon;
        // 사용자가 실제로 사용하고 있는 량은 compartments만 가지고 있다.
        [SerializeField] List<ItemInfo>     compartments = new List<ItemInfo>();
        public List<ItemID>                 Ammos = new List<ItemID>();
        public List<ItemID>                 Weapons = new List<ItemID>(); // equipped weapon

        public EventValue                   Funds = new EventValue("PlayerFunds", 0);
        public Action                       OnWeaponStateChanged;

        private int                         selWeaponIndex = -1;

        private WeaponManager               _weaponManager;
        public  EventValue                  _grenade = new EventValue("Grenade", 0);
        public float                        lastGrenade;

        public bool             IsSelect { get; internal set; }
        public List<ItemInfo>   Compartments
        {
            get { return compartments; }
        }

        public int grenade
        {
            get { return (int)_grenade.m_Value;  }
        }

        void Awake()
        {
            _weaponManager = GetComponent<WeaponManager>();
            // A fresh, unsaved inventory on every ranked scene load. The existing
            // inventoryLoaded guard keeps shop deliveries and all save paths out.
            if (DeadWave.WeeklySurvival.Playing)
            {
                compartments = new List<ItemInfo>();
                Weapons.Clear();
                Ammos.Clear();
                // The prefab's fallback is a bat. Select the real pistol handler
                // and count its first magazine inside the 240 starting rounds.
                var pistol = _weaponManager.Weapons.Find(w => w && w.m_WeaponID && w.m_WeaponID.Id == (DeadWave.WeeklySurvival.Mode == 2 ? "pistol3" : "pistol"));
                defaultWeapon = pistol.m_WeaponID;
                pistol.m_CurrentAmmo.m_Value = 0;
                SetAmmo(GameManager.GameConfig.grenadeAmmoId, 0);
                SetAmmo(defaultWeapon.RefId, DeadWave.WeeklySurvival.Mode == 4 ? 24 : 240);
                SetDefaultWeapon();
                Funds.m_Value = DBManager.GetFunds("coins");
                return;
            }
            MessageDispatcher.AddListener("OnUpdateInventory", OnUpdateInventory, true);
            // load
            LoadInventory();
        }

        void Start()
        {
            Funds.Update();
            _grenade.Update();
        }

        private void OnDestroy()
        {
            foreach(var weapon in _weaponManager.Weapons)
            {
                if (weapon == _weaponManager.TrialWeapon) continue;
                ItemInfo item = compartments.Find(t => t.Id == weapon.m_WeaponID.RefId );
                if (item != null)
                {
                    item.Usage += (int)weapon.m_CurrentAmmo.m_Value;
                    //Debug.Log("[Inventory] item: " + item.Id + ", " + item.Usage + ", weapon.m_CurrentAmmo.m_Value: " + weapon.m_CurrentAmmo.m_Value);
                }
            }
            SaveInventory();
            MessageDispatcher.RemoveListener("OnUpdateInventory", OnUpdateInventory, true);
        }

        private void OnUpdateInventory(IMessage rMessage)
        {
            //Debug.Log("[IAP] [OnUpdateInventory]");
            UpdateInventory(true);
            Funds.Update();
        }

        private void UpdateInventory(bool OnUpdate = false)
        {
            if (!inventoryLoaded || saveRetryPending || !DBManager.Ready) return;
            List<IAPObject> armoryInShop = IAPManager.GetPurchasedIAPObjectsInGroup("Armory");
            List<ItemID> weaponsInDB = GameManager.GameConfig.GetItemsByType(ItemType.Weapon);
            // purchased weapons을 db에서 확인하고 compartments/weapon에 추가
            bool added = false;
            foreach (IAPObject item in armoryInShop)
            {
                //Debug.Log("[IAP] item: " + item);
                ItemID weaponID = weaponsInDB.Find(t => t.Id.Equals(item.id));
                //Debug.Log("[IAP] item weaponID: " + weaponID);
                if (weaponID)
                {
                    var temp = compartments.Find(t => t.Id == item.id);
                    if (temp == null)
                    {
                        // A purchase made in the pause shop supersedes the loan.
                        if (item.id == DualPistolTrial.WeaponId && _weaponManager.TrialWeapon)
                            _weaponManager.SetTrial(false);
                        compartments.Add(new ItemInfo(weaponID));
                        Weapons.Add(weaponID);
                        added = true;
                    }
                }
            }

            if (added && OnUpdate)
            {
                _weaponManager.UpdateWeapons();
            }

            // 새로 구매한 ammo가 item db에 있는 것인지 cross check를 하고
            // 새로운 ammo일 경우 새로 추가 하고, 
            // 기존에 있는 ammo 이면 usage에 구매한 양만큼 더한다
            List<(string, int)> list = DBManager.GetAllPlayerData();
            List<ItemID> ammosInDB = GameManager.GameConfig.GetItemsByType(ItemType.Ammo);
            var delivered = new List<string>();
            foreach (var item in list)
            {
                //Debug.Log("[IAP] item: " + item);
                ItemID ammoID = ammosInDB.Find(t => t.Id.Equals(item.Item1));
                //Debug.Log("[IAP] item ammoID: " + ammoID);
                // 구매한 ammo가 db에 존재하는 item일 경우
                if (ammoID)
                {
                    // 기존 inventory에 있는지 체크
                    var temp = compartments.Find(t => t.Id == item.Item1);
                    //Debug.Log("[IAP] ready in compartments : " + temp);
                    if (temp == null)
                    {
                        // 기존 inventory에 없을 경우 새로 추가
                        temp = new ItemInfo(ammoID);
                        temp.Usage = item.Item2;
                        compartments.Add(temp);
                        Ammos.Add(ammoID);
                    } else {
                        temp.Usage += item.Item2;
                    }
                    if (temp.Id == GameManager.GameConfig.grenadeAmmoId) {
                        _grenade.m_Value = temp.Usage;
                    }
                    delivered.Add(item.Item1);
                }
            }
            SaveInventory(delivered);
            if (OnUpdate)
            {
                _grenade.Update();
                foreach (var id in delivered)
                    _weaponManager.UpdateWeaponAmmon(compartments.Find(entry => entry.Id == id));
            }

            Funds.m_Value = DBManager.GetFunds("coins");
        }

        // Sort Inventory Weapons by given Weapon Info
        public void SortWeapons(List<WeaponHandler> weaponHandlers)
        {
            int j = 0;
            for (int i = 1; i < Weapons.Count; i++)
            {
                ItemID item1 = Weapons[i];
                WeaponHandler handler1 = weaponHandlers.Find(t => t.m_WeaponID.Id == item1.Id);
                for(j = i - 1; j >= 0; j--)
                {
                    ItemID item2 = Weapons[j];
                    WeaponHandler handler2 = weaponHandlers.Find(t => t.m_WeaponID.Id == item2.Id);
                    if (handler2.damage > handler1.damage) {
                        Weapons[j + 1] = item2;
                    } else {
                        break;
                    }
                }
                Weapons[j + 1] = item1;
            }
            //Debug.Log("[Inventory] sort : " + Weapons);
            //foreach (var item in Weapons) {
            //    Debug.Log("[Inventory] item : " + item);
            //}
        }

        public void SetDefaultWeapon()
        {
            if( defaultWeapon )
            {
                ItemID item = Weapons.Find(t => t.Id.Equals(defaultWeapon.Id));
                if( !item )
                {
                    compartments.Add(new ItemInfo(defaultWeapon));
                    Weapons.Add(defaultWeapon);
                }
            }

            var ammo = compartments.Find(t => t.Id.Equals(GameManager.GameConfig.grenadeAmmoId));
            if (ammo == null)
            {
                if (GameManager.instance.CurrentLevel == 1) {
                    ammo = SetAmmo(GameManager.GameConfig.grenadeAmmoId, GameManager.GameConfig.grenadeAmmoUsage, true);
                } else
                {
                    ammo = SetAmmo(GameManager.GameConfig.grenadeAmmoId, 0, true);
                }
            }
            _grenade.m_Value = ammo.Usage;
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

        public int GetNextWeaponIndex()
        {
            int index = selWeaponIndex + 1;
            if (index >= Weapons.Count )
            {
                index = 0;
            }
            //Debug.Log("[Inventory] GetNextWeaponIndex: selWeaponIndex: " + selWeaponIndex + ", index: " + index);
            return index;
        }

        public ItemID GetActiveWeapon()
        {
            return Weapons[selWeaponIndex];
        }

        public int GetAvailableWeaponIndex(List<WeaponHandler> weaponHandlers)
        {
            int index = -1;
            int primaryIndex = -1;
            //Debug.Log("[Inventory] Player.primaryWeapon: " + GameManager.PlayerData.primaryWeapon);
            int maxAmmoCount = 0;
            for (int i = 0; i < Weapons.Count; i++)
            {
                ItemID weapon = Weapons[i];
                bool isPrimary = (weapon.Id == GameManager.PlayerData.primaryWeapon) ? true : false;
                WeaponHandler handler = weaponHandlers.Find(t => t.m_WeaponID.Id == weapon.Id);
                //Debug.Log("[Inventory] Id: " + weapon.Id + ", isPrimary: " + isPrimary + ", CA: " + handler.m_CurrentAmmo);
                int ammoCount = GetWeaponAmmo(weapon.RefId);
                if( isPrimary )
                {
                    primaryIndex = i;
                }
                if (ammoCount > 0 || handler.m_CurrentAmmo.m_Value > 0) {
                    index = i;
                }
                if (ammoCount > maxAmmoCount)
                {
                    maxAmmoCount = ammoCount;
                }
            }
            //Debug.Log("[Inventory] GetAvaiableWeaponIndex : " + index + ", " + maxAmmoCount);
            if( maxAmmoCount == 0 && !DeadWave.WeeklySurvival.Playing ) {
                SetAmmo(GameManager.GameConfig.defaultAmmoId, GameManager.GameConfig.defaultAmmoUsage, true);
            }

            if ( primaryIndex != -1 ) {
                return primaryIndex;
            }
            return index;
        }

        public int GetActiveIndex()
        {
            return selWeaponIndex;
        }

        public int GetWeaponAmmo(string weaponRefId)
        {
            var ammo = compartments.Find(t => t.Id.Equals(weaponRefId));
            if( ammo != null ) {
                return ammo.Usage;
            }
            return 0;
        }

        public void SetWeaponAmmo(string id, float value, bool add = false)
        {
            var item = compartments.Find(t => t.Id.Equals(id));
            if( item != null )
            {
                if (add) {
                    item.Usage += (int)value;
                } else {
                    item.Usage = (int)value;
                }
            }
        }

        // weapons call this when reloading to update ammo 
        public void UpdateCurrentWeaponAmmo(float value, bool add = false)
        {
            string ammoId = GetActiveWeapon().RefId;
            SetAmmo(ammoId, value, add);
        }

        // ammo id : ammo_xxx
        public ItemInfo SetAmmo(string productId, float value, bool add = false)
        {
            //Debug.Log("[Inventory] [SetAmmo]: " + productId);
            ItemInfo item = compartments.Find(t => t.Id.Equals(productId));
            if(item != null)
            {
                if( add ) {
                    item.Usage += (int)value;
                } else {
                    item.Usage = (int)value;
                }
            } else
            {
                List<ItemID> ammos = GameManager.GameConfig.GetItemsByType(ItemType.Ammo);
                ItemID ammo = ammos.Find(t => t.Id.Equals(productId));
                //Debug.Log("[Inventory] item ammo: " + ammo);
                if (ammo)
                {
                    item = new ItemInfo(ammo);
                    item.Usage = (int)value;
                    compartments.Add(item);
                    Ammos.Add(ammo);
                }
            }

            return item;
            // performance에 영향이 있을 것 같음. level 완료 후에 저장하는 것으로...
            //SaveInventory();
        }

        public void UpdateAmmo(string productId, float value)
        {
            //Debug.Log("[Inventory] [UpdateAmmo]: " + productId);
            ItemInfo item = SetAmmo(productId, value, true);

            // Notify WeaponManager to Update
            //MessageDispatcher.SendMessage(null, "Weapon", , 0);
            if (item != null)
            {
                _weaponManager.UpdateWeaponAmmon(item);
            }
            // performance에 영향이 있을 것 같음. level 완료 후에 저장하는 것으로...
            //SaveInventory();
        }

        public void ModifyGrenade(int count)
        {
            if (count < 0) DeadWave.PlayMetrics.Event("grenade_used");
            _grenade += count;
            SetAmmo(GameManager.GameConfig.grenadeAmmoId, _grenade.m_Value, false);
        }

        internal void AddFunds(float value)
        {
            Funds.m_Value = DBManager.IncreaseFunds("coins", (int)value);
            Funds.Update();
        }

        internal void SubFunds(float value)
        {
            Funds.m_Value = DBManager.GetFunds("coins");
            Funds -= value;
            DBManager.SetFunds("coins", (int)Funds.m_Value);
        }

        #region Private 
        private bool inventoryLoaded;
        private bool saveRetryPending;
        private void LoadInventory(bool reset = false)
        {
            void setConfig()
            {
                List<ItemID> weaponsInDB = GameManager.GameConfig.GetItemsByType(ItemType.Weapon);
                List<ItemID> ammosInDB = GameManager.GameConfig.GetItemsByType(ItemType.Ammo);
                foreach (var item in compartments)
                {
                    //Debug.Log("[Inventory] item: " + item);
                    // if inventory item is weapon, put weapon list
                    // else ammo, put ammo list for quick search
                    ItemID weaponID = weaponsInDB.Find(t => t.Id.Equals(item.Id));
                    if (weaponID)
                    {
                        Weapons.Add(weaponID);
                    }
                    else
                    {
                        ItemID ammoID = ammosInDB.Find(t => t.Id.Equals(item.Id));
                        if (ammoID)
                        {
                            Ammos.Add(ammoID);
                            if (ammoID.Id == GameManager.GameConfig.grenadeAmmoId)
                            {
                                _grenade.m_Value = item.Usage;
                            }
                        }
                    }
                }
            };

            Weapons.Clear();
            Ammos.Clear();
            try
            {
                if (!DBManager.Ready) throw new InvalidOperationException("Wallet unavailable");
                var snapshot = DBManager.Inventory;
                if (reset) LocalSave.ArchiveInventory(snapshot);
                compartments = reset ? new List<ItemInfo>() :
                    !string.IsNullOrEmpty(snapshot) ? ES3.Deserialize<List<ItemInfo>>(Convert.FromBase64String(snapshot)) :
                    ES3.KeyExists("PlayerInventory") ? ES3.Load<List<ItemInfo>>("PlayerInventory") : new List<ItemInfo>();
                if (compartments == null || compartments.Exists(x => x == null || string.IsNullOrEmpty(x.Id)))
                    throw new InvalidOperationException("Invalid inventory");
                setConfig();
                inventoryLoaded = true;
            }
            catch (Exception e)
            {
                inventoryLoaded = false;
                Weapons.Clear();
                Ammos.Clear();
                compartments = new List<ItemInfo>();
                SaveRecovery.Report(e, "Inventory unavailable. Pending purchases are held. Retry or reset inventory only.",
                    () => LoadInventory(), DBManager.Ready ? () => LoadInventory(true) : null);
            }
            SetDefaultWeapon();
            if (inventoryLoaded) UpdateInventory();
        }

        private void SaveInventory(List<string> delivered = null)
        {
            if (!inventoryLoaded || saveRetryPending) return;
            try
            {
                var snapshot = Convert.ToBase64String(ES3.Serialize(compartments));
                DBManager.CommitInventory(snapshot, delivered);
            }
            catch (Exception e)
            {
                saveRetryPending = true;
                SaveRecovery.Report(e, "Could not save inventory. Pending purchases are held.", () =>
                {
                    saveRetryPending = false;
                    SaveInventory(delivered);
                });
            }
        }
        #endregion
    }
}
