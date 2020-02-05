using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PanelAnimationHandler : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnAnimationEnd()
    {
        Debug.Log("[OnAnimationEnd] name:" + gameObject.name);
        //if (IsInWeapons(currentPanel))
        //{
        //    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
        //    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", false, 0f);
        //}
        //else if (nextPanel && IsInWeapons(nextPanel))
        //{
        //    MessageDispatcher.RemoveMessage("OnShow", "WeaponShop");
        //    MessageDispatcher.SendMessage(null, "OnShow", "WeaponShop", true, 0.5f);
        //}
    }
}
