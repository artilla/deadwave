using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;

public class InputUIHandler : ViewModel
{
    protected override void Awake()
    {
        Debug.Log("[InputUIHandler] Awake");
        base.Awake();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        Debug.Log("[InputUIHandler] OnGameStateChanged: " + rMessage.Data);
        GameState state = (GameState)rMessage.Data;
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
