using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DebugBar : MonoBehaviour
{
    public TextMeshProUGUI text;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if( text )
        {
            text.text = "" + transform.root.transform.position + "\n" + transform.root.transform.localPosition;
        }
    }
}
