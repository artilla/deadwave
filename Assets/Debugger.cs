using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class Debugger : MonoBehaviour
{
    public GameObject remoteDebugServer;

    // Start is called before the first frame update
    void Start()
    {
        if (Debug.isDebugBuild)
        {
            GameObject go = Instantiate(remoteDebugServer);
            go.transform.SetParent(transform);
        }
    }
}
