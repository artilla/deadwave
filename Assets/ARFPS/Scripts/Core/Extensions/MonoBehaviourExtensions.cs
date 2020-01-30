using System;
using System.Reflection;
using UnityEngine;

public static class MonoBehaviourExtensions
{
    public enum Action
    {
        PickUp,

    };

    // 어떤 MonoBehaviour에서 처리할지 애매하기 때문에 사용할 수 없다
    // public static void Dispatch(this MonoBehaviour mono, string method, object o)
    // {
    //     Type thisType = mono.GetType();
    //     Debug.Log("[Dispatch] method:" + method + ", o: " + o);
    //     MethodInfo theMethod = thisType.GetMethod(method);
    //     Debug.Log("thisType:" + thisType + " / theMethod:" + theMethod);
    //     theMethod.Invoke(mono, new object[] { o } );
    // }

}
