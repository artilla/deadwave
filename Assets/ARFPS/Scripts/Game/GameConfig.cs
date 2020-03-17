using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARFPS;
using RotaryHeart.Lib.SerializableDictionary;
using UnityEngine;

[System.Serializable]
public class ItemDic : SerializableDictionaryBase<string, ItemID>
{

}

[CreateAssetMenu(fileName = "GameConfig", menuName = "ARFPS/Create Game Config")]
public class GameConfig : ScriptableObject {
    //public GameObject itemHP;
    //public GameObject itemPower;
    //public GameObject itemGold;
    //public GameObject itemPistol;
    //public GameObject itemAssaultGun;
    //public GameObject itemShotGun;
    //public GameObject itemRocketLauncher;
    //public GameObject itemGatlin;
    //public GameObject itemLaser;
    //public GameObject itemMissle;
    [Space(6)]
    [Header("Items")]
    public ItemDic                  items;

    [Space(6)]
    [Header("Default Setting")]
    public string                   defaultAmmoId = "ammo_pistol";
    public int                      defaultAmmoUsage = 20;
    public string                   grenadeAmmoId = "ammo_grenade";
    public int                      grenadeAmmoUsage = 10;

    [Space(6)]
    [Header("Spawning")]
    public GameObject[]             spawnAreas;

    public List<ItemID>             weapons;

    [Space(6)]
    [Header("Zombie Settings")]
    public ZombieCollection         ZombieCollection;    
    public AnimatorControllers      ZombieAnimators;

    [Space(6)]
    [Header("Data Settings")]
    public int                      ContinueFunds = 50;

    #region Utilities
    public ItemID FindItemByType(ItemType type)
    {
        //Debug.Log("[FindItemByType] type: " + type);
        return items.FirstOrDefault(t => t.Value.Type == type).Value;
    }

    public ItemID FindItemById(string id)
    {
        //Debug.Log("[FindItemById] id: " + id);
        return items[id];
    }

    public ItemID FindItemByRefId(string refId, ItemType type)
    {
        //Debug.Log("[FindItemByRefId] refId: " + refId + ", type: " + type);
        var query = items.Where(t => t.Value.RefId == refId && t.Value.Type == type).Select(x => x.Value);
        //Debug.Log("[loot] " + query.ToList<ItemID>()[0]);
        return query.ToList<ItemID>()[0];
    }

    public List<ItemID> GetItemsByType(ItemType type)
    {
        var query = items.Where(t => t.Value.Type == type).Select(x => x.Value);
        return query.ToList<ItemID>();
    }
    #endregion
}
