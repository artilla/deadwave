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

    protected void Start()
    {
        _gameManager = Store.Get<GameManager>(Store.GameManager);
        if( startSpawnOnStart ) {
            StartSpawn();
        }
    }

    private void OnDestroy()
    {
        _gameManager = null;
    }

    public virtual void StartSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnStarted");
    }

    public virtual void EndSpawn()
    {
        MessageDispatcher.SendMessage("Spawner", "OnSpawnCompleted"); // EnumMessageDelay.NEXT_UPDATE);
    }

    public abstract void StopSpawn();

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
        return spawnFields[Random.Range(0, spawnFields.Count)].GetPosition();
    }

    protected Quaternion GetRandomRotation()
    {
        if(_gameManager )
        {
            Vector3 relativePos = _gameManager.Player.transform.position - Vector3.zero;
            // the second argument, upwards, defaults to Vector3.up
            Quaternion rotation = Quaternion.LookRotation(relativePos, Vector3.up);
            rotation = Quaternion.Euler(0, Random.Range(rotation.eulerAngles.y - 90.0f, rotation.eulerAngles.y + 90.0f), 0);
            return rotation;
        }
        return Quaternion.identity;
    }
}
