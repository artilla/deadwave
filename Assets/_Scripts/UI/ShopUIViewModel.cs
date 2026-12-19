using System.Collections;
using System.Collections.Generic;
using com.ootii.Messages;
using Core;
using ARZombieShooter;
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
    CampFacilities resultShop;
    bool landscapeShop;

    // A landscape session keeps the existing shop. If rotated mid-visit, transfer its tab
    // to the responsive store, which can rotate back without losing a pending purchase.
    void Update()
    {
        if (!landscapeShop || !PortraitLayout.Active) return;
        var shop = GetComponentInChildren<CustomShopManager>(true);
        var tab = CampFacilities.Page.Coins;
        if (shop)
        {
            var tabs = shop.coinScrollView.GetComponentInParent<TopPanelManager>(true);
            if (tabs && tabs.currentPanelIndex >= 0 && tabs.currentPanelIndex < tabs.panels.Count)
            {
                var panel = tabs.panels[tabs.currentPanelIndex].transform;
                if (shop.weaponScrollView.transform.IsChildOf(panel)) tab = CampFacilities.Page.Armory;
                else if (shop.itemScrollView.transform.IsChildOf(panel)) tab = CampFacilities.Page.Items;
            }
        }
        landscapeShop = false;
        _animator.Play("CanvasFadeOut");
        _shopCamera.enabled = false;
        resultShop = ARFPS.LevelManager.instance.Guidance.ResultShop;
        resultShop.Open(tab);
    }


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
                    if (state.Old == GameState.State.GameOver || PortraitLayout.Active)
                    {
                        resultShop = ARFPS.LevelManager.instance.Guidance.ResultShop;
                        var weapon = GameUIManager.instance.ShopWeapon;
                        resultShop.Open(weapon == null ? CampFacilities.Page.Coins : CampFacilities.Page.Armory, weapon);
                        break;
                    }
                    landscapeShop = true;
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
                landscapeShop = false;
                if (resultShop)
                {
                    resultShop.Close();
                    resultShop = null;
                }
                // Keep the last death frame behind the results fade until Restart or Continue.
                bool defeated = state.Current == GameState.State.GameOver && state.Sub == GameState.SubState.Fail;
                _fpsCamera.enabled = !defeated;
                _weaponCamera.enabled = !defeated;
                _shopCamera.enabled = false;
                if (this.canvasGroup && this.canvasGroup.alpha > 0)
                {
                    _animator.Play("CanvasFadeOut");
                }
                break;
        }
    }
}
