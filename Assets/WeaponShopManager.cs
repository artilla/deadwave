using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;

public class WeaponShopManager : MonoBehaviour
{
    public GameObject detailPanel;
    
    void Start()
    {
        detailPanel.SetActive(false);
    }
    
    private void OnEnable()
    {
        Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
        MessageDispatcher.AddListener("WeaponShop", "OnShow",  OnShow, true);
    }

    private void OnDisable()
    {
        MessageDispatcher.RemoveListener("WeaponShop", "OnShow", OnShow, true);
    }

    public void OnShow(IMessage rMessage)
    {
        bool flag = (bool)rMessage.Data;
        Debug.Log("[WeaponShopManager] [OnShow] " + flag);
        if (detailPanel)
        {
            detailPanel.SetActive(flag);
        }
    }
}
