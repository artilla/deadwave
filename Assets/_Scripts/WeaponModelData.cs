using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using ARFPS;

[Serializable]
public class WeaponModel
{
    public GameObject model; // panel for list
    public string identifier;
}

/*
 * for UI when need to display weapon model
 */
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
