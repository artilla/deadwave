using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;


[Serializable]
public class WeaponModel
{
    public GameObject model;
    public string identifier;
}

[CreateAssetMenu(fileName = "WeaponModelData.asset", menuName = "ARFPS/WeaponModel", order = 1)]
[Serializable]
public class WeaponModelData : ScriptableObject
{
    [SerializeField] WeaponModel[] weaponModels;

    public WeaponModel Find(string identifier)
    {
        return Array.Find(weaponModels, el => {
            return el.identifier.Equals(identifier);
        });
    }
}
