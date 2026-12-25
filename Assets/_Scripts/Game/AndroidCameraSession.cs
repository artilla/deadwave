#if UNITY_ANDROID
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.XR.ARFoundation;

namespace DeadWave
{
    // The guard lives on the session, not on the persistent GameManager. A delayed
    // camera check must never restart a session left behind by a scene transition.
    [DisallowMultipleComponent]
    public sealed class AndroidCameraSession : MonoBehaviour
    {
        ARSession session;
        static bool requestedPermission;
        AndroidJavaObject probe;
        bool paused, waiting, readyOnce, lost;
        float nextCheck, transferDeadline;
        static AndroidCameraSession unavailable;
        internal static bool CameraMissing => unavailable && unavailable.isActiveAndEnabled;

        public static AndroidCameraSession Prepare(ARSession target)
        {
            target.enabled = false;
            return target.gameObject.AddComponent<AndroidCameraSession>();
        }

        internal bool CanTransfer => isActiveAndEnabled && !paused && Application.isFocused &&
            !waiting && !ZombieSelfie.Showing && session && session.isActiveAndEnabled &&
            session.subsystem != null && session.subsystem.running;

        internal void BeginTransfer()
        {
            // Never reopen a stopped camera in the loading scene. Bound the
            // lifetime of an unclaimed session if a scene fails to load.
            ClearProbe();
            transferDeadline = Time.realtimeSinceStartup + 15f;
        }

        internal static GameObject Create()
        {
            var root = new GameObject("AR Session");
            root.SetActive(false);
            root.AddComponent<ARInputManager>();
            Prepare(root.AddComponent<ARSession>());
            root.SetActive(true);
            return root;
        }

        internal static AndroidJavaObject Probe(bool front)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            return new AndroidJavaObject("com.lhsg.deadwave.CameraProbe", activity, front);
        }

        void OnEnable()
        {
            session = GetComponent<ARSession>();
            paused = false;
            WaitForCamera();
        }

        void ClearProbe()
        {
            probe?.Dispose();
            probe = null;
            readyOnce = false;
        }

        void OnDisable()
        {
            ClearProbe();
            if (unavailable == this) unavailable = null;
            lost = false;
            if (session) session.enabled = false;
        }

        internal void WaitForCamera()
        {
            ClearProbe();
            waiting = true;
            nextCheck = Time.realtimeSinceStartup + .15f;
        }

        void Suspend()
        {
            if (!session.enabled) return;
            // Don't cancel initial setup while the provider is starting.
            if (session.subsystem == null || !session.subsystem.running) return;
            session.enabled = false;
            WaitForCamera();
            Debug.Log("[DW-AR] Paused camera session");
        }

        void OnApplicationPause(bool value)
        {
            paused = value;
            if (paused) Suspend();
            ClearProbe();
            nextCheck = Time.realtimeSinceStartup + .25f;
        }

        void OnApplicationFocus(bool focused)
        {
            // The activity can stay visible while another window takes the
            // camera. Release immediately and debounce only the restart.
            if (!focused && session) Suspend();
            ClearProbe();
            nextCheck = Time.realtimeSinceStartup + .25f;
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (paused || ZombieSelfie.Showing || (!waiting && !session.enabled)) return;
            if (!Application.isFocused)
            {
                Suspend();
                return;
            }
            if (AndroidARScene.InTransit(this))
            {
                if (now >= transferDeadline) AndroidARScene.EndTransfer();
                return;
            }
            if (now < nextCheck) return;
            // ARCore reports "running" even while its permission activity is
            // open. Ask once before enabling the session. A denial must not
            // start a pause/request/resume loop, including after a scene change.
            if (waiting && !Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                ClearProbe();
                nextCheck = now + .5f;
                if (!requestedPermission)
                {
                    requestedPermission = true;
                    Permission.RequestUserPermission(Permission.Camera);
                }
                return;
            }
            probe ??= Probe(false);
            int status = probe.Call<int>("status");
            if (status == 0) return;
            probe.Dispose();
            probe = null;
            if (status < 0)
            {
                if (!lost) Debug.LogWarning("[DW-AR] Rear camera missing, waiting for provider");
                lost = true;
                unavailable = this;
                Suspend();
                readyOnce = false;
                nextCheck = now + .75f;
                return;
            }
            if (!waiting)
            {
                if (unavailable == this) unavailable = null;
                lost = false;
                nextCheck = now + 1f;
                return;
            }
            // Require two fresh, separated snapshots after a camera handoff.
            if (!readyOnce)
            {
                readyOnce = true;
                nextCheck = now + .15f;
                return;
            }
            waiting = readyOnce = lost = false;
            if (unavailable == this) unavailable = null;
            nextCheck = now + 1f;
            session.enabled = true;
            Debug.Log("[DW-AR] Rear camera ready, starting " + gameObject.scene.name);
        }
    }
}
#endif
