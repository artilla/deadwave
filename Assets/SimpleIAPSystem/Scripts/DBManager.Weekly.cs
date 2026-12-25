using System;

namespace SIS
{
    public partial class DBManager
    {
        // Write the request before contacting the server. Retries after a dropped response
        // or process exit use the same id. The receipt and balance share one wallet write.
        internal static string WeeklyRequest(string player, string week, bool create)
        {
            if (!Ready || SaveRecovery.Blocked || string.IsNullOrEmpty(week)) return null;
            var data = instance.gameData;
            string key = "Weekly." + player + "." + week;
            string request = data[key].Value;
            if (request == "paid" || data["WeeklyPaid"].Value == week) return null;
            if (string.IsNullOrEmpty(request) && create)
            {
                request = Guid.NewGuid().ToString("N");
                data[key] = request;
                Save();
            }
            return Ready ? request : null;
        }

        internal static bool ApplyWeekly(string player, string week, string request, int coins, string badge)
        {
            if (string.IsNullOrEmpty(request) || WeeklyRequest(player,week,false) != request ||
                !(coins is 10 or 15 or 20 or 25 or 30 or 60 or 100 or 150) ||
                badge != (coins == 150 ? "Laurel" : coins == 100 ? "Comet" : "")) return false;
            var data = instance.gameData;
            data[currencyKey]["coins"].AsInt = checked(GetFunds("coins") + coins);
            if (badge.Length != 0) data["Badges"][badge].AsInt = 1;
            data["Weekly." + player + "." + week] = "paid";
            Save();
            return Ready;
        }
    }
}
