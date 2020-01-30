using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ARFPS;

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

public class WeaponManager: MonoBehaviour {
    public Transform[] Weapons;

    private void Awake()
    {
        Debug.Log("Awake");
        for (int i = 0; i < Weapons.Length; i++)
        {
            Debug.Log("m_WeaponHandler: " + Weapons[i].gameObject);
            Weapons[i].gameObject.SetActive(false);
        }
    }
    // Use this for initialization
    void Start () {
	}
	
	// Update is called once per frame
	void Update () {
		
	}
}
