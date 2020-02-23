using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Store
{
    public static string LevelManager = "LevelManager";

    private static readonly Dictionary<string, object> dic = new Dictionary<string, object>();

    public static void Set<T>(string key, object val)
    {
        if( dic.ContainsKey(key) )
        {
            dic[key] = (T)val;
        } else
        {
            dic.Add(key, val);
        }
    }

    public static T Get<T>(string key)
    {
        //Debug.Log("Store.Get: " +  key);
        if (dic.ContainsKey(key))
        {
            object val = dic[key];
            //Debug.Log("Store.Get val: " + val);
            return (T)val;
        }
        return default(T);
    }
}
