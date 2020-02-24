using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using com.ootii.Messages;

public abstract class Spawner : MonoBehaviour
{
    public event UnityAction OnSpawnStarted;
    public event UnityAction OnSpawnCompleted;

    public bool spawnOnGround = false;

    public SpawnField.Mode FieldMode;
    public List<SpawnField> spawnFields;

    public virtual void StartSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnStarted");
    }

    public virtual void EndSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnCompleted", EnumMessageDelay.NEXT_UPDATE);
    }

    public abstract void StopSpawn();

    public Vector3 GetSpawnPosition()
    {
        switch (FieldMode)
        {
            case SpawnField.Mode.Point:
            case SpawnField.Mode.Area:
                return GetRandomPoint();
        }
        return Vector3.one;
    }

    protected Vector3 GetRandomPoint()
    {
        return spawnFields[Random.Range(0, spawnFields.Count)].GetPosition();
    }
}
