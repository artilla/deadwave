using System;
using System.Collections;
using System.Collections.Generic;
using DeadWave;
using SIS;
using Unity.Services.LevelPlay;
using UnityEngine;

public sealed class RewardedAdManager : MonoBehaviour
{
    // Stable dwValue codes. No auction, device or transaction ID goes to analytics.
    internal enum Placement { Shop = 1, Victory = 2, Revive = 3 }

    // A result retains its own offer across shop visits and retries of a skipped ad.
    internal sealed class Offer
    {
        internal readonly Placement source;
        internal readonly Func<bool> valid;
        internal readonly Action granted;
        internal bool claimed;
        internal Offer(Placement source, Func<bool> valid = null, Action granted = null)
        {
            this.source = source;
            this.valid = valid;
            this.granted = granted;
        }

        internal void Track(string action) => PlayMetrics.Event(action, (int)source);
        internal bool Eligible => !claimed && (valid == null || valid());
    }

    sealed class Impression
    {
        internal Offer offer;
        internal string id;
        internal bool closed, rewarded;
    }

    static RewardedAdManager instance;
    internal static event Action AvailabilityChanged;
    LevelPlayRewardedAd ad;
    bool loading;
    Impression active;
    float retryAfter;
    int retryDelay = 5;
    readonly Dictionary<string, Impression> pending = new();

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
        // Initialization can finish after the menu has already appeared.
        if (FindAnyObjectByType<MainMenuManager>()) Prepare();
    }

    static bool Eligible
    {
        get
        {
#if UNITY_PURCHASING
            if (IAPManager.Busy) return false;
#endif
            return instance && instance.active == null && !SaveRecovery.Blocked;
        }
    }

    internal static bool Available => ReadyFor(Placement.Shop);
    internal static bool ReadyFor(Placement source) => Eligible && DBManager.Remaining(source) > 0 && instance.ad.IsAdReady();

    // Warm up once in camp. Only a visible shop or eligible result polls for retries.
    internal static void Prepare(Placement source = Placement.Shop)
    {
        if (!Eligible || instance.loading || Time.unscaledTime < instance.retryAfter ||
            DBManager.Remaining(source) == 0 || instance.ad.IsAdReady()) return;
        instance.loading = true;
        PlayMetrics.Event("ad_load");
        try { instance.ad.LoadAd(); }
        catch (Exception error) { instance.BackOff(error.Message); }
    }

    internal static void ObserveShopOffer() => PlayMetrics.Event("ad_offer", (int)Placement.Shop);
    internal static void Show() => Show(new Offer(Placement.Shop));

    internal static void Show(Offer offer)
    {
        if (!offer.Eligible || !ReadyFor(offer.source))
        {
            AvailabilityChanged?.Invoke();
            return;
        }
        instance.active = new Impression { offer = offer };
        offer.Track("ad_request");
        AvailabilityChanged?.Invoke();
        try { instance.ad.ShowAd(); }
        catch (Exception error) { instance.FailShow(error.Message); }
    }

    void Loaded(LevelPlayAdInfo info)
    {
        loading = false;
        retryDelay = 5;
        PlayMetrics.Event("ad_ready");
        AvailabilityChanged?.Invoke();
    }

    void LoadFailed(LevelPlayAdError error) => BackOff("load failed " + error);
    void DisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        if (active == null || (active.id != null && active.id != info?.AuctionId)) return;
        FailShow("display failed " + error);
    }

    void FailShow(string reason)
    {
        active?.offer.Track("ad_failed");
        if (active?.id != null) pending.Remove(active.id);
        active = null;
        BackOff(reason);
    }

    void BackOff(string reason)
    {
        if (loading) PlayMetrics.Event("ad_load_failed");
        loading = false;
        retryAfter = Time.unscaledTime + retryDelay;
        retryDelay = Math.Min(120, retryDelay * 2);
        Debug.LogWarning("LevelPlay rewarded ad unavailable: " + reason);
        AvailabilityChanged?.Invoke();
    }

    void Displayed(LevelPlayAdInfo info)
    {
        if (active == null || active.id != null || string.IsNullOrEmpty(info?.AuctionId)) return;
        active.id = info.AuctionId;
        pending[active.id] = active;
        active.offer.Track("ad_start");
    }

    void Closed(LevelPlayAdInfo info)
    {
        if (active == null || (active.id != null && active.id != info?.AuctionId)) return;
        var view = active;
        active = null;
        view.closed = true;
        view.offer.Track("ad_closed");
        retryAfter = Time.unscaledTime + 1;
        // A close alone never pays. The SDK can deliver the reward after close.
        if (view.rewarded) Settle(view);
        else if (view.id != null) StartCoroutine(Expire(view));
        AvailabilityChanged?.Invoke();
    }

    IEnumerator Expire(Impression view)
    {
        yield return new WaitForSecondsRealtime(120);
        if (pending.TryGetValue(view.id, out var old) && old == view) pending.Remove(view.id);
    }

    void Rewarded(LevelPlayAdInfo info, LevelPlayReward reward)
    {
        if (string.IsNullOrEmpty(info?.AuctionId) || !pending.TryGetValue(info.AuctionId, out var view)
            || view.rewarded) return;
        view.rewarded = true;
        view.offer.Track("ad_complete");
        // Never resume gameplay under the full-screen video.
        if (view.closed || view.offer.source != Placement.Revive) Settle(view);
    }

    void Settle(Impression view)
    {
        if (!pending.Remove(view.id)) return;
        StartCoroutine(Grant(view.offer));
    }

    IEnumerator Grant(Offer offer)
    {
        if (!DBManager.Ready || SaveRecovery.Blocked)
            yield return new WaitUntil(() => DBManager.Ready && !SaveRecovery.Blocked);
        bool coins = offer.source != Placement.Revive;
        // Late callbacks may credit a victory, but must never revive a different run.
        if (offer.claimed || (!coins && !offer.Eligible) || !DBManager.TryGrantAdReward(offer.source)) yield break;
        offer.claimed = true;
        if (!DBManager.Ready)
            yield return new WaitUntil(() => DBManager.Ready);
        offer.Track("ad_granted");
        if (DBManager.Remaining(offer.source) == 0) offer.Track("ad_limit");
        if (coins) PlayMetrics.Event("coin_earned", DBManager.RewardCoins);
        if (offer.valid == null || offer.valid()) offer.granted?.Invoke();
        AvailabilityChanged?.Invoke();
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
