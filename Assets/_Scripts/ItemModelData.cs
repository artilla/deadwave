using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using ARFPS;

[Serializable]
public class ItemModel
{
    public GameObject model; // panel for list
    public string identifier;
}

/*
 * for UI when need to display Item model
 */
[CreateAssetMenu(fileName = "ItemModelData.asset", menuName = "ARFPS/ItemModel", order = 1)]
[Serializable]
public class ItemModelData : ScriptableObject
{
    [SerializeField] ItemModel[] itemModels;

    public ItemModel Find(string identifier)
    {
        return Array.Find(itemModels, el => {
            return el.identifier.Equals(identifier);
        });
    }
}
