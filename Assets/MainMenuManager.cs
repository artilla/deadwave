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


    [SerializeField] internal MenuTypography typography;
    [SerializeField] internal Texture2D campaign, survival, contact;
    [SerializeField] internal Texture2D facilities, facilityIcons, facilityShade;
    internal CampFacilities Facilities { get; set; }
    [SerializeField] GameObject[] cast;
    [SerializeField] AnimationClip[] idles, gestures;
    internal MenuCamp Camp { get; private set; }

    protected override void Awake()
    {
        WeeklySurvival.Leave();
        uiCamera.SetActive(false);
        if (campaign && survival)
        {
            Camp = new GameObject("AR Camp").AddComponent<MenuCamp>();
            Camp.Arrange(this, cast, idles, gestures);
        }
        //uiCanvas.SetActive(false);
    }

    public void OnPlayGameClicked(int mode)
    {
        GameManager.instance.PlayGame(mode);
    }

    private IEnumerator Start()
    {
        while (!GameManager.instanceExists || !GameManager.instance.CanPlay) yield return null;
        var game = GameManager.instance;
        DeadWave.PlayMetrics.MenuReady();
        RewardedAdManager.Prepare();
        DeadWave.HuntOverlay.QuickStart(this, game.NextCampaignDay, game.CompletedLevel > 0);
    }

    public void OnClick_Back()
    {
        // Canvas가 inactive되면 animation이 동작하지 않음
        if (Facilities && Facilities.isActiveAndEnabled) Facilities.Close();
        else topPanleHandler.Hide();
        uiCamera.SetActive(false);
        //uiCanvas.SetActive(false);
        if (Camp) Camp.gameObject.SetActive(true);
        mainCamera.SetActive(true);
        mainCanvas.SetActive(true);
    }

    public void OnClick_ShopMenu()
    {
        if (Facilities) { Facilities.Open(CampFacilities.Page.Coins); return; }
        Debug.Log("[OnClick_ShopMenu]");
        if (Camp) Camp.gameObject.SetActive(false);
        mainCamera.SetActive(false);
        mainCanvas.SetActive(false);
        uiCamera.SetActive(true);
        //uiCanvas.SetActive(true);

        ShowShopMenu();
    }

    internal void OpenStore(bool weapons)
    {
        if (Facilities)
        {
            Facilities.Open(weapons ? CampFacilities.Page.Armory : CampFacilities.Page.Coins);
            return;
        }
        OnClick_ShopMenu();
        if (weapons)
            topPanleHandler.panels[0].GetComponent<Michsky.UI.Frost.TopPanelManager>().PanelAnim(0);
        else
            CustomShopManager.GetInstance().OpenCoins();
    }

    void ShowShopMenu()
    {
        topPanleHandler.currentPanelIndex = 0;
        topPanleHandler.Init();
    }

    public void OnClick_SettingsMenu()
    {
        if (Facilities) { Facilities.Open(CampFacilities.Page.Settings); return; }
        if (Camp) Camp.gameObject.SetActive(false);
        mainCamera.SetActive(false);
        mainCanvas.SetActive(false);
        uiCamera.SetActive(true);
        //uiCanvas.SetActive(true);

        topPanleHandler.currentPanelIndex = 1;
        topPanleHandler.Init();
    }
}
