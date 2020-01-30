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

    public void Dispatch(string method, object o = null)
    {
        Debug.Log("[Dispatch] method:" + method + ", o: " + o);
        MethodInfo theMethod = thisType.GetMethod(method);
        Debug.Log("thisType:" + thisType + " / theMethod:" + theMethod);
        if (o != null)
        {
            theMethod.Invoke(this, new object[] { o } );     
        }
        else
        {
            theMethod.Invoke(this, null );   
        }
    }
}
