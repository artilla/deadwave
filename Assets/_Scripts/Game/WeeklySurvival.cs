using System;
using System.Linq;
using System.Text;
using Unity.Services.Authentication.PlayerAccounts;
using System.Threading.Tasks;
using ARZombieShooter;
using DeadWaveWeekly.Client;
using DeadWaveWeekly.Cloud;
using SIS;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace DeadWave
{
    internal static class WeeklySurvival
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEADWAVE_WEEKLY_TEST
        const string EnvironmentName = "dw-weekly-test", Profile = "dwweeklytest";
        internal static bool Enabled => true;
#else
        const string EnvironmentName = "production", Profile = "dwweekly";
        // Enable on a release build only after the live resources have been provisioned.
#if DEADWAVE_WEEKLY_LIVE
        internal static bool Enabled => true;
#else
        internal static bool Enabled => false;
#endif
#endif
        [Serializable]
        class Submission
        {
            public string ticket, week, history;
            public int seconds, previous, score, alias;
        }

        static SurvivalClient service;
        static string ticket, player;
        static string Key => Profile + ".run." + player;
        static float received;
        internal static bool Playing { get; private set; }
        internal static bool Busy { get; private set; }
        internal static Board Current { get; private set; }
        internal static string Notice { get; private set; }
        internal static bool Connected { get; private set; }
        internal static int LastScore { get; private set; }
        internal static bool NewBest { get; private set; }
        internal static int Remaining => Current == null ? 0 :
            Mathf.Max(0, Current.Remaining - (int)(Time.realtimeSinceStartup - received));
        internal static event Action Changed;
        static readonly StringBuilder history = new StringBuilder();
        static string ActiveProfile => PlayerPrefs.GetInt(Profile+".restored") == 1 ? Profile+"alt" : Profile;
        internal static bool Restored => ActiveProfile != Profile;
        internal static bool Linked => player != null && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerInfo?.GetUnityId());
        internal static string Player => player;
        internal static int Mode => Current?.Mode ?? 0;
        internal static readonly string[] Modes = { "PISTOL", "HEADSHOT +10", "DUAL PISTOLS", "ARMOR", "LAST 24 ROUNDS", "RESCUE" };
        internal static readonly string[] Names = { "RAVEN","FALCON","LYNX","VIPER","WOLF","COBRA","ORCA","FOX" };
        internal static string Brief => GameText.Get(Modes[Mode]) + "   /   " +
            GameText.Get(Mode == 5 ? "Eliminate the target in 10s for ammo" : Mode == 4 ? "No refills" : "240 rounds") +
            "   /   " + GameText.Get("ONE LIFE");
        internal static int Alias => Mathf.Clamp(PlayerPrefs.GetInt(Key+".alias"),0,Names.Length-1);
        internal static void CycleName()
        {
            PlayerPrefs.SetInt(Key+".alias",(Alias+1)%Names.Length);
            PlayerPrefs.Save();
        }

        static bool Eligible(Receipt r) => string.IsNullOrEmpty(r.PaidTo) ||
            r.PaidTo == DBManager.WeeklyRequest(player,r.Week,false);
        internal static int Available => Connected && Current?.Offers != null ? Current.Offers.Where(Eligible).Sum(x=>x.Coins) : 0;
        internal static bool CanCollect => Available > 0;
        internal static int Unlocked { get; private set; }

        static void Bind()
        {
            var auth = AuthenticationService.Instance;
            if (player == auth.PlayerId) return;
            player = auth.PlayerId;
            Current = null;
            Connected = false;
            NewBest = false;
            Unlocked = LastScore = 0;
            service = new SurvivalClient(player);
        }

        static async Task Connect()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(EnvironmentName).SetProfile(ActiveProfile));
            var auth = AuthenticationService.Instance;
            if (auth.Profile != ActiveProfile) throw new InvalidOperationException("Separate service profile in use");
            if (!auth.IsAuthorized)
            {
                if (auth.IsSignedIn) auth.SignOut();
                await auth.SignInAnonymouslyAsync();
            }
            Bind();
        }

        // Sign in to a separate profile for recovery. Never discard a guest session
        // or move an outstanding submission to a different player.
        internal static Task Account(bool restore) => Request(async () =>
        {
            if (Playing || PlayerPrefs.HasKey(Key)) { Notice = "FINISH SYNC FIRST"; return; }
            var auth = AuthenticationService.Instance;
            var accounts = PlayerAccountService.Instance;
            if (Restored)
            {
                auth.SignOut();
                auth.SwitchProfile(Profile);
                PlayerPrefs.SetInt(Profile+".restored",0);
                PlayerPrefs.Save();
                player = null;
                Current = null;
                await Connect();
                await Sync();
                return;
            }
            var login = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Done() => login.TrySetResult(true);
            void Failed(RequestFailedException error) => login.TrySetResult(false);
            try
            {
                if (accounts.IsSignedIn) accounts.SignOut();
                accounts.SignedIn += Done;
                accounts.SignInFailed += Failed;
                await accounts.StartSignInAsync();
                if (await Task.WhenAny(login.Task,Task.Delay(120000)) != login.Task || !await login.Task)
                    throw new InvalidOperationException();
                if (!restore) await auth.LinkWithUnityAsync(accounts.AccessToken);
                else
                {
                    auth.SignOut();
                    auth.SwitchProfile(Profile+"alt");
                    try
                    {
                        await auth.SignInWithUnityAsync(accounts.AccessToken);
                        PlayerPrefs.SetInt(Profile+".restored",1);
                        PlayerPrefs.Save();
                        Bind();
                    }
                    catch
                    {
                        if (auth.IsSignedIn) auth.SignOut();
                        auth.SwitchProfile(Profile);
                        await Connect();
                        throw;
                    }
                }
            }
            catch (Exception)
            {
                Notice = "SIGN-IN FAILED";
                return;
            }
            finally
            {
                accounts.SignedIn -= Done;
                accounts.SignInFailed -= Failed;
            }
            await Sync();
        });

        static async Task Request(Func<Task> run)
        {
            if (!Enabled || Busy) return;
            Busy = true;
            Notice = "CONNECTING...";
            Changed?.Invoke();
            try
            {
                await Connect();
                Notice = "";
                await run();
            }
            catch (Exception error)
            {
                Connected = false;
                Notice = "NETWORK UNAVAILABLE   /   RETRY";
                Debug.LogWarning("Weekly Survival: " + error.GetType().Name);
            }
            finally
            {
                Busy = false;
                Changed?.Invoke();
            }
        }

        internal static Task Refresh() => Request(Sync);

        static async Task Sync()
        {
            Submission s = null;
            if (PlayerPrefs.HasKey(Key))
            {
                s = JsonUtility.FromJson<Submission>(PlayerPrefs.GetString(Key));
                if (s == null || string.IsNullOrEmpty(s.ticket) ||
                    !await service.FinishRun(s.ticket,s.history,s.seconds,s.alias))
                {
                    Notice = "RUN EXPIRED   /   PLAY AGAIN";
                    s = null;
                }
                if (s != null)
                {
                    LastScore = s.score;
                    PlayMetrics.Event("weekly_score_accepted",LastScore);
                }
                PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
            }
            int? before = Current?.Unlocks;
            Current = await service.Standings();
            Unlocked = Current.Unlocks & ~(before ?? PlayerPrefs.GetInt(Key+".seen",Current.Unlocks));
            PlayerPrefs.SetInt(Key+".seen",Current.Unlocks);
            PlayerPrefs.Save();
            if (Unlocked != 0) PlayMetrics.Event("weekly_achievement",Unlocked);
            Connected = true;
            received = Time.realtimeSinceStartup;
            if (s != null)
                NewBest = Current.Week == s.week && LastScore > s.previous && Current.Best == LastScore;
            if (s != null && NewBest) PlayMetrics.Event("weekly_new_best",LastScore);
            WeeklyPlatforms.Report(Current);
        }

        internal static Task StartMatch(Func<bool> visible) => Request(async () =>
        {
            if (!Connected || Remaining == 0 || PlayerPrefs.HasKey(Key)) await Sync();
            if (!visible() || !GameManager.instance.CanPlay || Remaining == 0) return;
            string next = await service.StartRun();
            if (!visible() || !GameManager.instance.CanPlay || string.IsNullOrEmpty(next)) return;
            if (!next.StartsWith(Current.Week+":",StringComparison.Ordinal))
            {
                await Sync();
                Notice = "NEW WEEK   /   PLAY AGAIN";
                return;
            }
            ticket = next.Substring(Current.Week.Length+1);
            history.Clear();
            Unlocked = 0;
            PlayMetrics.Event("weekly_start",Mode);
            LastScore = 0;
            NewBest = false;
            Playing = true;
            Time.timeScale = 1;
            GameManager.instance.PlayGame((int)GamePlayMode.Survival);
        });

        internal static int RecordKill(bool head, float duration)
        {
            int points = 10 + (head ? Mode == 1 ? 10 : 5 : 0);
            if (ticket == null) return 0;
            int time = Mathf.FloorToInt(duration*10f+0.001f);
            if (history.Length != 0) history.Append(',');
            history.Append(head ? -time : time);
            LastScore += points;
            return points;
        }

        internal static void End(int kills, int heads, int chain, float duration)
        {
            if (!Playing || ticket == null) return;
            string first = ticket;
            ticket = null; // No revive, ad, or duplicate game-over can extend this result.
            PlayMetrics.Event("weekly_finish",LastScore);
            if (kills == 0) { Notice = "ONE KILL TO QUALIFY"; Changed?.Invoke(); return; }

            var pending = new Submission { ticket = first, week = Current.Week, previous = Current.Best,
                history = history.ToString(), score = LastScore, alias = Alias, seconds = Mathf.Max(1,Mathf.CeilToInt(duration)) };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(pending));
            PlayerPrefs.Save();
            _ = Refresh();
        }

        internal static void Leave()
        {
            Playing = false;
            ticket = null;
        }

        internal static Task Collect() => Request(async () =>
        {
            if (!CanCollect) { await Sync(); return; }
            int credited = 0;
            foreach (var offer in Current.Offers.Where(Eligible).ToList())
            {
                string week = offer.Week;
                string id = DBManager.WeeklyRequest(player,week,true);
                if (string.IsNullOrEmpty(id)) { Notice = "CHECK YOUR SAVE"; return; }
                var reward = await service.Claim(week,id);
                if (reward.Week != week || reward.PaidTo != id ||
                    !DBManager.ApplyWeekly(player,week,id,reward.Coins,reward.Badge))
                {
                    Notice = "CHECK YOUR SAVE";
                    return;
                }
                credited += reward.Coins;
                offer.PaidTo = id;
                if (week == Current.Previous) Current.Claimed = true;
                PlayMetrics.Event("weekly_reward_claim",reward.Coins);
            }
            Notice = GameText.Format("+{0} COINS",credited);
        });
    }
}
