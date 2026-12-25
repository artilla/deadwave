using System;
using System.Collections.Generic;
using System.IO;
using ARFPS;
using ARZombieShooter;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace DeadWave
{
    // Only discrete gameplay milestones leave this class. No poses, frames, free text or user IDs.
    internal sealed class PlayMetrics : MonoBehaviour
    {
        const string Preference = "dw.sharePlayMetrics.v1";
        const string FirstDay = "dw.firstPlayDay.v1";
        const string Journal = "play-events.jsonl";
        internal static bool Sharing => PlayerPrefs.GetInt(Preference, 0) == 1;
        internal static bool MayAsk => !PlayerPrefs.HasKey(Preference);
        static PlayMetrics current;
        static bool observedTrial;
        internal static bool ObservedTrial => current && current.optedIn && observedTrial;
        string mode = "menu";
        int day, attempt, sessionDay;
        bool playing, hit, returned, optedIn;
        // At most one opening and one closing snapshot per weapon per combat segment.
        readonly Dictionary<string, (int first, int latest)> mastery = new();
        bool? tracking;
        double started, suspended = -1;
        Transform target, head;
        SkinnedMeshRenderer[] skins;
        Camera view;

        [Serializable]
        struct Sample
        {
            public string action, mode;
            public int sessionDay, attempt, day, value, elapsedMs;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (current) return;
            var host = new GameObject("Play metrics");
            DontDestroyOnLoad(host);
            current = host.AddComponent<PlayMetrics>();
            current.optedIn = Sharing;
            UnityPlayReporter.Configure(current.optedIn);
            current.Session();
        }

        internal static void SetSharing(bool enabled)
        {
            PlayerPrefs.SetInt(Preference, enabled ? 1 : 0);
            if (!enabled) PlayerPrefs.DeleteKey(FirstDay);
            PlayerPrefs.Save();
            if (!current) return;
            current.optedIn = enabled;
            UnityPlayReporter.Configure(enabled);
            if (enabled)
            {
                current.Session();
                // Opt-in happens after the first menu has already appeared.
                if (current.mode == "menu") MenuReady();
            }
            else
            {
                current.mastery.Clear();
                current.ClearTarget();
                try
                {
                    File.Delete(Path.Combine(Application.persistentDataPath, Journal));
                    File.Delete(Path.Combine(Application.persistentDataPath, Journal + ".previous"));
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static int Today => (int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay);

        void Session()
        {
            started = Time.realtimeSinceStartupAsDouble;
            tracking = null;
            observedTrial = returned = false;
            attempt = 0;
            if (!optedIn) return;
            int now = Today;
            if (!PlayerPrefs.HasKey(FirstDay))
            {
                PlayerPrefs.SetInt(FirstDay, now);
                PlayerPrefs.Save();
            }
            sessionDay = Math.Max(0, now - PlayerPrefs.GetInt(FirstDay));
            Event("session_start", sessionDay);
        }

        void OnApplicationPause(bool pause)
        {
            if (pause) suspended = Time.realtimeSinceStartupAsDouble;
            else if (suspended >= 0)
            {
                double gap = Time.realtimeSinceStartupAsDouble - suspended;
                suspended = -1;
                if (gap >= 1800)
                {
                    Session();
                    if (playing) MarkReturn();
                }
                else started += gap;
            }
        }

        internal static void MenuReady()
        {
            if (!current) return;
            current.mode = "menu";
            current.day = 0;
            Event("menu_ready");
        }

        internal static void SelectMode(GamePlayMode mode, int day)
        {
            if (!current) return;
            current.SetMode(mode, day);
            Event("mode_selected");
        }

        void SetMode(GamePlayMode selected, int stage)
        {
            mode = selected == GamePlayMode.Story ? "campaign" : WeeklySurvival.Playing ? "weekly" : "survival";
            day = stage;
        }

        internal static void Begin(GamePlayMode mode, int day, bool fast)
        {
            if (!current) return;
            current.FlushMastery();
            current.SetMode(mode, day);
            current.attempt++;
            current.hit = false;
            current.playing = true;
            current.ClearTarget();
            current.tracking = null;
            Event(fast ? "fast_retry" : "attempt_start");
        }

        internal static void Combat()
        {
            if (!current) return;
            Event("combat_start");
            if (DualPistolTrial.Active) Event("trial_start", DualPistolTrial.Rounds);
            current.MarkReturn();
        }

        void MarkReturn()
        {
            if (returned || sessionDay <= 0) return;
            returned = true;
            Event("return_combat", sessionDay);
        }

        internal static void FirstSpawn(Transform enemy)
        {
            if (!current || !current.optedIn) return;
            Event("first_spawn");
            current.target = enemy;
            current.skins = enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var animator = enemy.GetComponentInChildren<Animator>();
            current.head = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            current.view = SwarmSpawner.PlayerCamera();
        }

        void LateUpdate()
        {
            if (!optedIn) return;
            if (!Application.isEditor && GameManager.IsAR)
            {
                bool active = ARSession.state == ARSessionState.SessionTracking;
                if (active != tracking)
                {
                    Event(active ? "ar_tracking" : tracking.HasValue ? "ar_interrupted" : "ar_waiting");
                    tracking = active;
                }
                if (!active) return;
            }
            if (!playing || !target || !view || !view.isActiveAndEnabled || !target.gameObject.activeInHierarchy) return;
            // Rise animations can keep every skin hidden even when the spawn pivot
            // projects inside the viewport. Count a visible model, never just the pivot.
            var p = view.WorldToViewportPoint(head ? head.position : target.position + Vector3.up * 1.2f);
            if (p.z <= 0 || p.x < 0 || p.x > 1 || p.y < 0 || p.y > 1) return;
            foreach (var skin in skins)
            {
                if (!skin || !skin.enabled || !skin.gameObject.activeInHierarchy || !skin.isVisible ||
                    (view.cullingMask & (1 << skin.gameObject.layer)) == 0) continue;
                Event("first_in_view");
                ClearTarget();
                break;
            }
        }

        void ClearTarget()
        {
            target = head = null;
            skins = null;
            view = null;
        }

        internal static void FirstHit()
        {
            if (!current || !current.playing || current.hit) return;
            current.hit = true;
            Event("first_hit");
        }

        // Only the five catalog IDs are mapped to actions. Never send an arbitrary item ID.
        internal static void Mastery(string weapon, int total)
        {
            var s = current;
            if (!s || !s.optedIn || !s.playing || total <= 0) return;
            string action = weapon switch {
                "pistol" => "mastery_pistol", "pistol3" => "mastery_dual",
                "shotgun2" => "mastery_shotgun", "scar" => "mastery_scar",
                "minigun" => "mastery_minigun", _ => null
            };
            if (action == null) return;
            if (!s.mastery.TryGetValue(action, out var progress))
            {
                progress = (total, total);
                Event(action, total);
            }
            else if (total <= progress.latest) return;
            s.mastery[action] = (progress.first, total);
            if (WeaponMastery.IsUnlock(total))
                Event(action + "_rank", total);
        }

        void FlushMastery()
        {
            foreach (var entry in mastery)
                if (entry.Value.latest != entry.Value.first) Event(entry.Key, entry.Value.latest);
            mastery.Clear();
        }

        internal static void End(bool win, int kills)
        {
            if (current) current.FlushMastery();
            Event(win ? "win" : "loss", kills);
            if (current) current.playing = false;
        }

        internal static void Continue()
        {
            if (current) current.playing = true;
            Event("continue");
        }

        internal static void Leave()
        {
            if (!current) return;
            current.FlushMastery();
            Event("leave");
            current.playing = false;
            current.ClearTarget();
        }

        internal static void Event(string action, int value = 0)
        {
            var s = current;
            if (!s || !s.optedIn) return;
            int elapsed = (int)((Time.realtimeSinceStartupAsDouble - s.started) * 1000);
            if (action == "trial_start") observedTrial = true;
            // A reporting failure must never interrupt a purchase, reward or resume.
            try { UnityPlayReporter.Send(action, action.StartsWith("weekly_",StringComparison.Ordinal) ? "weekly" : s.mode, s.day, value, elapsed); }
            catch (Exception) { Debug.LogWarning("Play metrics unavailable."); }
            // A bounded, locally readable record also works in the Editor without network traffic.
            try
            {
                var path = Path.Combine(Application.persistentDataPath, Journal);
                var file = new FileInfo(path);
                if (file.Exists && file.Length >= 256 * 1024)
                {
                    File.Delete(path + ".previous");
                    File.Move(path, path + ".previous");
                }
                File.AppendAllText(path, JsonUtility.ToJson(new Sample {
                    action = action, mode = s.mode, day = s.day, sessionDay = s.sessionDay,
                    attempt = s.attempt, elapsedMs = elapsed, value = value
                }) + "\n");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
