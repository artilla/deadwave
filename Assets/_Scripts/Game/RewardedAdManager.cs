using System;
using System.Collections;
using System.Collections.Generic;
using SIS;
using Unity.Services.LevelPlay;
using UnityEngine;

public sealed class RewardedAdManager : MonoBehaviour
{
    static RewardedAdManager instance;
    internal static event Action AvailabilityChanged;
    LevelPlayRewardedAd ad;
    bool loading, showing;
    float retryAfter;
    int retryDelay = 5;
    readonly HashSet<string> pendingRewards = new();

    internal void Configure(string unitId)
    {
        ad = new LevelPlayRewardedAd(unitId);
        ad.OnAdLoaded += Loaded;
        ad.OnAdLoadFailed += LoadFailed;
        ad.OnAdDisplayed += Displayed;
        ad.OnAdDisplayFailed += DisplayFailed;
        ad.OnAdClosed += Closed;
        ad.OnAdRewarded += Rewarded;
        instance = this;
        AvailabilityChanged?.Invoke();
    }

    static bool Eligible
    {
        get
        {
#if UNITY_PURCHASING
            if (IAPManager.Busy) return false;
#endif
            return instance && !instance.showing && DBManager.AdsRemaining > 0 && !SaveRecovery.Blocked;
        }
    }

    internal static bool Available => Eligible && instance.ad.IsAdReady();

    // Called only while the shop is open. Do not retry in the middle of a battle.
    internal static void Prepare()
    {
        if (!Eligible || instance.loading || Time.unscaledTime < instance.retryAfter || Available) return;
        instance.loading = true;
        try { instance.ad.LoadAd(); }
        catch (Exception error) { instance.BackOff(error.Message); }
    }

    internal static void Show()
    {
        if (!Available)
        {
            AvailabilityChanged?.Invoke();
            return;
        }
        instance.showing = true;
        AvailabilityChanged?.Invoke();
        try { instance.ad.ShowAd(); }
        catch (Exception error) { instance.BackOff(error.Message); }
    }

    void Loaded(LevelPlayAdInfo info)
    {
        loading = false;
        retryDelay = 5;
        AvailabilityChanged?.Invoke();
    }

    void LoadFailed(LevelPlayAdError error) => BackOff("load failed " + error);
    void DisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        pendingRewards.Remove(info?.AuctionId ?? "");
        BackOff("display failed " + error);
    }

    void BackOff(string reason)
    {
        loading = showing = false;
        retryAfter = Time.unscaledTime + retryDelay;
        retryDelay = Math.Min(120, retryDelay * 2);
        Debug.LogWarning("LevelPlay rewarded ad unavailable: " + reason);
        AvailabilityChanged?.Invoke();
    }

    void Displayed(LevelPlayAdInfo info)
    {
        if (showing) pendingRewards.Add(info?.AuctionId ?? "");
    }

    void Closed(LevelPlayAdInfo info)
    {
        showing = false;
        // The SDK may send OnAdRewarded after OnAdClosed. Closing alone never pays.
        retryAfter = Time.unscaledTime + 1;
        AvailabilityChanged?.Invoke();
    }

    void Rewarded(LevelPlayAdInfo info, LevelPlayReward reward)
    {
        if (!pendingRewards.Remove(info?.AuctionId ?? "")) return;
        if (DBManager.Ready) DBManager.GrantAdCoins();
        else StartCoroutine(WaitForWallet());
        AvailabilityChanged?.Invoke();
    }

    IEnumerator WaitForWallet()
    {
        yield return new WaitUntil(() => DBManager.Ready);
        DBManager.GrantAdCoins();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (ad == null) return;
        ad.OnAdLoaded -= Loaded;
        ad.OnAdLoadFailed -= LoadFailed;
        ad.OnAdDisplayed -= Displayed;
        ad.OnAdDisplayFailed -= DisplayFailed;
        ad.OnAdClosed -= Closed;
        ad.OnAdRewarded -= Rewarded;
        ad.Dispose();
    }
}
