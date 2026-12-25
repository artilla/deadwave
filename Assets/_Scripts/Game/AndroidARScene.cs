#if UNITY_ANDROID
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadWave
{
    // An inactive fallback is authored into each Android AR scene. During a
    // continuous AR transition adopt the live session before enabling that fallback.
    [DisallowMultipleComponent]
    public sealed class AndroidARScene : MonoBehaviour
    {
        public AndroidCameraSession local;
        static AndroidARScene active;
        static AndroidCameraSession moving;
        static string destination;

        void OnEnable()
        {
            if (!local) return;
            active = this;
            if (moving && gameObject.scene.name == destination)
            {
                Destroy(local.gameObject);
                local = moving;
                moving = null;
                local.transform.SetParent(transform, false);
                Debug.Log("[DW-AR] Kept live session into " + destination);
            }
            local.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (active == this) active = null;
        }

        internal static void KeepFor(string next)
        {
            if (moving || !active || !active.local || !active.local.CanTransfer) return;
            destination = next;
            moving = active.local;
            active.local = null;
            moving.transform.SetParent(null, false);
            DontDestroyOnLoad(moving.gameObject);
            moving.BeginTransfer();
            SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "LoadingScene" && moving) return;
            // OnEnable has already run. A disabled AR rig must not keep the
            // detached camera alive, even if the expected level loaded.
            EndTransfer();
        }

        internal static bool InTransit(AndroidCameraSession guard) => moving == guard;

        internal static void EndTransfer()
        {
            SceneManager.sceneLoaded -= Loaded;
            if (!moving) return;
            moving.gameObject.SetActive(false);
            Destroy(moving.gameObject);
            moving = null;
        }
    }
}
#endif
