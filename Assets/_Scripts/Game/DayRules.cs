using System;
using DeadWave;

namespace ARFPS
{
    internal enum Mission { Clear, Rush, Hold }

    internal enum Threat { None, Rescue, Brute, Intercept }

    internal static class DayRules
    {
        public static Mission Objective(int day) =>
            day % 5 == 0 ? Mission.Hold : day % 3 == 0 ? Mission.Rush : Mission.Clear;

        // Use existing enemies only. The opening stays intact. Later rush waves can
        // include a timed armored target that can be taken out with one headshot.
        internal static Threat SideMission(int day)
        {
            if (day < 4) return Threat.None;
            if (day % 5 == 0) return Threat.Brute;
            if (day % 9 == 0) return Threat.Intercept;
            if (day % 4 == 0) return Threat.Rescue;
            return Threat.None;
        }

        internal static bool Timed(int day) => SideMission(day) is Threat.Rescue or Threat.Intercept;
        internal static int Deadline(int day) => SideMission(day) switch {
            Threat.Intercept => 14,
            Threat.Rescue => Math.Max(7, 10 - day / 20),
            _ => 0
        };
        internal static int MarkedSpawn(int day) => SideMission(day) switch {
            Threat.Rescue => Math.Min(2 + day / 8 % 4, Target(day) - 1),
            Threat.Brute => day == 5 ? 0 : day / 5 % 3,
            Threat.Intercept => 2,
            _ => -1
        };
        internal static int Bonus(int day) => day <= 5 || SideMission(day) == Threat.None ? 0 :
            SideMission(day) == Threat.Intercept ? 15 : 10;

        internal static string Brief(int day)
        {
            string objective = Objective(day) switch {
                Mission.Hold => GameText.Format("Survive {0}s", HoldSeconds(day)),
                Mission.Rush => GameText.Format("Rush {0}", Target(day)),
                _ => GameText.Format("Clear {0}", Target(day))
            };
            return SideMission(day) switch {
                Threat.Rescue => GameText.Pair(objective, "Radio rescue"),
                Threat.Intercept => GameText.Pair(objective, "Intercept"),
                Threat.Brute => GameText.Pair(objective, "Brute"),
                _ => objective
            };
        }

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
