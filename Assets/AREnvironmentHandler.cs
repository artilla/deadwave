using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class AREnvironmentHandler : MonoBehaviour
{
    public GameObject plane;
    public GameObject refrenceAxis;

    private ARAnchorManager manager;
    private ARAnchor anchor;
    private bool pending;
    private Transform originalParent;

    void Start()
    {
        if (!refrenceAxis) return;
        originalParent = refrenceAxis.transform.parent;
        ARSession.stateChanged += OnStateChanged;
        TryAttach();
    }

    void OnStateChanged(ARSessionStateChangedEventArgs args) => TryAttach();

    async void TryAttach()
    {
        if (anchor || pending || ARSession.state != ARSessionState.SessionTracking || !GameManager.IsAR) return;
        var origin = GameManager.instance.ARSessionOrigin;
        if (!origin || !origin.TryGetComponent(out manager) || !manager.isActiveAndEnabled) return;
        pending = true;
        try
        {
            var result = await manager.TryAddAnchorAsync(Pose.identity);
            if (!result.status.IsSuccess() || !result.value) return;
            if (!this || !refrenceAxis)
            {
                if (manager) manager.TryRemoveAnchor(result.value);
                return;
            }
            anchor = result.value;
            refrenceAxis.transform.SetParent(anchor.transform, false);
            refrenceAxis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        finally { pending = false; }
    }

    void OnDestroy()
    {
        ARSession.stateChanged -= OnStateChanged;
        if (!anchor) return;
        if (refrenceAxis) refrenceAxis.transform.SetParent(originalParent, true);
        if (manager) manager.TryRemoveAnchor(anchor);
    }
}
