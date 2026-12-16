using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using com.ootii.Messages;
using ARZombieShooter;

public abstract class Spawner : MonoBehaviour
{
    public event UnityAction OnSpawnStarted;
    public event UnityAction OnSpawnCompleted;

    public bool             spawnOnGround = false;

    public SpawnField.Mode  FieldMode;
    public List<SpawnField> spawnFields;
    public bool             startSpawnOnStart;
    public bool             isPaused = false;
    private GameManager     _gameManager;
    private int             _lastIndex = -1;

    public abstract void StopSpawn();

    protected void Start()
    {
        if( startSpawnOnStart ) {
            StartSpawn();
        }
    }

    private void OnDestroy()
    {
    }

    public virtual void StartSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnStarted");
    }

    public virtual void EndSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnCompleted"); // EnumMessageDelay.NEXT_UPDATE);
    }

    public virtual void SetSpawnCount(int count, int delay)
    {

    }

    public void SetPaused(bool flag)
    {
        isPaused = flag;
    }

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
        int index;
        do
        {
            index = Random.Range(0, spawnFields.Count);
        } while (spawnFields.Count > 1 && index == _lastIndex);
        _lastIndex = index;
        return spawnFields[_lastIndex].GetPosition();
    }

    protected Quaternion GetRandomRotation(Vector3 position)
    {
        if(GameManager.instanceExists)
        {
            Vector3 relativePos = (GameManager.Player.transform.position - position);
            // the second argument, upwards, defaults to Vector3.up
            Quaternion rotation = Quaternion.LookRotation(relativePos);
            rotation = Quaternion.Euler(0, Random.Range(rotation.eulerAngles.y - 90.0f, rotation.eulerAngles.y + 90.0f), 0);
            return rotation;
        }
        return Quaternion.identity;
    }
}
