using System;
using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

public sealed class LevelPlayInitializer : MonoBehaviour
{
    [Serializable]
    class Settings
    {
        public Platform ios = null;
        public Platform android = null;
    }

    [Serializable]
    class Platform
    {
        public string bundleId = null;
        public string appKey = null;
        public string rewardedAdUnitId = null;
    }

    Platform platform;
    bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
#if UNITY_IOS || UNITY_ANDROID
        var host = new GameObject("Dead Wave LevelPlay");
        DontDestroyOnLoad(host);
        host.AddComponent<LevelPlayInitializer>();
#endif
    }

    IEnumerator Start()
    {
        var asset = Resources.Load<TextAsset>("DeadWaveLevelPlay");
        if (!asset) yield break;
        var settings = JsonUtility.FromJson<Settings>(asset.text);
#if UNITY_IOS
        platform = settings?.ios;
#elif UNITY_ANDROID
        platform = settings?.android;
#endif
        if (platform == null || string.IsNullOrWhiteSpace(platform.appKey)
            || platform.bundleId != Application.identifier)
        {
            Debug.LogWarning("LevelPlay configuration unavailable for this application.");
            yield break;
        }

#if UNITY_IOS && !UNITY_EDITOR
        // The camera permission dialog may still have focus on the first launch.
        for (int attempt = 0; DWAdTrackingStatus() == 0; attempt++)
        {
            if (attempt == 3) yield break;
            yield return new WaitUntil(() => Application.isFocused);
            yield return new WaitForSecondsRealtime(0.5f);
            trackingPending = true;
            DWRequestAdTracking(TrackingCompleted);
            yield return new WaitUntil(() => !trackingPending);
        }
#endif
        LevelPlay.OnInitSuccess += OnInitialized;
        LevelPlay.OnInitFailed += OnFailed;
        // General audience. ATT authorization is not consent to data sharing.
        LevelPlayPrivacySettings.SetCOPPA(false);
        LevelPlayPrivacySettings.SetGDPRConsent(false);
        LevelPlayPrivacySettings.SetCCPA(true);
        LevelPlay.Init(platform.appKey);
        yield break;
    }

#if UNITY_IOS && !UNITY_EDITOR
    delegate void TrackingCallback(int status);
    static bool trackingPending;

    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int DWAdTrackingStatus();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void DWRequestAdTracking(TrackingCallback callback);

    [AOT.MonoPInvokeCallback(typeof(TrackingCallback))]
    static void TrackingCompleted(int status) => trackingPending = false;
#endif

    void OnInitialized(LevelPlayConfiguration configuration)
    {
        if (initialized) return;
        initialized = true;
        Debug.Log("LevelPlay SDK initialized successfully");
        if (!string.IsNullOrWhiteSpace(platform.rewardedAdUnitId))
            gameObject.AddComponent<RewardedAdManager>().Configure(platform.rewardedAdUnitId);
    }

    void OnFailed(LevelPlayInitError error)
    {
        Debug.LogWarning("LevelPlay initialization failed: " + error);
    }

    void OnDestroy()
    {
        LevelPlay.OnInitSuccess -= OnInitialized;
        LevelPlay.OnInitFailed -= OnFailed;
    }
}
