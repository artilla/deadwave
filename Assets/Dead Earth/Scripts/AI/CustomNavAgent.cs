using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class CustomNavAgent : MonoBehaviour
{
    public bool updatePosition;
    public bool updateRotation;
    
    internal Vector3 steeringTarget;
    internal Vector3 desiredVelocity;

    internal float baseOffset;
    internal Vector3 velocity;

    private Vector3 _destination;
    private bool _isStopped;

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
            return false;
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

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    internal void SetDestination(Vector3 position)
    {
        Debug.Log("[SetDestination]");
        _destination = position;
    }
}
