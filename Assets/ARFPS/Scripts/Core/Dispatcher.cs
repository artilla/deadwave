using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class Dispatcher : MonoBehaviour
{
    static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();
    Type thisType;

    protected virtual void Awake()
    {
        thisType = this.GetType();
    }

    public void Dispatch(string method, object[] parameters = null)
    {
        try
        {
            var key = (thisType ?? GetType(), method);
            if (!Methods.TryGetValue(key, out var theMethod))
            {
                theMethod = key.Item1.GetMethod(method);
                if (theMethod == null) throw new MissingMethodException(key.Item1.Name, method);
                Methods.Add(key, theMethod);
            }
            theMethod.Invoke(this, parameters);
        } catch(Exception e)
        {
            Debug.LogError(e);
        }
        
    }
}
