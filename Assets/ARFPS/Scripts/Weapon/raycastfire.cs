using UnityEngine;
using System.Collections;

namespace ARFPS
{
    public class raycastfire : MonoBehaviour
    {
        public float force = 500f;
        public float damage = 50f;
        public float range = 100f;
        public float headShotMultiplier = 2.0f;

        [Tooltip("How damage is diluted over the range of the weapon.")]
        [SerializeField] protected AnimationCurve _damageAttenuation = new AnimationCurve();

        [Tooltip("How force is diluted over the range of the weapon.")]
        [SerializeField] protected AnimationCurve _forceAttenuation = new AnimationCurve();

        public LayerMask mask;
        public int projectilecount = 1;
        public float inaccuracy = 0.1f;

        public GameObject impactnormal;
        public GameObject impactconcrete;
        public GameObject impactwood;
        public GameObject impactblood;
        public GameObject impactwater;
        public GameObject impactmetal;
        public GameObject impactglass;
        public GameObject impactdust;

        public GameObject impactmeleenormal;

        // --------------------------------------------------------------------------------------------
        // Name :   GetAttenuatedDamage
        // Desc :   Given a distance in meters and a body part string ("Head" or "Body") will return
        //          the damage that weapon does to that body part 
        // --------------------------------------------------------------------------------------------
        public int GetAttentuatedDamage(string bodyPart, float distance)
        {
            float normalizedDistance = Mathf.Clamp(distance / range, 0.0f, 1.0f);

            //Debug.Log("[hit] distance: " + distance + ", range: " + range + ", normalizedDistance: " + normalizedDistance);

            if (bodyPart.Equals("Head"))
                return (int)(_damageAttenuation.Evaluate(normalizedDistance) * (damage * headShotMultiplier));
            else
                return (int)(_damageAttenuation.Evaluate(normalizedDistance) * damage);

        }

        // ---------------------------------------------------------------------------------------------
        // Name :   GetAttenuatedForce
        // Desc :   Given a distance to a target return the amount of force that will be recieved 
        //          from this weapon at this distance
        // ---------------------------------------------------------------------------------------------
        public float GetAttentuatedForce(float distance)
        {
            if (force == 0.0f) return 0.0f;
            else
                return _forceAttenuation.Evaluate(Mathf.Clamp(distance / range, 0.0f, 1.0f)) * force;
        }

        private void Update()
        {
            Vector3 forward = transform.TransformDirection(Vector3.forward) * 20;
            Debug.DrawRay(transform.position, forward, Color.green);
        }

        private void DispatchHit(Dispatcher target, Dispatcher shooter, float amount, Vector3 impulse,
            RaycastHit hit, Vector3 direction)
        {
            if (target is ZombieHandler zombie)
                zombie.OnHit(shooter, amount, impulse, hit, transform.position, transform.rotation, direction);
            else
                target.Dispatch("OnHit", new object[] { shooter, amount, impulse, hit,
                    transform.position, transform.rotation, direction });
        }

