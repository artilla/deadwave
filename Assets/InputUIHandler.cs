using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using Core;

public class InputUIHandler : ViewModel
{
    private CanvasGroup canvasGroup;

    protected override void Awake()
    {
        Debug.Log("[InputUIHandler] Awake");
        base.Awake();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        Debug.Log("[InputUIHandler] OnGameStateChanged: " + rMessage.Data);
        GameState state = (GameState)rMessage.Data;
        Debug.Log("this.canvasGroup: " + this.canvasGroup);
        switch (state.Current)
        {
            case GameState.State.Paused:
            case GameState.State.GameOver:
                this.canvasGroup.alpha = 0;
                break;
            case GameState.State.Normal:
                this.canvasGroup.alpha = 1;
                break;
        }
    }
}
