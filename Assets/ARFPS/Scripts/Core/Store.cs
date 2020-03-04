using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;

public static class Store
{
    public static string GameManager    = "GameManager";
    public static string LevelManager   = "LevelManager";
    public static string GameUIManager  = "GameUIManager";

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
        object val;
        if (dic.TryGetValue(key, out val))
        {
            //Debug.Log("Store.Get val: " + val);
            return (T)val;
        }
        Debug.LogWarning(key + " not exist!!!");
        return default(T);
    }
}
