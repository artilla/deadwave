using System.Collections;
using System.Collections.Generic;
using ARFPS;
using ARZombieShooter;
using DeadWave;
using UnityEngine;

public class MainMenuManager : Singleton<MainMenuManager>
{
    public GameObject mainCamera;
    public GameObject mainCanvas;
    public GameObject uiCamera;
    public GameObject uiCanvas;

    public TopPanelHandler topPanleHandler;


    protected override void Awake()
    {
        uiCamera.SetActive(false);
        //uiCanvas.SetActive(false);
    }

    public void OnPlayGameClicked(int mode)
    {
        GameManager.instance.PlayGame(mode);
    }

    public void OnClick_Back()
    {
        // Canvas가 inactive되면 animation이 동작하지 않음
        topPanleHandler.Hide();
        uiCamera.SetActive(false);
        //uiCanvas.SetActive(false);
        mainCamera.SetActive(true);
        mainCanvas.SetActive(true);
    }

    public void OnClick_ShopMenu()
    {
        Debug.Log("[OnClick_ShopMenu]");
        mainCamera.SetActive(false);
        mainCanvas.SetActive(false);
        uiCamera.SetActive(true);
        //uiCanvas.SetActive(true);

        ShowShopMenu();
    }

    void ShowShopMenu()
    {
        topPanleHandler.currentPanelIndex = 0;
        topPanleHandler.Init();
    }

    public void OnClick_SettingsMenu()
    {
        mainCamera.SetActive(false);
        mainCanvas.SetActive(false);
        uiCamera.SetActive(true);
        //uiCanvas.SetActive(true);

        topPanleHandler.currentPanelIndex = 1;
        topPanleHandler.Init();
    }
}
