using System;

namespace ARFPS
{
    internal enum Mission { Clear, Rush, Hold }

    internal static class DayRules
    {
        public static Mission Objective(int day) =>
            day % 5 == 0 ? Mission.Hold : day % 3 == 0 ? Mission.Rush : Mission.Clear;

        public static int Target(int day) => Math.Min(65, 5 + ((day - 1) * 2 + 2) / 3);
        public static int HoldSeconds(int day) => 30 + Math.Min(30, day / 10 * 3);
        public static int StoryCoins(int day) => 20 + day + (Objective(day) == Mission.Hold ? 15 : 0);
        public static int SurvivalCoins(int day) => 5 + Math.Min(day, 15);
        public static int Damage(int day, bool survival) =>
            10 + Math.Min(20, survival ? 2 * ((day - 1) / 3) : (day - 1) / 5);
        public static float ContactScale(int rating) => 1f + Math.Min(20, Math.Max(0, rating - 10)) * 0.03f;
        public static int Cooldown(int day) => day < 10 ? 5 : day < 50 ? 4 : 3;
        public static int Pack(int day) => Objective(day) == Mission.Rush ? (day < 15 ? 2 : 3) : 1;
    }
}
