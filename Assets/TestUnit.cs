using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using ARFPS;
using Input = UnityEngine.Input;
using ARZombieShooter;
using Core;
using UnityEngine.SceneManagement;

public class TestUnit : MonoBehaviour
{
    public PlayerHandler _playerHandler;
    public Camera fpsCamera;
    public Camera arCamera;

    private float timer;

    // Start is called before the first frame update
    void Start()
    {

    }

    public void LoadHome()
    {
        SceneManager.LoadScene("Start");
    }

    public void LoadMainHome()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void LoadLevel()
    {
        SceneManager.LoadScene("New Scene");
    }

    // Update is called once per frame
    void Update()
    {
        //if( Time.timeSinceLevelLoad - timer > 5 )
        //{
        //    Debug.Log("[ar] fps.FOV: " + fpsCamera.fieldOfView);
        //    Debug.Log("[ar]  ar.FOV: " + arCamera.fieldOfView);
        //    timer = Time.timeSinceLevelLoad;
        //}
#if UNITY_EDITOR
        if (Input.GetKeyDown("space"))
        {
            print("space key was pressed");
            //TakeDamage(10);
            //MessageDispatcher.SendMessage("LevelManager", "LevelCompleted");
            //Store.Get<LevelManager>(Store.LevelManager).OnLevelCompleted();

            //if (_playerHandler)
            //{
            //    _playerHandler.Test();
            //}
        }

        // for test
        if (Input.GetKeyDown(KeyCode.Z))
        {
            Store.Get<GameUIManager>(Store.GameUIManager).OnCoinsClicked();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {

            //LevelManager.instance.Test();
            if (_playerHandler)
            {
                _playerHandler.Test();
            }

        }
#endif
    }

    public void OnClick(int index)
    {
        Debug.Log("OnClick index: " + index);
    }
}
