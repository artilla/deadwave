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

    void Start()
    {
        if (Application.isEditor || !GameManager.IsAR) { enabled = false; return; }
        var origin = GameManager.instance.ARSessionOrigin;
        if (origin) manager = origin.GetComponent<ARAnchorManager>();
    }

    void LateUpdate()
    {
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

    void OnGUI()
    {
        if (!trackingPause || SaveRecovery.Blocked) return;
        var safe = Screen.safeArea;
        float unit = Mathf.Min(safe.width / 420f, safe.height / 260f);
        var style = new GUIStyle(GUI.skin.box) {fontSize = (int)(17 * unit), alignment = TextAnchor.MiddleCenter, wordWrap = true};
        GUI.Box(new Rect(safe.center.x - 190 * unit, Screen.height - safe.center.y - 54 * unit, 380 * unit, 70 * unit),
            ARSession.state == ARSessionState.Unsupported ? "AR is unavailable on this device." :
            !Application.HasUserAuthorization(UserAuthorization.WebCam) ? "Allow camera access in Settings to play." :
            "Tracking paused. Move slowly in a well-lit area.", style);
        if (GUI.Button(new Rect(safe.center.x - 72 * unit, Screen.height - safe.center.y + 22 * unit, 144 * unit, 48 * unit),
            "Main menu", new GUIStyle(GUI.skin.button) {fontSize = (int)(17 * unit)}))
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
