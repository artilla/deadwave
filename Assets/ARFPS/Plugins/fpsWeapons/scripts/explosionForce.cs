using UnityEngine;
using System.Collections;
using System;

public class explosionForce : MonoBehaviour {
    public float        radius = 5.0f;
    public float        power = 100.0f;
    public float        waitTime = 0.1f;
    public float        damage = 150f;
    public AudioClip    explodeSound;
    public Dispatcher   _owner;
    public LayerMask    _layerMask;

    private AudioSource myaudio;

    public Dispatcher Owner
    {
        get { return _owner;  }
        set { _owner = value; }
    }

    void Start () {	
        myaudio = GetComponent<AudioSource>();

        Destroy (gameObject, 10f);

        myaudio.clip = explodeSound;
        myaudio.pitch = 0.8f + 0.2f * UnityEngine.Random.value;
        myaudio.PlayOneShot(myaudio.clip);
        StartCoroutine (Explodeforce(waitTime));
    }

    IEnumerator Explodeforce(float waitTime)
    {
        Debug.Log("[hit] Explodeforce");
        yield return new WaitForSeconds(waitTime);
        Vector3 explosionPos = transform.position;
        //Instantiate(debris, transform.position + new Vector3(0f,1f,0f), transform.rotation);
        ARFPS.LevelManager.SyncBeforeQuery();
        Collider[] colliders = Physics.OverlapSphere(explosionPos, radius, _layerMask);
        //ArraySegment<Collider> temp = new ArraySegment<Collider>(colliders, 0, UnityEngine.Random.Range(1, colliders.Length/2));
        int count = UnityEngine.Random.Range(colliders.Length * 1/3, colliders.Length * 2/3);
        Debug.Log("[hit]: colliders: " + colliders.Length + ", count: " + count);
        System.Random rnd = new System.Random();
        for (int i = 0; i < count; i++)
        {
            int index = rnd.Next(0, colliders.Length);
            Collider hit = colliders[index];
            // An earlier pick in this blast may have blown the limb off. Its colliders are
            // off now and no longer report a rigidbody.
            if (!hit || !hit.enabled) continue;
            Vector3 direction = explosionPos - hit.transform.position;
            float proximity = direction.magnitude;
            float effect = 1 - (proximity / radius);

            Dispatcher damageHandler = hit.transform.GetComponentInParent<Dispatcher>();
            // Loot and the player are dispatchers too, but only zombies take blast damage.
            if (damageHandler && !(damageHandler is ARFPS.ZombieHandler)) continue;
            Debug.Log("[hit]: damageHandler: " + damageHandler + ", hit.transform: " + hit.transform);
            if (damageHandler)
            {
                float finalDamage = Mathf.Abs(damage * effect);
                Vector3 _force = transform.forward * effect;
                Debug.Log("[hit]: _force: " + _force + ", finalDamage: " + finalDamage);
                damageHandler.Dispatch("OnExplosion",
                    new object[] { _owner, finalDamage, _force,
                        hit.gameObject.transform,
                        hit.gameObject.transform.parent,
                        hit.transform.position, hit.transform.forward, explosionPos,
                        Quaternion.LookRotation(direction), direction, hit.attachedRigidbody });
                //public void OnExplosion(Dispatcher dispatcher, float damage, Vector3 force,
                //                        Transform hitBodyPart, Transform hitParent,
                //                        Vector3 point, Vector3 hitNormal, Vector3 origin,
                //                        Quaternion rot, Vector3 direction, Rigidbody rigidbody)
            }
            else
            {
                hit.transform.SendMessageUpwards("Damage", Mathf.Abs(damage * effect), SendMessageOptions.DontRequireReceiver);
            }
            //if (hit.GetComponent<Rigidbody>() != null)
            //{
            //    Rigidbody rb = hit.GetComponent<Rigidbody>();
            //    rb.AddExplosionForce(power, explosionPos, radius, 3.0f);
            //}
        }
        //foreach (Collider hit in temp) 
        //{
        //    Vector3 direction = explosionPos - hit.transform.position;
        //    float proximity = direction.magnitude;
        //    float effect = 1 - (proximity / radius);

        //    Dispatcher damageHandler = hit.transform.GetComponentInParent<Dispatcher>();
        //    Debug.Log("[hit]: damageHandler: " + damageHandler + ", hit.transform: " + hit.transform);
        //    if (damageHandler)
        //    {
        //        float finalDamage = Mathf.Abs(damage * effect);
        //        Vector3 _force = transform.forward * effect;
        //        Debug.Log("[hit]: _force: " + _force + ", finalDamage: " + finalDamage);
        //        damageHandler.Dispatch("OnExplosion",
        //            new object[] { _owner, finalDamage, _force,
        //                hit.gameObject.transform,
        //                hit.gameObject.transform.parent,
        //                hit.transform.position, hit.transform.forward, explosionPos,
        //                Quaternion.LookRotation(direction), direction, hit.attachedRigidbody });
        ////public void OnExplosion(Dispatcher dispatcher, float damage, Vector3 force,
        ////                        Transform hitBodyPart, Transform hitParent,
        ////                        Vector3 point, Vector3 hitNormal, Vector3 origin,
        ////                        Quaternion rot, Vector3 direction, Rigidbody rigidbody)
        //    } else {
        //        hit.transform.SendMessageUpwards("Damage", Mathf.Abs(damage * effect), SendMessageOptions.DontRequireReceiver);
        //    }
        //    //if (hit.GetComponent<Rigidbody>() != null)
        //    //{
        //    //    Rigidbody rb = hit.GetComponent<Rigidbody>();
        //    //    rb.AddExplosionForce(power, explosionPos, radius, 3.0f);
        //    //}
        //}
    }

	

}