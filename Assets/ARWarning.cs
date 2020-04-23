using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ARWarning : MonoBehaviour
{
    public GameObject warning;

    // Start is called before the first frame update
    void Start()
    {
        if (warning)
        {
            warning.SetActive(true);
            StartCoroutine(RoutineTimer());
        }
    }

    IEnumerator RoutineTimer()
    {
        yield return new WaitForSeconds(2);
        if (warning) warning.SetActive(false);
    }
}
