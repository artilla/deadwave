using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using ARFPS;
using Input = UnityEngine.Input;
using ARZombieShooter;

public class TestUnit : MonoBehaviour
{
    public 
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown("space"))
        {
            print("space key was pressed");
            //TakeDamage(10);
            //MessageDispatcher.SendMessage("LevelManager", "LevelCompleted");

            Store.Get<LevelManager>(Store.LevelManager).OnLevelCompleted();
        }

        // for test
        if (Input.GetKeyDown(KeyCode.Z))
        {
            Store.Get<GameUIManager>(Store.GameUIManager).OnCoinsClicked();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            Store.Get<GameUIManager>(Store.GameUIManager).OnLevelCompleted();
        }

    }
}
