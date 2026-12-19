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

    WeaponManager weapons;
    UnityEngine.UI.Image aim;
    DeadWave.PrecisionSight precision;
    int displayedTier = -1;

    void LateUpdate()
    {
        if (!aim) return;
        if (!weapons)
        {
            var player = ARZombieShooter.GameManager.Player;
            if (!player || !player.TryGetComponent(out weapons)) return;
        }
        if (displayedTier == weapons.ActiveTier) return;
        displayedTier = weapons.ActiveTier;
        aim.enabled = displayedTier == 0;
        if (displayedTier > 0 && !precision)
        {
            var rect = DeadWave.MenuTypography.Fill(aim.transform, "Precision sight");
            precision = rect.gameObject.AddComponent<DeadWave.PrecisionSight>();
            precision.raycastTarget = false;
        }
        if (precision)
        {
            precision.enabled = displayedTier > 0;
            precision.color = displayedTier == 3 ? DeadWave.MenuTypography.Gold : new Color32(110,255,218,255);
        }
    }
    
    protected override void Awake()
    {
        base.Awake();
        aim = transform.Find("SafeArea/AIM")?.GetComponent<UnityEngine.UI.Image>();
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
