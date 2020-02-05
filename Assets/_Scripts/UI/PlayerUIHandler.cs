using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using UnityEngine;
using Core;

public class PlayerUIHandler : ViewModel
{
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
            case GameState.State.Paused:
            case GameState.State.GameOver:
                FadeOut();
                break;
            case GameState.State.Normal:
                FadeIn();
                break;
        }
    }
}
