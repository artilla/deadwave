using System.Collections;
using System.Collections.Generic;
using Core.Utilities;
using UnityEngine;

public class ARGameManager<T> : PersistentSingleton<T> where T : ARGameManager<T>
{
    public GameObject ARSession;
    public GameObject ARSessionOrigin;


}
