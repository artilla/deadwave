using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace DeadWave
{
    // Unity Analytics Collect REST. The SDK adds device identifiers to common fields.
    // Dashboard > Analytics > Event Manager > production > Add New > Custom Event.
    // Enable deadWavePlay with dwAction, dwMode (String) and dwDay, dwValue,
    // dwElapsedMs (Integer). The lifecycle and deletion events are built in.
    internal static class UnityPlayReporter
    {
        const string InstallKey = "dw.metrics.install.v1";
        const string DeleteKey = "dw.metrics.pendingDelete.v1";
        const string FirstKey = "dw.metrics.newPlayer.v1";
        const string Custom = "deadWavePlay";
        const int Capacity = 64;
        static readonly Queue<JObject> pending = new Queue<JObject>();
        static bool consented, sending;
        static string endpoint, user, session;
        static UnityWebRequest active;

        static bool CanSend()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR && !UNITY_INCLUDE_TESTS && !DEVELOPMENT_BUILD && !DEADWAVE_WEEKLY_TEST
            return !Application.isBatchMode && Guid.TryParse(Application.cloudProjectId, out _);
#else
            return false;
#endif
        }

        internal static void Configure(bool consent)
        {
            if (!CanSend()) return;
            endpoint = "https://collect.analytics.unity3d.com/api/analytics/collect/v1/projects/"
                + Application.cloudProjectId + "/environments/production";
            consented = consent;
            if (!consent)
            {
                pending.Clear();
                user = session = null;
                active?.Abort();
                // Only a previous opt-in can leave an ID. Preserve it for deletion if offline.
                string previous = PlayerPrefs.GetString(InstallKey);
                if (Guid.TryParse(previous, out _))
                {
                    PlayerPrefs.SetString(DeleteKey, previous);
                    PlayerPrefs.DeleteKey(InstallKey);
                    PlayerPrefs.DeleteKey(FirstKey);
                    PlayerPrefs.Save();
                }
            }
            if (PlayerPrefs.HasKey(DeleteKey)) Drain();
        }

        static bool Allowed(string action)
        {
            switch (action)
            {
                case "weekly_open": case "weekly_start": case "weekly_finish": case "weekly_retry":
                case "weekly_new_best": case "weekly_reward_claim": case "weekly_score_accepted":
                case "weekly_achievement": case "weekly_shop_blocked":
                case "session_start": case "menu_ready": case "mode_selected":
                case "attempt_start": case "combat_start": case "ar_tracking": case "ar_interrupted": case "ar_waiting":
                case "first_spawn": case "first_in_view": case "first_hit": case "first_kill":
                case "rescue_start": case "rescue_saved": case "rescue_timeout": case "rescue_abandoned":
                case "brute_start": case "brute_down": case "brute_survived": case "brute_abandoned":
                case "armor_broken": case "armor_headshot": case "armor_blast":
                case "mastery_pistol": case "mastery_dual": case "mastery_shotgun":
                case "mastery_scar": case "mastery_minigun":
                case "mastery_pistol_rank": case "mastery_dual_rank": case "mastery_shotgun_rank":
                case "mastery_scar_rank": case "mastery_minigun_rank":
                case "trial_start": case "grenade_used": case "loot_collected": case "restart":
                case "fast_retry": case "continue": case "win": case "loss": case "leave":
                case "return_combat": case "shop_open": case "iap_attempt": case "iap_success":
                case "trial_offer": case "trial_armory": case "trial_purchase": case "coin_shop":
                case "first_pack": case "repeat_pack": case "badge_unlock": case "badge_pulse":
                case "field_bonus": case "ad_limit":
                case "intercept_start": case "intercept_abandoned": case "intercept_timeout": case "intercept_down":
                case "iap_cancel": case "iap_failed": case "coin_earned": case "coin_spent":
                case "ad_load": case "ad_ready": case "ad_load_failed":
                case "ad_offer": case "ad_request": case "ad_start": case "ad_closed":
                case "ad_failed": case "ad_complete": case "ad_granted": return true;
                default: return false;
            }
        }

        internal static void Send(string action, string mode, int day, int value, int elapsedMs)
        {
            if (!consented || !Allowed(action) || (mode != "menu" && mode != "campaign" && mode != "survival" && mode != "weekly"))
                return;
            // Do not reuse an identifier that is awaiting erasure, even on a quick re-enable.
            if (PlayerPrefs.HasKey(DeleteKey)) return;
            if (user == null)
            {
                user = PlayerPrefs.GetString(InstallKey);
                if (!Guid.TryParse(user, out _))
                {
                    user = Guid.NewGuid().ToString();
                    PlayerPrefs.SetString(InstallKey, user);
                    PlayerPrefs.SetString(FirstKey, Guid.NewGuid().ToString());
                    PlayerPrefs.Save();
                }
            }
            if (action == "session_start" || session == null)
            {
                session = Guid.NewGuid().ToString();
                string first = PlayerPrefs.GetString(FirstKey);
                if (Guid.TryParse(first, out _)) Queue(Envelope("newPlayer", user, session, first));
                Queue(Envelope("gameStarted", user, session));
            }
            var item = Envelope(Custom, user, session);
            var fields = item["eventParams"];
            fields["dwAction"] = action;
            fields["dwMode"] = mode;
            fields["dwDay"] = day;
            fields["dwValue"] = value;
            fields["dwElapsedMs"] = Math.Max(0, elapsedMs);
            Queue(item);
            Drain();
        }

        static void Queue(JObject item)
        {
            if (pending.Count >= Capacity) pending.Dequeue();
            pending.Enqueue(item);
        }

        static JObject Envelope(string name, string id, string sessionId, string uuid = null)
        {
            var envelope = new JObject
            {
                ["eventName"] = name, ["userID"] = id,
                ["sessionID"] = sessionId, ["eventUUID"] = uuid ?? Guid.NewGuid().ToString(),
                ["eventTimestamp"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff '+00:00'", CultureInfo.InvariantCulture),
                ["eventParams"] = new JObject
                {
                    ["platform"] = Application.platform == RuntimePlatform.IPhonePlayer ? "IOS" : "ANDROID",
                    ["clientVersion"] = Application.version,
                    ["sdkMethod"] = "REST"
                }
            };
            if (name == "gameStarted")
            {
                // Match Unity Analytics' language_ZZ format without reporting a device region.
                string language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (language == "iv" || string.IsNullOrEmpty(language)) language = "und";
                envelope["eventParams"]["userLocale"] = language + "_ZZ";
            }
            // Unity versions standard events. Custom events use the environment's schema by name.
            if (name != Custom) envelope["eventVersion"] = 1;
            return envelope;
        }

        static async void Drain()
        {
            if (sending) return;
            sending = true;
            try
            {
                var exit = Application.exitCancellationToken;
                while (!exit.IsCancellationRequested)
                {
                    string forgotten = PlayerPrefs.GetString(DeleteKey);
                    if (Guid.TryParse(forgotten, out _))
                    {
                        // The only request permitted after withdrawal. Retry an unacknowledged
                        // request at the next launch, without retaining any gameplay payload.
                        var deletion = Envelope("ddnaForgetMe", forgotten, Guid.NewGuid().ToString());
                        if (await Post(deletion) != 204) return;
                        PlayerPrefs.DeleteKey(DeleteKey);
                        PlayerPrefs.Save();
                        continue;
                    }
                    if (!consented || pending.Count == 0) return;
                    // Never let a missing custom schema invalidate the session events.
                    bool custom = (string)pending.Peek()["eventName"] == Custom;
                    if (custom) await Task.Delay(750, exit);
                    if (!consented || pending.Count == 0) continue;
                    string owner = user;
                    var batch = new JArray();
                    while (pending.Count > 0 && batch.Count < 16 &&
                        ((string)pending.Peek()["eventName"] == Custom) == custom)
                        batch.Add(pending.Dequeue());
                    var payload = new JObject { ["eventList"] = batch };
                    long status = await Post(payload);
                    if (status != 204 && (status == 0 || status == 429 || status >= 500))
                    {
                        await Task.Delay(2000, exit);
                        if (consented && owner == user) status = await Post(payload);
                    }
                    if (status != 204 && consented && owner == user)
                        Debug.LogWarning($"Play metrics {(custom ? "gameplay" : "session")} upload failed (HTTP {status}).");
                    if (status == 204 && owner == user && (string)batch[0]["eventName"] == "newPlayer")
                    {
                        PlayerPrefs.DeleteKey(FirstKey);
                        PlayerPrefs.Save();
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception) { Debug.LogWarning("Play metrics upload unavailable."); }
            finally { sending = false; }
        }

        static async Task<long> Post(JObject document)
        {
            using var request = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(document.ToString(Formatting.None)));
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 8;
            request.redirectLimit = 0;
            active = request;
            try
            {
                await request.SendWebRequest();
                return request.responseCode;
            }
            catch (Exception) { return request.responseCode; }
            finally { active = null; }
        }
    }
}