        public void fireMelee(Dispatcher shooter = null)
        {
            Vector3 fwrd = transform.forward;

            Ray ray = new Ray(transform.position, fwrd);
            RaycastHit hit;

            LevelManager.SyncBeforeQuery();
            if (Physics.Raycast(ray, out hit, 3f, mask))
            {
                Dispatcher damageHandler = hit.transform.GetComponentInParent<Dispatcher>();
                //Debug.Log("[hit]: damageHandler: " + damageHandler + ", hit.transform.: " + hit.transform);
                if (damageHandler)
                {
                    float damage = GetAttentuatedDamage(hit.transform.tag, hit.distance);
                    Vector3 _force = ray.direction * GetAttentuatedForce(hit.distance);
                    //Debug.Log("[hit]: _force: " + _force + ", damage: " + damage);
                    //Debug.Break();
                    DispatchHit(damageHandler, shooter, damage, _force, hit, ray.direction);
                } else
                {
                    if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(500 * fwrd, hit.point);
                    hit.transform.SendMessageUpwards("Damage", 100f, SendMessageOptions.DontRequireReceiver);
                    GameObject decal;
                    if (hit.transform.tag == "flesh")
                    {
                        decal =
                            Instantiate(impactblood, hit.point,
                                Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }

                    else if (hit.transform.tag == "Untagged")
                    {
                        decal = Instantiate(impactmeleenormal, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "dirt")
                    {
                        decal =
                            Instantiate(impactdust, hit.point,
                                Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "concrete")
                    {
                        decal = Instantiate(impactconcrete, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }

                    else if (hit.transform.tag == "metal")

                    {
                        decal = Instantiate(impactmeleenormal, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }

                    else if (hit.transform.tag == "wood")
                    {
                        decal = Instantiate(impactmeleenormal, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                }
            }
        }

        public void fire(Dispatcher shooter=null)
        {
            // All rays in this volley start from the same physics snapshot.
            LevelManager.SyncBeforeQuery();
            for (int i = 0; i < projectilecount; i++)
            {
                firebullet(shooter);
            }
        }

        void firebullet(Dispatcher shooter)
        {
            Vector3 fwrd = transform.forward;

            Vector3 camUp = transform.up;
            Vector3 camRight = transform.right;

            Vector3 wantedvector = fwrd;
            //wantedvector += Random.Range(-inaccuracy, inaccuracy) * camUp + Random.Range(-inaccuracy, inaccuracy) * camRight;
            Ray ray = new Ray(transform.position, wantedvector);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, range, mask))
            {
                //Debug.Log("[hit] !!! name: " + hit.transform.name + ", tag: " + hit.transform.tag);

                // GameObject line;
                // line = Instantiate(lineprefab, transform.position, transform.rotation) as GameObject;
                // LineRenderer linerender = line.GetComponent<LineRenderer>();
                // linerender.SetPosition(0, currentmuzzle.transform.position);
                // linerender.SetPosition(1, hit.point);

                //if (hit.rigidbody) hit.rigidbody.AddForceAtPosition(force * fwrd, hit.point);
                Dispatcher damageHandler = hit.transform.GetComponentInParent<Dispatcher>();
                //Debug.Log("[hit]: damageHandler: " + damageHandler + ", hit.transform.: " + hit.transform);
                if (damageHandler)
                {
                    float damage = GetAttentuatedDamage(hit.transform.tag, hit.distance);
                    Vector3 _force  = ray.direction * GetAttentuatedForce(hit.distance);
                    //Debug.Log("[hit]: _force: " + _force + ", damage: " + damage);
                    //Debug.Break();
                    DispatchHit(damageHandler, shooter, damage, _force, hit, ray.direction);
                }
                else
                {
                    // explosive object 들이 message를 받는다.
                    hit.transform.SendMessage("Damage", damage, SendMessageOptions.DontRequireReceiver);

                    GameObject decal;

                    if (hit.transform.tag == "Untagged")
                    {
                        decal = Instantiate(impactnormal, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "dirt")
                    {
                        decal = Instantiate(impactdust, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "concrete")
                    {
                        decal = Instantiate(impactconcrete, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }

                    else if (hit.transform.tag == "metal")

                    {
                        decal = Instantiate(impactmetal, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }

                    else if (hit.transform.tag == "wood")
                    {
                        decal = Instantiate(impactwood, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "water")
                    {
                        decal = Instantiate(impactwater, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "glass")
                    {
                        decal = Instantiate(impactglass, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;

                        decal.transform.parent = hit.transform;
                    }
                    else if (hit.transform.tag == "flesh")
                    {
                        // if (hit.transform.GetComponent<bodypart>() != null)
                        // {
                        //     hit.transform.GetComponent<bodypart>().hitvector = force * fwrd;
                        // }

                        decal = Instantiate(impactblood, hit.point,
                            Quaternion.FromToRotation(-Vector3.forward, hit.normal)) as GameObject;
                    }
                }
            }
        }
    }
}