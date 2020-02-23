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

    private CanvasGroup _canvasGroup;

    #region MonoBehaviour

    private void OnEnable()
    {
        //Debug.Log("[OnEnable]");
        MessageDispatcher.AddListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.AddListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
    }

    private void OnDisable()
    {
        //Debug.Log("[OnDisable]");
        MessageDispatcher.RemoveListener("Ammo", OnAmmoUpdated, true);
        MessageDispatcher.RemoveListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
    }

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup)
        {
            _canvasGroup.alpha = 0;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
        }
    }

    #endregion

    void OnAmmoUpdated(IMessage rMessage)
    {
        //Debug.Log("OnAmmoUpdated" + rMessage.Data);
        float data = (float)rMessage.Data;
        if ((int)data == -1)
        {
            if( _canvasGroup )
            {
                _canvasGroup.alpha = 0;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        } else
        {
            if (_canvasGroup && _canvasGroup.alpha != 1)
            {
                _canvasGroup.alpha = 1;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }
            clipCount.text = rMessage.Data.ToString();
        }
        //bulletCount.text = (string)rMessage.Data.bulletCount;
        //clipCount.text = (string)rMessage.Data.clipCount;
    }

    void OnCurrentAmmoUpdated(IMessage rMessage)
    {
        //Debug.Log("[OnCurrentAmmoUpdated] count: " + rMessage.Data);
        bulletCount.text = rMessage.Data.ToString();
        //clipCount.text = (string)rMessage.Data.clipCount;
    }
}
