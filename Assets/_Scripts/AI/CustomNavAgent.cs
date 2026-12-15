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


    [System.NonSerialized]
    public Vector3 wallNormal = Vector3.zero;

    [System.NonSerialized]
    public Vector3 movementNormal = Vector3.up;

    public float slopeLimit = 80f;

    public LayerMask groundCheckMask = Physics.DefaultRaycastLayers;
    public LayerMask avoidLayerMask = Physics.DefaultRaycastLayers;

    [SerializeField] float _slerpSpeed = 5.0f;
    /// <summary>
    ///  Nav Agent
    /// </summary>
    public float inteligence { get; internal set; }

    internal Vector3        steeringTarget;
    internal Vector3         _desiredVelocity;

    internal float          baseOffset;
    internal Vector3        velocity;

    private Vector3         _destination;
    private bool            _isStopped = true;
    private GameManager     _gameManager;
    private Rigidbody       _rigidbody;
    private CapsuleCollider _collider;
    private Transform       _obstacle;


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

    public Vector3 ColliderPosition
    {
        get
        {
            return _rigidbody.transform.TransformPoint(_collider.center) + _rigidbody.position - _rigidbody.position;
        }

    }

    public Vector3 Velocity
    {
        get
        {
            return _rigidbody.linearVelocity;
        }

        set
        {
            _rigidbody.linearVelocity = value;
        }

    }

    public float Radius
    {
        get
        {
            if (_rigidbody != null)
            {
                return Mathf.Max(_rigidbody.transform.localScale.x, _rigidbody.transform.localScale.y, _rigidbody.transform.localScale.z) * _collider.radius;
            }
            else
            {
                return -1;
            }
        }

    }
    void Start()
    {
        _gameManager = Store.Get<GameManager>(Store.GameManager);
        _rigidbody = GetComponent<Rigidbody>();
        _collider = GetComponent<CapsuleCollider>();

        //StartCoroutine(DebugDraw());
    }

    private void FixedUpdate()
    {
        Debug.Log("[ai] NavAget FixedUpdate _rigidbody.velocity: " + _rigidbody.linearVelocity);
        //LimitMovement();
        Avoid();
    }

    int count = 0;
    int countDebug = 0;

    IEnumerator DebugDraw()
    {
        yield return new WaitForFixedUpdate();

        Vector3 origin = ColliderPosition;
        Debug.DrawLine(origin, origin + (Velocity.normalized), Color.red, 0f, false);
        if (_rigidbody)
        {
            //Debug.DrawLine(origin, origin + (RealVelocity.normalized), Color.green, 0f, false);
            Debug.DrawLine(origin, origin + (wallNormal), Color.yellow, 0f, false);
            Debug.DrawLine(origin, origin + (movementNormal), Color.blue, 0f, false);
        }

        //SteeringBasics.debugCross(colliderPosition, 0.5f, Color.red, 0, false);
        //Debug.Log(rb3D.velocity.magnitude);
        //Debug.Log(rb3D.velocity.y + " " + movementNormal.ToString("f4") + " " + wallNormal.ToString("f4") + " " + count);
        //Debug.Log("--------------------------------------------------------------------------------");

        count++;
        countDebug = 0;
        StartCoroutine(DebugDraw());
    }

    void LimitMovement()
    {
        Vector3 startVelocity = _rigidbody.linearVelocity;

        /* If we are currently on a wall then limit our movement */
        if (wallNormal != Vector3.zero && IsMovingInto(_rigidbody.linearVelocity, wallNormal))
        {
            _rigidbody.linearVelocity = LimitVelocityOnWall(_rigidbody.linearVelocity, wallNormal);
        }
        /* Else we have no wall or we are moving away from the wall so we will no longer be touching it */
        else
        {
            wallNormal = Vector3.zero;
        }

        /* Check if we are moving into a wall */
        for (int i = 0; i < 2; i++)
        {
            Vector3 direction = _rigidbody.linearVelocity.normalized;
            float dist = _rigidbody.linearVelocity.magnitude * Time.deltaTime;

            Vector3 origin = ColliderPosition;
            countDebug++;

            if (i == 0)
            {
                Debug.DrawRay(origin + Vector3.up * 0.05f * countDebug, direction, new Color(0.953f, 0.898f, 0.961f), 0f, false);
            }
            else if (i == 1)
            {
                Debug.DrawRay(origin + Vector3.up * 0.05f * countDebug, direction, new Color(0.612f, 0.153f, 0.69f), 0f, false);
            }
            else
            {
                Debug.DrawRay(origin + Vector3.up * 0.05f * countDebug, direction, new Color(0.29f, 0.078f, 0.549f), 0f, false);
            }

            RaycastHit hitInfo;

            /* Spherecast in the direction we are moving and check if we will hit a wall. Also check that we are
             * in fact moving into the wall (it seems that it is possible to clip the corner of a wall even 
             * though the char/spherecast is moving away from the wall) */
            if (SphereCast(direction, out hitInfo, dist, groundCheckMask.value, movementNormal) && IsWall(hitInfo.normal)
                && IsMovingInto(direction, hitInfo.normal))
            {
                /* Move up to the on coming wall */
                float moveUpDist = Mathf.Max(0, hitInfo.distance);
                _rigidbody.MovePosition(_rigidbody.position + (direction * moveUpDist));

                Vector3 projectedVel = LimitVelocityOnWall(_rigidbody.linearVelocity, hitInfo.normal);
                Vector3 projectedStartVel = LimitVelocityOnWall(startVelocity, hitInfo.normal);

                /* If we have a previous wall. And if the latest velocity is moving into the previous wall or if 
                 * our starting velocity projected onto this new wall is moving into the previous wall then stop
                 * movement */
                if (wallNormal != Vector3.zero && (IsMovingInto(projectedVel, wallNormal) || IsMovingInto(projectedStartVel, wallNormal)))
                {
                    Vector3 vel = Vector3.zero;
                    if (_rigidbody.useGravity)
                    {
                        vel.y = _rigidbody.linearVelocity.y;
                    }
                    _rigidbody.linearVelocity = vel;

                    break;
                }
                /* Else move along the wall */
                else
                {
                    _rigidbody.linearVelocity = projectedVel;

                    /* Make this wall the previous wall */
                    wallNormal = hitInfo.normal;
                }
            }
            else
            {
                break;
            }
        }
    }

    bool IsMovingInto(Vector3 dir, Vector3 normal)
    {
        return Vector3.Angle(dir, normal) > 90f;
    }

    bool IsWall(Vector3 surfNormal)
    {
        /* If the normal of the surface is greater then our slope limit then its a wall */
        return Vector3.Angle(Vector3.up, surfNormal) > slopeLimit;
    }

    Vector3 LimitVelocityOnWall(Vector3 velocity, Vector3 planeNormal)
    {
        Vector3 rightSlope = Vector3.Cross(planeNormal, Vector3.down);

        if (!_rigidbody.useGravity)
        {
            /* Make sure the direction against the wall is dictated by the X/Z direction of the
             * character and the wall normal. So even when the character's ground normal changes
             * the direction it is moving against the wall is not changed.
             *
             * Also make sure the magnitude of the movement along the wall is also dictated by
             * the X/Y direction of the character and the wall normal. This will is needed to 
             * keep the change in magnitude in sync with the change in direction. */

            float mag = velocity.magnitude;

            velocity.y = 0;

            /* Scale the original magnitude by how parallel the X/Z movement is to the wall's left/right direction */
            mag *= Mathf.Abs(Mathf.Cos(Vector3.Angle(velocity, rightSlope) * Mathf.Deg2Rad));

            Vector3 groundPlaneIntersection = Vector3.Cross(movementNormal, planeNormal);
            velocity = Vector3.Project(velocity, rightSlope);
            velocity = Vector3.Project(velocity, groundPlaneIntersection).normalized * mag;
        }
        else
        {
            /* Get vector pointing down the slope) */
            Vector3 downSlope = Vector3.Cross(rightSlope, planeNormal);

            /* Keep any downward movement (like gravity) */
            float yComponent = Mathf.Min(0f, _rigidbody.linearVelocity.y);

            /* Project the remaining movement on to the wall */
            Vector3 newVel = _rigidbody.linearVelocity;
            newVel.y = 0;
            newVel = Vector3.ProjectOnPlane(newVel, planeNormal);

            /* If the remaining movement is moving up the wall then make it only go left/right.
             * I believe this will be true for all  ramp walls but false for all ceiling walls */
            if (Vector3.Angle(downSlope, newVel) > 90f)
            {
                newVel = Vector3.Project(newVel, rightSlope);
            }

            /* Add the downward movement back in and make sure we are still moving along the wall
             * so future sphere casts won't hit this wall */
            newVel.y = yComponent;
            newVel = Vector3.ProjectOnPlane(newVel, planeNormal);

            velocity = newVel;
        }


        return velocity;
    }

    public void Avoid()
    {
        if( _rigidbody.linearVelocity.magnitude > 0.1f )
        {
            //RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.5f, transform.forward, 0.25f, avoidLayerMask);

            // 정면으로 raycasting을 해서 벽 같은 것이 있을 경우에는 보이지 않아야 하기 때문에 가장 가까운 collision이 무엇인지 탐색한다.
            Vector3 origin = ColliderPosition;
            RaycastHit hit;
            //if (Physics.Raycast(origin, transform.TransformDirection(Vector3.forward), out hit, 1f, avoidLayerMask))
            if( Physics.SphereCast(origin, 0.5f, transform.TransformDirection(Vector3.forward), out hit,  0.5f, avoidLayerMask) )
            {
                if (hit.rigidbody.transform.root != transform.root)
                {
                    Debug.Log("[ai] hit name: " + hit.collider.name);
                    Quaternion quaternion = Quaternion.identity;
                    Debug.Log("[ai] quaternion: " + quaternion);

                    Vector3 cross = Vector3.Cross(transform.forward, Vector3.up);
                    float angle;
                    if (cross.z < 0)
                    {
                        angle = transform.rotation.eulerAngles.z - 90;
                    }
                    else
                    {
                        angle = transform.rotation.eulerAngles.z + 90;
                    }
                    Debug.Log("[ai] right: " + cross + ", angle:" + angle);
                    quaternion.eulerAngles = new Vector3(0, angle, 0);
                    Debug.Log("[ai] transform: " + transform.rotation.eulerAngles + ", quaternion.eulerAngles:" + quaternion.eulerAngles);
                    //_rigidbody.MoveRotation(quaternion); //  Quaternion.Slerp(transform.rotation, quaternion, Time.deltaTime));
                    _rigidbody.MoveRotation(Quaternion.Slerp(transform.rotation, quaternion, Time.deltaTime * _slerpSpeed));
                }
            }
        }
    }

    /* Make the spherecast offset slightly bigger than the max allowed collider overlap. This was
     * known as Physics.minPenetrationForPenalty and had a default value of 0.05f, but has since
     * been removed and supposedly replaced by Physics.defaultContactOffset/Collider.contactOffset.
     * My tests show that as of Unity 5.3.0f4 this is not %100 true and Unity still seems to be 
     * allowing overlaps of 0.05f somewhere internally. So I'm setting my spherecast offset to be
     * slightly bigger than 0.05f */
    readonly float spherecastOffset = 0.051f;

    bool SphereCast(Vector3 dir, out RaycastHit hitInfo, float dist, int layerMask, Vector3 planeNormal = default(Vector3))
    {
        dir.Normalize();

        /* Make sure we use the collider's origin for our cast (which can be different
         * then the transform.position).
         *
         * Also if we are given a planeNormal then raise the origin a tiny amount away
         * from the plane to avoid problems when the given dir is just barely moving  
         * into the plane (this can occur due to floating point inaccuracies when the 
         * dir is calculated with cross products) */
        Vector3 origin = ColliderPosition + (planeNormal * 0.001f);

        /* Start the ray with a small offset from inside the character, so it will
         * hit any colliders that the character is already touching. */
        origin += -spherecastOffset * dir;

        float maxDist = (spherecastOffset + dist);

        if (Physics.SphereCast(origin, Radius, dir, out hitInfo, maxDist, layerMask))
        {
            /* Remove the small offset from the distance before returning*/
            hitInfo.distance -= spherecastOffset;
            return true;
        }
        else
        {
            return false;
        }
    }

    public void SetDestination(Vector3 position)
    {
        //Debug.Log("[ai] SetDestination: " + position);
        _destination = position;
    }

    public Vector3 GetRandomWaypointPosition()
    {
        float radius = 4 + 2*(1-inteligence);
        Vector2 randPos = UnityEngine.Random.insideUnitCircle * radius;
        Vector3 p = _gameManager.player.transform.position + _gameManager.player.transform.forward * (radius/2.0f);
        Vector3 position = p + new Vector3(randPos.x, 0, randPos.y);
        //Debug.Log("[ai] GetRandomWaypointPosition: " + position);
        return position;
    }

    bool isColliding = false;
    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.tag == "AI Entity")
        {
            isColliding = true;
            Debug.Log("[ai] OnCollisionEnter: " + collision.collider.gameObject.name);
        }

    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.collider.tag == "AI Entity")
            isColliding = false;
    }
}
