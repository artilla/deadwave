using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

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

            Binder<ILevelManager>.Bind().OnLevelCompleted.Invoke();
        }
    }
}
