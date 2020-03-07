using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class Dispatcher : MonoBehaviour
{
    Type thisType;

    protected virtual void Awake()
    {
        thisType = this.GetType();
    }

    public void Dispatch(string method, object[] parameters = null)
    {
        //Debug.Log("[Dispatch] method:" + method + ", o: " + parameters);
        MethodInfo theMethod = thisType.GetMethod(method);
        //Debug.Log("thisType:" + thisType + " / theMethod:" + theMethod);
        try
        {
            theMethod.Invoke(this, parameters);
        } catch(Exception e)
        {
            Debug.LogError(e);
        }
        
    }
}
