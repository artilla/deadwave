using UnityEngine;
using System.Collections;

public class GrenadeThrower : MonoBehaviour
{
    public float throwforce = 200.0f;
    
    public AnimationClip    grenadethrowAnim;
    public GameObject       projectile;
    public AudioClip        grenadethrowSound;
    public AudioSource      myAudioSource;
    public GameObject       grenadedisable;
    public GameObject       player;
    Animation               myanimation;

    void Awake()
    {
        myanimation = GetComponent<Animation>();   
    }

    public void ThrowStuff(Dispatcher dispatcher = null)
    {
        Debug.Log("[hit] throwstuff");
        grenadedisable.SetActive(true);
        if (!myanimation.isPlaying)
        {
            StartCoroutine(throwprojectile(dispatcher));
            myAudioSource.clip = grenadethrowSound;
            myAudioSource.pitch = 0.9f + 0.1f * Random.value;
            myAudioSource.Play();
            myanimation.clip = grenadethrowAnim;
            myanimation.Play();
        }
    }

    IEnumerator throwprojectile(Dispatcher dispatcher)
    {
        Debug.Log("[hit] throwprojectile");
        yield return new WaitForSeconds(myanimation[grenadethrowAnim.name].length* 0.72f);
        grenadedisable.SetActive(false);
        GameObject grenadeInstance = Instantiate(projectile, (transform.position + Vector3.forward * 0.4f), transform.rotation) as GameObject;
        yield return null;
        grenadeInstance.GetComponent<Rigidbody>().AddRelativeForce(0f, throwforce / 4f, throwforce);
        grenadeInstance.GetComponent<Rigidbody>().AddRelativeTorque(500, 20, 800);
        grenadeInstance.transform.localRotation = transform.localRotation * Quaternion.Euler(0, Random.Range(-90f, 90f), 0);
        grenade g = grenadeInstance.GetComponent<grenade>();
        if( g ) {
            g.Owner = dispatcher;
        }
    }
}

