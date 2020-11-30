using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestCameraMove : MonoBehaviour
{
    public float sensitivity = 10f;
    public float speedH = 2.0f;
    public float speedV = 2.0f;

    private float yaw = 0.0f;
    private float pitch = 0.0f;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        var c = Camera.main.transform;
        yaw += speedH * Input.GetAxis("Horizontal");
        pitch -= speedV * Input.GetAxis("Vertical");

        c.eulerAngles = new Vector3(pitch, yaw, 0.0f);
        //if (Input.GetMouseButtonDown(0))
        //    Cursor.lockState = CursorLockMode.Locked;


        if( Input.GetKeyDown(KeyCode.R) )
        {
            MainMenuManager.instance.OnClick_ShopMenu();
        }
    }
}
