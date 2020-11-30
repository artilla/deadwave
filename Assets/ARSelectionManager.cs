using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ARSelectionManager : MonoBehaviour
{
    [SerializeField]
    private Camera arCamera;

    [SerializeField]
    private float rayRadus = 0.2f;

    [SerializeField]
    private float rayDistanceFromCamera = 10.0f;

    [SerializeField]
    private ARSelectableMenu selectedMenu;

    // Start is called before the first frame update
    void Start()
    {
        if( arCamera == null )
        {
            arCamera = Camera.main;
        }
    }

    // Update is called once per frame
    void Update()
    {

        // creates a ray from the screen point origin 
        //Ray ray = arCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        Ray ray = new Ray(arCamera.transform.position, arCamera.transform.forward);
        RaycastHit hitObject;
        if (Physics.Raycast(ray, out hitObject, rayDistanceFromCamera))
        {
            Debug.DrawRay(ray.origin, ray.direction * 10f, Color.red, 5f);

            ARSelectableMenu menu = hitObject.transform.GetComponent<ARSelectableMenu>();
            if (menu != null && menu != selectedMenu)
            {
                Debug.Log("hit menu: " + menu + ", sel: " + selectedMenu);
                if (selectedMenu)
                {
                    selectedMenu.ToggleCanvas(false);
                    selectedMenu = null;
                }

                menu.ToggleCanvas(true);
                selectedMenu = menu;
            }
        }
        else
        {
            if( selectedMenu )
            {
                Debug.Log("not selectedMenu: " + selectedMenu);
                selectedMenu.ToggleCanvas(false);
                selectedMenu = null;
            }
        }
    }
}
