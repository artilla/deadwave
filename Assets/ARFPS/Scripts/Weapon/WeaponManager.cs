using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ARFPS;
using com.ootii.Messages;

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
    public Transform[] Weapons; // inventory와 list가 일치해야 한다
    private PlayerInventory m_Inventory;
    private PlayerHandler m_PlayerHandler;

    private WeaponHandler m_WeaponHandler;

    private void Awake()
    {
        Debug.Log("Awake");
        for (int i = 0; i < Weapons.Length; i++)
        {
            Debug.Log("m_WeaponHandler: " + Weapons[i].gameObject);
            Weapons[i].gameObject.SetActive(false);
        }
        if (m_PlayerHandler == null)
        {
            m_PlayerHandler = GetComponent<PlayerHandler>();
        }
        if (m_Inventory == null)
        {
            m_Inventory = GetComponent<PlayerInventory>();
        }
    }
    // Use this for initialization
    void Start () {

    }
	
	// Update is called once per frame
	void Update () {
		
	}

    public void SelectWeapon(int index)
    {
        if (m_Inventory.GetActiveIndex() != index)
        {
            ItemID weapon = m_Inventory.SelectWeapon(index);
            WeaponHandler handler = GetWeaponHandler(weapon);
            print("index: " + index + ", weapon: " + weapon + ", handler:" + handler);
            if (weapon && handler)
            {
                if (m_WeaponHandler)
                {
                    m_WeaponHandler.Deactivate();
                }
                Debug.Log("handler: " + handler.gameObject);
                if (handler)
                {
                    m_WeaponHandler = handler;
                    m_WeaponHandler.ActivateTakeOut();
                    m_WeaponHandler.Owner = m_PlayerHandler;
                }
                MessageDispatcher.SendMessage(null, "Weapon", m_Inventory.Compartments, 0);
            }
        }
        else
        {
            //m_WeaponHandler.ActivateTakeOut();
        }
    }

    private WeaponHandler GetWeaponHandler(ItemID weapon)
    {
        for (int i = 0; i < Weapons.Length; i++)
        {
            WeaponHandler handler = Weapons[i].GetComponent<WeaponHandler>();
            if (handler && handler.m_WeaponID.Id == weapon.Id)
            {
                return handler;
            }
        }
        return null;
    }
}
