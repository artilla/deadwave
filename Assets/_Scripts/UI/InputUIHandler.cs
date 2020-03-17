using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;

public class InputUIHandler : ViewModel
{
    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        switch (state.Current)
        {
            case GameState.State.Normal:
                FadeIn();
                break;
            default:
                FadeOut();
                break;
        }
    }
}
