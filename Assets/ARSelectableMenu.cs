using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ARSelectableMenu : MonoBehaviour
{
    [SerializeField]
    private Canvas canvasComponent;

    bool selected = false;
    // Start is called before the first frame update
    void Start()
    {
        canvasComponent.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ToggleCanvas(bool flag)
    {
        if( flag != selected )
        {
            canvasComponent.gameObject.SetActive(flag);
            selected = flag;
        }
    }
}
