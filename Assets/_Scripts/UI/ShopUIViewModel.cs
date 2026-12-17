using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using Core;
using DeadWave;
using Michsky.UI.Frost;
using UnityEngine;

public class ShopUIViewModel : ViewModel
{
    public TopPanelHandler  _topPanelHandler;
    public Camera           _fpsCamera;
    public Camera           _weaponCamera;
    public Camera           _shopCamera;
    private Animator        _animator;


    protected override void Awake()
    {
        base.Awake();
        _animator = GetComponent<Animator>();
        _topPanelHandler = GetComponent<TopPanelHandler>();
    }

    protected override void OnGameStateChanged(IMessage rMessage)
    {
        GameState state = (GameState)rMessage.Data;
        switch (state.Current)
        {
            case GameState.State.Paused:
                if (state.Sub == GameState.SubState.Shop)
                {
                    _fpsCamera.enabled = false;
                    _weaponCamera.enabled = false;
                    _shopCamera.enabled = true;
                    if (this.canvasGroup && this.canvasGroup.alpha < 1)
                    {
                        _animator.Play("CanvasFadeIn");
                    }
                    // Show Shop UI
                    _topPanelHandler.Init();
                    var shop = GetComponentInChildren<CustomShopManager>(true);
                    if (shop) shop.OpenCoins();
                }
                break;
            default:
                _fpsCamera.enabled = true;
                _weaponCamera.enabled = true;
                _shopCamera.enabled = false;
                if (this.canvasGroup && this.canvasGroup.alpha > 0)
                {
                    _animator.Play("CanvasFadeOut");
                }
                break;
        }
    }
}
