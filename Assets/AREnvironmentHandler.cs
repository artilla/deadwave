using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class AREnvironmentHandler : MonoBehaviour
{
    public GameObject plane;
    public GameObject refrenceAxis;

    ARAnchorManager manager;
    ARAnchor anchor;
    bool pending;
    bool trackingPause;
    float nextAttempt, nextReason;
    string reason;
    DeadWave.TrackingNotice notice;

#if UNITY_IOS && !UNITY_EDITOR
    // AVAuthorizationStatus. ARKit can use the camera even when Unity strips WebCam support.
    enum CameraAccess { NotDetermined = 0, Restricted = 1, Denied = 2, Authorized = 3 }

    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern CameraAccess DWCameraAuthorizationStatus();
#endif

    void Start()
    {
        if (Application.isEditor || !GameManager.IsAR) { enabled = false; return; }
        var origin = GameManager.instance.ARSessionOrigin;
        if (origin) manager = origin.GetComponent<ARAnchorManager>();
    }

    void LateUpdate()
    {
        FollowTracking();
        ShowNotice();
    }

    void FollowTracking()
    {
        if (DeadWave.ZombieSelfie.Showing) return;
        if (SaveRecovery.Blocked) return;
        bool tracking = ARSession.state == ARSessionState.SessionTracking;
        if (!tracking)
        {
            if (Time.timeScale > 0)
            {
                Time.timeScale = 0;
                trackingPause = true;
            }
            return;
        }
        ReleasePause();
        if (!refrenceAxis || !manager || !manager.isActiveAndEnabled) return;
        if (!anchor)
        {
            if (!pending && Time.unscaledTime >= nextAttempt) TryAttach();
            return;
        }
        // Keep the environment alive if AR Foundation removes the trackable.
        if (anchor.trackingState == TrackingState.Tracking)
            refrenceAxis.transform.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
    }

    void ReleasePause()
    {
        if (!trackingPause) return;
        trackingPause = false;
        var ui = GameUIManager.instance;
        if (!ui || ui.stateMain == Core.GameState.State.Normal || ui.stateMain == Core.GameState.State.Intro)
            Time.timeScale = 1;
    }

    async void TryAttach()
    {
        pending = true;
        try
        {
            var target = refrenceAxis.transform;
            var result = await manager.TryAddAnchorAsync(new Pose(target.position, target.rotation));
            if (!result.status.IsSuccess() || !result.value) return;
            if (!this || !isActiveAndEnabled || !refrenceAxis)
            {
                if (manager) manager.TryRemoveAnchor(result.value);
                return;
            }
            anchor = result.value;
        }
        catch (System.Exception ex) { Debug.LogWarning("AR anchor unavailable: " + ex.Message); }
        finally
        {
            pending = false;
            nextAttempt = Time.unscaledTime + 5;
        }
    }

    static string PauseMessage()
    {
        if (ARSession.state == ARSessionState.Unsupported)
            return "AR is unavailable on this device.";

        const string settings = "Allow camera access in Settings to play.";
#if UNITY_IOS && !UNITY_EDITOR
        switch (DWCameraAuthorizationStatus())
        {
            case CameraAccess.Denied:
                return settings;
            case CameraAccess.Restricted:
                return "Camera access is restricted on this device.";
            case CameraAccess.Authorized:
                break;
            default:
                return "Waiting for camera access.";
        }
#elif UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera)) return settings;
        if (DeadWave.AndroidCameraSession.CameraMissing) return "Camera unavailable.";
#else
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam)) return settings;
#endif
        return "Tracking paused. Move slowly in a well-lit area.";
    }

    void ShowNotice()
    {
        if (!trackingPause || SaveRecovery.Blocked || DeadWave.ZombieSelfie.Showing)
        {
            HideNotice();
            return;
        }
        if (notice == null)
        {
            var results = FindAnyObjectByType<CompleteViewModel>(FindObjectsInactive.Include);
            notice = new DeadWave.TrackingNotice(transform, results ? results.Typography.body : null, ReturnHome);
        }
        if (Time.unscaledTime >= nextReason)
        {
            nextReason = Time.unscaledTime + .25f;
            reason = PauseMessage();
        }
        notice.Show(reason, new Vector2(Screen.width, Screen.height), DeadWave.PortraitLayout.Safe);
    }

    void HideNotice()
    {
        notice?.Hide();
        nextReason = 0;
    }

    void ReturnHome()
    {
        enabled = false;
        Time.timeScale = 1;
        GameManager.instance.LoadHome();
    }

    void OnDisable()
    {
        HideNotice();
        ReleasePause();
        if (manager && anchor) manager.TryRemoveAnchor(anchor);
        anchor = null;
    }
}
