using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class SpawnField : MonoBehaviour
{
    public enum Mode
    {
        None = 0,
        Point,
        Area,
        Ring,
        Sphere,
    }

    public abstract Vector3 GetPosition();
}
