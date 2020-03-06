using UnityEngine;
using System.Collections;

public class grenade : MonoBehaviour {
    public Transform explosion;
    public Dispatcher Owner;

    public float waitTime = 2.0f;
	
    void Start() {
        StartCoroutine (waitanddestroy());
    }
	
    void explode() 
    {
        Debug.Log("[hit] explode");
        Transform go = Instantiate(explosion, transform.position, Quaternion.identity) as Transform;
        explosionForce ef = go.gameObject.GetComponent<explosionForce>();
        if (ef) {
            ef.Owner = Owner;
        }
        Destroy (gameObject);
    }

    IEnumerator waitanddestroy ()
    {
        Debug.Log("[hit] waitanddestroy");
        yield return new WaitForSeconds (waitTime);
        explode ();
    }

    private void OnCollisionEnter(Collision collision)
    {            
        transform.SetParent(collision.collider.transform); 
    }


}