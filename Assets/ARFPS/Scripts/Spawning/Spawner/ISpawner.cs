using UnityEngine;
using UnityEngine.Events;

public abstract class ISpawner : MonoBehaviour
{
    public event UnityAction OnSpawnStart;
}
