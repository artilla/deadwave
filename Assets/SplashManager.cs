using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashManager : MonoBehaviour
{
    private void Start()
    {
        Invoke("LoadScene", 1f);
    }

    public void LoadScene()
    {
        SceneManager.LoadSceneAsync("ARMainMenu");
    }
}
