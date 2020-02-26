using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using Core;
using TMPro;
using SIS;

public class PlayerUIHandler : ViewModel
{
    public TextMeshProUGUI fundsText;

    public GameObject[] hideOnMenu;
    
    protected override void Awake()
    {
        base.Awake();
    }
    
    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        Debug.Log("[PlayerUIHandler] OnGameStateChanged: " + state.Current);
        switch (state.Current)
        {
            case GameState.State.Normal:
                if( fundsText )
                {
                    fundsText.text = DBManager.GetFunds("coins").ToString();
                }
                FadeIn();
                break;
            default:
                FadeOut();
                break;

        }
    }
}
