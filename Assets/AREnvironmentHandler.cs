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
    float nextAttempt;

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

    void OnGUI()
    {
        if (!trackingPause || SaveRecovery.Blocked || DeadWave.ZombieSelfie.Showing) return;
        var safe = Screen.safeArea;
        float unit = Mathf.Min(safe.width / 420f, safe.height / 260f);
        var font = DeadWave.GameText.Arabic ? DeadWave.GameText.ArabicFont : GUI.skin.font;
        var style = new GUIStyle(GUI.skin.box) {font = font, fontSize = (int)((DeadWave.GameText.Localized ? 15 : 17) * unit), alignment = TextAnchor.MiddleCenter, wordWrap = true};
        float y = Screen.height - safe.center.y;
        if (DeadWave.PortraitLayout.Active)
        {
            // Keep the AR recovery prompt clear of the central mission title.
            y += Mathf.Min(168 * unit,safe.height / 2 - 85 * unit);
            var color = GUI.color;
            GUI.color = new Color(.035f,.07f,.07f,.96f);
            GUI.DrawTexture(new Rect(safe.center.x-194*unit,y-58*unit,388*unit,134*unit),Texture2D.whiteTexture);
            GUI.color = color;
        }
        GUI.Box(new Rect(safe.center.x - 190 * unit, y - 54 * unit, 380 * unit, 70 * unit),
            DeadWave.GameText.Get(PauseMessage()), style);
        if (GUI.Button(new Rect(safe.center.x - 72 * unit, y + 22 * unit, 144 * unit, 48 * unit),
            DeadWave.GameText.Get("Main menu"), new GUIStyle(GUI.skin.button) {font = font, fontSize = style.fontSize}))
        {
            enabled = false;
            Time.timeScale = 1;
            GameManager.instance.LoadHome();
        }
    }

    void OnDisable()
    {
        ReleasePause();
        if (manager && anchor) manager.TryRemoveAnchor(anchor);
        anchor = null;
    }
}
