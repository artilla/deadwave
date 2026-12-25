using DeadWaveWeekly.Cloud;
using UnityEngine;

namespace DeadWave
{
    // Platform services mirror verified results only. The shared Unity board is
    // the sole source of ranks, eligibility and coins, even when sign-in fails.
    internal static class WeeklyPlatforms
    {
        // Sandbox and production players have different Unity IDs even when
        // the same native player owns both. Keep the two account maps separate.
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD && !DEADWAVE_WEEKLY_TEST && DEADWAVE_WEEKLY_LIVE
        const bool Live = true;
#else
        const bool Live = false;
#endif
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void DWReportWeekly(int best, int achievements, int connect, int remaining,string owner,int live);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int DWWeeklyStatus();
#endif
        internal static string Status { get; private set; } = "";
        internal static bool Poll()
        {
            int state=0;
#if UNITY_IOS && !UNITY_EDITOR
            state=DWWeeklyStatus();
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass("com.lhsg.deadwave.WeeklyGames");
                state = bridge.GetStatic<int>("status");
            }
            catch (AndroidJavaException) { state = -1; }
#endif
            string msg=state switch { 1=>"CONNECTING...", 2=>"SYNCED", 3=>"SCORE VERIFIED", -2=>"ACCOUNT MISMATCH",
                -1=>"SYNC PENDING", _=>"" };
            if (Status==msg) return false;
            Status=msg;
            return true;
        }
        internal static string Name
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return "GAME CENTER";
#elif UNITY_ANDROID && !UNITY_EDITOR
                return "PLAY GAMES";
#else
                return null;
#endif
            }
        }

        internal static void Report(Board board, bool connect = false)
        {
            if (board == null || WeeklySurvival.Remaining < 5) return;
#if UNITY_IOS && !UNITY_EDITOR
            DWReportWeekly(board.Best,board.Unlocks,connect ? 1 : 0,WeeklySurvival.Remaining,WeeklySurvival.Player,Live ? 1 : 0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass("com.lhsg.deadwave.WeeklyGames");
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                bridge.CallStatic("report",activity,board.Best,board.Unlocks,connect,WeeklySurvival.Remaining,WeeklySurvival.Player,Live);
            }
            catch (AndroidJavaException) { Debug.LogWarning("Play Games unavailable"); }
#endif
        }
    }
}
