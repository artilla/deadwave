using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;

public class AmmoEventHandler : MonoBehaviour
{
    #region GUI Components
    [SerializeField] private Text bulletCount;
    [SerializeField] private Text clipCount;
    #endregion

    #region MonoBehaviour

    private void OnEnable()
    {
        Debug.Log("[OnEnable]");
        MessageDispatcher.AddListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.AddListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
    }

    private void OnDisable()
    {
        Debug.Log("[OnDisable]");
        MessageDispatcher.RemoveListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.RemoveListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    #endregion

    void OnAmmoUpdated(IMessage rMessage)
    {
        Debug.Log("OnAmmoUpdated" + rMessage.Data);
        clipCount.text = rMessage.Data.ToString();
        //bulletCount.text = (string)rMessage.Data.bulletCount;
        //clipCount.text = (string)rMessage.Data.clipCount;
    }

    void OnCurrentAmmoUpdated(IMessage rMessage)
    {
        Debug.Log("[OnCurrentAmmoUpdated] count: " + rMessage.Data);
        bulletCount.text = rMessage.Data.ToString();
        //clipCount.text = (string)rMessage.Data.clipCount;
    }
}
