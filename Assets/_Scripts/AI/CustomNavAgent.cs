using System;
using System.Collections;
using System.Collections.Generic;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.AI;
using UnityMovementAI;

public class CustomNavAgent : MonoBehaviour
{
    [Header("Nav Agent Settings")]
    public bool updatePosition;
    public bool updateRotation;

    /// <summary>
    ///  Nav Agent
    /// </summary>
    public float inteligence { get; internal set; }

    internal Vector3    steeringTarget;
    internal Vector3    _desiredVelocity;

    internal float      baseOffset;
    internal Vector3    velocity;

    private Vector3     _destination;
    private bool        _isStopped = true;
    private GameManager _gameManager;

    public bool hasPath
    {
        get
        {
            return true;
        }
    }

    public bool isPathStale
    {
        get
        {
            return false;
        }
    }

    public bool isStopped
    {
        get
        {
            return _isStopped;
        }

        set
        {
            _isStopped = value;
        }
    }

    public bool pathPending
    {
        get
        {
            return false;
        }
    }

    public Vector3 desiredVelocity
    {
        get
        {
            return Vector3.zero; // GetSteering();
        }
    }

    public NavMeshPathStatus pathStatus
    {
        get
        {
            if( Vector3.Distance(_destination, gameObject.transform.position) < 0.5f)
            {
                return NavMeshPathStatus.PathComplete;
            }
            return NavMeshPathStatus.PathPartial;
        }
    }

    public void SetDestination(Vector3 position)
    {
        //Debug.Log("[ai] SetDestination: " + position);
        _destination = position;
    }

    void Start()
    {
        _gameManager = Store.Get<GameManager>(Store.GameManager);
    }

    public Vector3 GetRandomWaypointPosition()
    {
        float radius = 4 + 2*(1-inteligence);
        Vector2 randPos = UnityEngine.Random.insideUnitCircle * radius;
        Vector3 p = _gameManager.Player.transform.position + _gameManager.Player.transform.forward * (radius/2.0f);
        Vector3 position = p + new Vector3(randPos.x, 0, randPos.y);
        //Debug.Log("[ai] GetRandomWaypointPosition: " + position);
        return position;
    }
}
