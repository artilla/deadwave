using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARFPS;
using RotaryHeart.Lib.SerializableDictionary;
using UnityEngine;

[System.Serializable]
public class UIItem
{
    public Sprite sprite;
}

[System.Serializable]
public class UIDic : SerializableDictionaryBase<string, UIItem>
{

}

[CreateAssetMenu(fileName = "UIConfig", menuName = "ARFPS/Create UI Config")]
public class UIConfig : ScriptableObject {
    [Space(6)]
    [Header("Items")]
    public UIDic items;

    public Sprite coin
    {
        get { return items["coin"].sprite;  }
    }

    public Sprite coins
    {
        get { return items["coins"].sprite; }
    }

    public Sprite Get(string name)
    {
        Debug.Log("[UIConfig] [Get]" + name); 
        return items[name].sprite;
    }
}
