using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using Core;
using DeadWave;
using Michsky.UI.Frost;
using UnityEngine;

public class ShopUIViewModel : ViewModel
{
    public TopPanelHandler  _topPanelManager;

    private Animator        _animator;


    protected override void Awake()
    {
        base.Awake();
        _animator = GetComponent<Animator>();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        switch (state.Current)
        {
            case GameState.State.Paused:
                if (state.Sub == GameState.SubState.Shop)
                {
                    if (this.canvasGroup && this.canvasGroup.alpha < 1)
                    {
                        _animator.Play("CanvasFadeIn");
                    }

                    //_topPanelManager.Init();
                }
                break;
            default:
                if (this.canvasGroup && this.canvasGroup.alpha > 0)
                {
                    _animator.Play("CanvasFadeOut");
                }
                break;
        }
    }
}
