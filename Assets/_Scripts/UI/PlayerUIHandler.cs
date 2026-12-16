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
        DBManager.updatedDataEvent += RefreshBalance;
    }

    protected override void OnDestroy()
    {
        DBManager.updatedDataEvent -= RefreshBalance;
        base.OnDestroy();
    }

    void RefreshBalance(string id)
    {
        if (fundsText && DBManager.Ready)
            fundsText.text = DBManager.GetFunds("coins").ToString();
    }
    
    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        switch (state.Current)
        {
            case GameState.State.Normal:
                RefreshBalance(null);
                FadeIn();
                break;
            default:
                FadeOut();
                break;

        }
    }
}
