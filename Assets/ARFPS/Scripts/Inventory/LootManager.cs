using System.Collections;
using System.Collections.Generic;
using ARFPS;
using ARZombieShooter;
using UnityEngine;

public class LootManager : MonoBehaviour
{
    public float dropRate = 1.0f;

    public ItemType[] itemTables = new ItemType[10];
    public float[] rateTables = new float[10];

    void SpawnItem(ItemType itemType)
    {
        /*
        GameObject itemObj = Object.Instantiate(GameApp.GetInstance().GetGameConfig().items[(int)itemID], transform.position, Quaternion.identity) as GameObject;
        Item item = new Item();
        item.ItemObject = itemObj;
        item.ID = itemID;
        item.Init();
        GameApp.GetInstance().GetItems().Add(item);
          */

        GameConfig rConf = GameManager.GameConfig; // GameApp.GetInstance().GetResourceConfig();
        if(rConf == null ) {
            return;
        }

        GameObject item = null;
        Ray ray = new Ray(transform.position + Vector3.up * 1.0f, Vector3.down);
        RaycastHit hit;
        float floorY = Constant.FLOORHEIGHT;
        if (Physics.Raycast(ray, out hit, 100)) {
            floorY = hit.point.y;
        }

        string temp = "ammo_pistol";
        item = Object.Instantiate(rConf.FindItemByRefId(temp, itemType)?.Model, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
        item.GetComponent<LootItem>().itemType = itemType;
        return;

        switch (itemType)
        {
            case ItemType.Hp:
            case ItemType.Power:
            case ItemType.Gold:
                item = Object.Instantiate(rConf.FindItemByType(itemType).Model, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                item.GetComponent<LootItem>().itemType = itemType;
                break;
            //case ItemType.Power:
            //    item = Object.Instantiate(rConf.itemPower, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
            //    item.GetComponent<LootItem>().itemType = itemType;
            //    break;
            //case ItemType.Gold:
            //    item = Object.Instantiate(rConf.itemGold, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
            //    item.GetComponent<LootItem>().itemType = itemType;
            //    break;
            case ItemType.RandomBullets:
                if(GameManager.Player)
                {
                    string ammoId = GameManager.PlayerHandler.GetRandomBulletId();
                    if(!string.IsNullOrEmpty(ammoId) )
                    {
                        item = Object.Instantiate(rConf.FindItemByRefId(ammoId, itemType)?.Model, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                        item.GetComponent<LootItem>().itemType = itemType;
                    }
                }
                break;
            case ItemType.Random:
                //WeaponType weaponType = WeaponType.Pistol; // todo: GameApp.GetInstance().GetGameState().RandomBattleWeapons();

                //switch (weaponType)
                //{
                //    case WeaponType.Pistol:
                //        item = Object.Instantiate(rConf.itemAssaultGun, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.AssaultGun;
                //        break;
                //    case WeaponType.AssaultRifle:
                //        item = Object.Instantiate(rConf.itemAssaultGun, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.AssaultGun;
                //        break;
                //    case WeaponType.ShotGun:
                //        item = Object.Instantiate(rConf.itemShotGun, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<LootItem>();
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.ShotGun;
                //        break;
                //    case WeaponType.RocketLauncher:
                //        item = Object.Instantiate(rConf.itemRocketLauncher, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<LootItem>();
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.RocketLauncer;
                //        break;
                //    case WeaponType.LaserGun:
                //        item = Object.Instantiate(rConf.itemLaser, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<LootItem>();
                //        item.AddComponent<SphereCollider>().isTrigger = true;

                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.LaserGun;
                //        break;
                //    //case WeaponType.Saw:
                //    //    item = Object.Instantiate(rConf.saw, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //    //    item.AddComponent<LootItem>();
                //    //    item.AddComponent<SphereCollider>().isTrigger = true;
                //    //    item.layer = PhysicsLayer.ITEMS;
                //    //    item.GetComponent<LootItem>().itemType = ItemType.Saw;
                //    //    break;
                //    case WeaponType.Sniper:
                //        item = Object.Instantiate(rConf.itemMissle, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<LootItem>();
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.Sniper;
                //        break;
                //    case WeaponType.MachineGun:
                //        item = Object.Instantiate(rConf.itemGatlin, new Vector3(transform.position.x, floorY + Constant.ITEM_LOWPOINT, transform.position.z), Quaternion.identity) as GameObject;
                //        item.AddComponent<LootItem>();
                //        item.AddComponent<SphereCollider>().isTrigger = true;
                //        item.layer = PhysicsLayer.ITEMS;
                //        item.GetComponent<LootItem>().itemType = ItemType.MachineGun;
                //        break;
                //}
                break;
        }
        /*
        GameObject halo = Object.Instantiate(rConf.halo, item.transform.position, Quaternion.Euler(0, 0, 0)) as GameObject;
        halo.AddComponent<LookAtCameraScript>();
        halo.transform.localScale = Vector3.one * 1.2f;
        halo.transform.parent = item.transform;
        */



    }

    public void OnLoot()
    {
        float rnd = Random.value;
        float drop = dropRate;
        //if (GameApp.GetInstance().GetGameState().Avatar == AvatarType.Nerd)
        //{
        //    drop *= Constant.NERD_MORE_LOOT_RATE;
        //}
        Debug.Log("OnLoot.." + rnd);
        if (rnd < drop)
        {
            rnd = Random.value;
            Debug.Log("OnLoot..DropRate" + rnd);
            float totalRnd = 0;
            for (int i = 0; i < itemTables.Length; i++)
            {
                if (rateTables[i] > 0 && rnd <= totalRnd + rateTables[i])
                {
                    Debug.Log("Spawn " + itemTables[i]);
                    SpawnItem(itemTables[i]);
                    return;

                }
                totalRnd += rateTables[i];
            }



        }

    }

    //WeaponConfig BonusEquipment(int wave)
    //{

    //    WeaponConfig wConf = null;
    //    GameScene gameScene = GameApp.GetInstance().GetGameScene();

    //    if (gameScene.BonusWeapon == null)
    //    {
    //        GameConfig gConfig = GameApp.GetInstance().GetGameConfig();
    //        List<WeaponConfig> wConfList = gConfig.GetPossibleLootWeapons(wave);
    //        int count = wConfList.Count;
    //        float[] bonusEquipRateTable = new float[count];
    //        for (int i = 0; i < count; i++)
    //        {
    //            float increaseRate = wConfList[i].lootConf.increaseRate * (wave - wConfList[i].lootConf.fromWave);

    //            bonusEquipRateTable[i] = wConfList[i].lootConf.rate + increaseRate;

    //            if (GameApp.GetInstance().GetGameState().Avatar == AvatarType.Nerd)
    //            {
    //                bonusEquipRateTable[i] *= Constant.NERD_MORE_LOOT_RATE;
    //            }
    //        }


    //        float rnd = Random.value;
    //        float totalRnd = 0;
    //        for (int i = 0; i < bonusEquipRateTable.Length; i++)
    //        {
    //            if (bonusEquipRateTable[i] > 0 && rnd <= totalRnd + bonusEquipRateTable[i])
    //            {
    //                wConf = wConfList[i];

    //                break;

    //            }
    //            totalRnd += bonusEquipRateTable[i];
    //        }

    //    }

    //    return wConf;

    //}
}
