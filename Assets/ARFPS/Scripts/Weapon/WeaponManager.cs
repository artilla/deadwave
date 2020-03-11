using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ARFPS;
using com.ootii.Messages;
using System;

public enum WeaponType
{
    NoGun = 0,
    Pistol = 1,
    AssaultRifle = 2,
    ShotGun = 3,
    RocketLauncher = 4,
    MachineGun = 5,
    LaserGun = 6,
    Sniper = 7,
    Saw = 8,
    GrenadeRifle = 9,
    NurseSaliva = 10
}

/*
 * connect player inventory with ui, handle weapon change with animation
 */
public class WeaponManager: MonoBehaviour {
    //public Transform[] Weapons; // inventory와 list가 일치해야 한다
    public List<WeaponHandler>  Weapons;

    private PlayerInventory     m_Inventory;
    private PlayerHandler       m_PlayerHandler;
    private WeaponHandler       m_WeaponHandler;

    private void Awake()
    {
        Debug.Log("Awake");
        for (int i = 0; i < Weapons.Count; i++)
        {
            Debug.Log("m_WeaponHandler: " + Weapons[i].gameObject);
            Weapons[i].gameObject.SetActive(false);
        }
        if (m_PlayerHandler == null) {
            m_PlayerHandler = GetComponent<PlayerHandler>();
        }
        if (m_Inventory == null) {
            m_Inventory = GetComponent<PlayerInventory>();
        }
    }

    public void SelectAvaiableWeapon()
    {
        m_Inventory.SortWeapons(Weapons);
        int index = m_Inventory.GetAvaiableWeaponIndex(Weapons);
        if( index != -1 )
        {
            SelectWeapon(index, true);
        } else
        {
            SelectWeapon(0, true);
        }
    }

    public void ReselectWeapon()
    {
        for (int i = 0; i < Weapons.Count; i++)
        {
            Debug.Log("m_WeaponHandler: " + Weapons[i].gameObject);
            Weapons[i].gameObject.SetActive(false);
        }
        m_WeaponHandler.gameObject.SetActive(true);
    }

    public void SelectWeapon(int index, bool refreshWeapons = false)
    {
        if (m_Inventory.GetActiveIndex() != index)
        {
            ItemID weapon = m_Inventory.SelectWeapon(index);
            //int ammo = m_Inventory.GetWeaponAmmo(weapon.Id);
            WeaponHandler handler = GetWeaponHandler(weapon);
            Debug.Log("[Inventory] index: " + index + ", weapon: " + weapon + ", handler:" + handler);
            if (weapon && handler)
            {
                if( handler != m_WeaponHandler )
                {
                    if (m_WeaponHandler)
                    {
                        m_WeaponHandler.Deactivate();
                        m_WeaponHandler.ReserveClip(m_Inventory);
                        handler.RestoreClip(m_Inventory);
                    }
                    Debug.Log("handler: " + handler.gameObject);
                    if (handler)
                    {
                        m_WeaponHandler = handler;
                        // set ammo, weapon 각자가 onStart에서
                        m_WeaponHandler.ActivateTakeOut();
                        m_WeaponHandler.Owner = m_PlayerHandler;
                    }
                }
                if(refreshWeapons)
                {
                    print("[Inventory] SendMessage!!!");
                    MessageDispatcher.SendMessage(null, "Weapon", new Tuple<List<ItemID>, int>(m_Inventory.Weapons, index), 0);
                } else
                {
                    MessageDispatcher.SendMessage(null, "Weapon", new Tuple<List<ItemID>, int>(null, index), 0);
                }
            }
        }
        else
        {
            //m_WeaponHandler.ActivateTakeOut();
        }
    }

    private WeaponHandler GetWeaponHandler(ItemID weapon)
    {
        Debug.Log("[Inventory] GetWeaponHandler: " + weapon);
        return Weapons.Find(item => item.m_WeaponID.Id == weapon.Id);
    }

    public void UpdateWeaponAmmon(ItemInfo item)
    {
        Debug.Log("[iap] [UpdateWeaponAmmon] item: " + item.Id);
        if (item.Id == m_WeaponHandler.m_WeaponID.RefId )
        {
            Debug.Log("[iap][UpdateWeaponAmmon] Usage: " + item.Usage);
            m_WeaponHandler.m_Ammo.Set(item.Usage);
        }
    }

    public void UpdateWeapons()
    {
        m_Inventory.SortWeapons(Weapons);
        int idx = m_Inventory.Weapons.FindIndex(item => item.Id == m_WeaponHandler.m_WeaponID.Id);
        if( m_Inventory.GetActiveIndex() == idx )
        {
            MessageDispatcher.SendMessage(null, "Weapon", new Tuple<List<ItemID>, int>(m_Inventory.Weapons, idx), 0);
        } else
        {
            SelectWeapon(idx);
        }
    }

    internal void SelectNextWeapon()
    {
        SelectWeapon(m_Inventory.GetNextWeaponIndex(), false);
    }

    //IEnumerator RoutineSelectNextWeapon()
    //{
    //    SelectWeapon(m_Inventory.GetNextWeaponIndex(), false);
    //    yield return null;
    //}
    //public void UpdateCurrentWeaponAmmo(int v)
    //{
    //    if(m_WeaponHandler.m_Ammo.m_Value != -1 )
    //    {
    //        m_WeaponHandler.m_Ammo += v;
    //    }
    //}
}
