using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Newtonsoft.Json.Linq;
using Unity.Services.Leaderboards.Model;

namespace DeadWaveWeekly.Cloud
{
    public class CloudSetup : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config) => config.AddGameApiClient();
    }

    public class Standing
    {
        public int Alias { get; set; }
        public bool Mine { get; set; }
        public int Title { get; set; }
        public string Badge { get; set; }
        public int Score { get; set; }
        public int Rank { get; set; }
    }

    public class Board
    {
        public string Week { get; set; }
        public int Remaining { get; set; }
        public List<Standing> Top { get; set; }
        public List<Standing> Nearby { get; set; }
        public List<Receipt> Offers { get; set; }
        public int Mode { get; set; }
        public int Days { get; set; }
        public int Records { get; set; }
        public int Streak { get; set; }
        public int TotalKills { get; set; }
        public int Count { get; set; }
        public int Rank { get; set; }
        public int Best { get; set; }
        public int ToNext { get; set; }
        public int MostKills { get; set; }
        public int MostHeads { get; set; }
        public int MostChain { get; set; }
        public int LifetimeBest { get; set; }
        public int Unlocks { get; set; }
        public string Previous { get; set; }
        public int FinalRank { get; set; }
        public int FinalCount { get; set; }
        public int Prize { get; set; }
        public bool Claimed { get; set; }
    }

    public class Receipt
    {
        public string Week { get; set; }
        public string PaidTo { get; set; }
        public int Coins { get; set; }
        public string Badge { get; set; }
    }

    public static class Rules
    {
        public static int Prize(int rank, int total, double score)
        {
            if (rank < 1 || rank > total || score < 50) return 0;
            if (total >= 30 && score >= 200 && rank <= 3) return rank == 1 ? 150 : 100;
            return 10L * rank <= total ? 60 : 10L * rank <= 3L * total ? 30 : 0;
        }

        // Elapsed tenths per kill, negative values indicate headshots. Zombies can
        // accumulate before a burst, so validate the spawn envelope, not a kill cooldown.
        public static int Score(string history, int seconds, long elapsed, int mode,
            out int kills, out int heads, out int chain)
        {
            if (elapsed < 0 || elapsed > 21600 || seconds < 3 || seconds > elapsed + 1 ||
                string.IsNullOrEmpty(history) || history.Length > 90000) throw new ArgumentException();
            kills = heads = chain = 0;
            int last = 0, current = 0;
            foreach (string item in history.Split(','))
            {
                if (!int.TryParse(item, out int stamp) || stamp < -216000 || stamp > 216000)
                    throw new ArgumentException();
                int time = Math.Abs(stamp);
                if (time < last || time > seconds * 10 || time < 30 + 20 * kills) throw new ArgumentException();
                last = time;
                kills++;
                if (stamp < 0) { heads++; chain = Math.Max(chain, ++current); }
                else current = 0;
            }
            if (mode == 4 && kills > 24) throw new ArgumentException();
            return kills * 10 + heads * (mode == 1 ? 10 : 5);
        }
    }

    // One server-owned scope per authenticated player. Only the archived board decides prizes.
    [StateScope(Scope.Player)]
    public class Survival
    {
        const string Id = "weekly_survival";
        public string Ticket, Week, LastTicket, LastWeek, PaidWeek, PaidTo;
        public long Started;
        public int MostKills, MostHeads, MostChain, LifetimeBest;

        public int Records, Streak, TotalKills, Medals, Mode, WeekBest, DayMask;
        public long ResetDay;
        public string Ledger;

        List<Receipt> Read() => string.IsNullOrEmpty(Ledger) ? new List<Receipt>() :
            Newtonsoft.Json.JsonConvert.DeserializeObject<List<Receipt>>(Ledger);

        void Write(List<Receipt> grants) => Ledger = Newtonsoft.Json.JsonConvert.SerializeObject(grants);

        static long Reset(LeaderboardVersions v) => v.NextReset.ToUniversalTime().Ticks / TimeSpan.TicksPerDay;
        static int Rotation(LeaderboardVersions v) =>
            (int)(((Reset(v) - new DateTime(2026,12,27).Ticks / TimeSpan.TicksPerDay) / 7 % 6 + 6) % 6);
        static int DaysPlayed(int mask) => Enumerable.Range(0,7).Count(i => (mask & (1 << i)) != 0);

        int Awards() => (MostKills > 0 ? 1 : 0) | (MostKills >= 25 ? 2 : 0) |
            (MostHeads >= 10 ? 4 : 0) | (MostChain >= 5 ? 8 : 0) | (MostKills >= 100 ? 16 : 0) |
            (Records >= 5 ? 64 : 0) | (Streak >= 4 ? 128 : 0) | (TotalKills >= 1000 ? 2048 : 0) | Medals;

        static void Offer(List<Receipt> list, string key, int coins, string badge = "")
        {
            if (list.All(x => x.Week != key))
                list.Add(new Receipt { Week = key, Coins = coins, Badge = badge, PaidTo = "" });
        }

        static Guid Project(IExecutionContext c)
        {
            if (c.ProjectId != "f3589e7a-986e-4bc3-9777-86ca427b2feb" ||
                string.IsNullOrEmpty(c.PlayerId) || c.ScopeId != c.PlayerId)
                throw new InvalidOperationException("Player scope required");
            return Guid.Parse(c.ProjectId);
        }

        static async Task<LeaderboardVersions> Versions(IExecutionContext c, IGameApiClient api)
        {
            LeaderboardVersions v;
            try
            {
                v = (await api.Leaderboards.GetLeaderboardVersionsAsync(c, c.ServiceToken, Project(c), Id, 1)).Data;
            }
            catch (ApiException e) when (e.Type == ApiExceptionType.Deserialization)
            {
                // Until the first reset UGS omits results. The 3.2 client marks it required.
                var json = JObject.Parse(e.Response.RawContent);
                if (json.Value<string>("leaderboardId") != Id || json.Value<int?>("totalArchivedVersions") != 0 ||
                    json["results"] != null) throw;
                json["results"] = new JArray();
                v = json.ToObject<LeaderboardVersions>();
            }
            if (string.IsNullOrEmpty(v.VersionId)) throw new InvalidOperationException("Week unavailable");
            return v;
        }

        [CloudCodeFunction("StartRun")]
        public async Task<string> StartRun([CloudCodeService] IExecutionContext c, [CloudCodeService] IGameApiClient api)
        {
            var v = await Versions(c, api);
            Mode = Rotation(v);
            Week = v.VersionId;
            Started = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Ticket = Guid.NewGuid().ToString("N");
            return Week + ":" + Ticket;
        }

        [CloudCodeFunction("FinishRun")]
        public async Task<bool> FinishRun([CloudCodeService] IExecutionContext c, [CloudCodeService] IGameApiClient api,
            string ticket, string history, int seconds, int alias)
        {
            var project = Project(c);
            if (string.IsNullOrEmpty(ticket)) return false;
            if (ticket == LastTicket) return true; // retry after a lost response, never re-add a score
            if (ticket != Ticket) return false;
            int score, kills, heads, chain;
            try
            {
                score = Rules.Score(history, seconds, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - Started, Mode, out kills, out heads, out chain);
            }
            catch (ArgumentException)
            {
                // A permanent rejection must not keep the next run behind an offline retry.
                Ticket = null;
                return false;
            }
            var v = await Versions(c, api);
            if (v.VersionId != Week || ticket != Ticket) return false;
            var grants = Read();
            var badge = grants.Any(x => x.Badge == "Laurel") ? "Laurel" :
                grants.Any(x => x.Badge == "Comet") ? "Comet" : "";
            var display = new { alias = Math.Max(0, Math.Min(alias, 7)), badge,
                title = (Medals & 1024) != 0 ? 3 : Math.Max(score, LifetimeBest) >= 200 ? 2 : 1 };
            await api.Leaderboards.AddLeaderboardPlayerScoreAsync(c, c.ServiceToken, project, Id, c.PlayerId,
                new AddLeaderboardScore(score, metadata: display, versionId: Week));
            LastTicket = ticket;
            Ticket = null;
            long reset = Reset(v);
            if (LastWeek != Week)
            {
                Streak = ResetDay + 7 == reset ? Streak + 1 : 1;
                ResetDay = reset;
                WeekBest = DayMask = 0;
            }
            LastWeek = Week;
            DayMask |= 1 << (int)(Started / 86400 % 7);
            TotalKills += kills;
            if (score > WeekBest) { Records++; WeekBest = score; }
            Offer(grants,Week + ".first",10);
            if (WeekBest >= 50) Offer(grants,Week + ".50",10);
            if (WeekBest >= 100) Offer(grants,Week + ".100",15);
            if (WeekBest >= 200) Offer(grants,Week + ".200",20);
            if (DaysPlayed(DayMask) >= 3) { Medals |= 32; Offer(grants,Week + ".days",25); }
            Write(grants);
            MostKills = Math.Max(MostKills, kills);
            MostHeads = Math.Max(MostHeads, heads);
            MostChain = Math.Max(MostChain, chain);
            LifetimeBest = Math.Max(LifetimeBest, score);
            return true;
        }

        async Task Previous(Board b, IExecutionContext c, IGameApiClient api, LeaderboardVersions v)
        {
            var last = v.Results?.FirstOrDefault();
            if (last == null || last.Id != LastWeek && LastWeek != v.VersionId) return;
            var project = Project(c);
            var ids = new LeaderboardPlayerIds(new List<string>{ c.PlayerId });
            var old = (await api.Leaderboards.GetLeaderboardScoresByPlayerIdsArchiveVersionAsync(
                c, c.ServiceToken, project, Id, last.Id, false, ids)).Data.Results?.FirstOrDefault();
            if (old == null || old.PlayerId != c.PlayerId || old.Score <= 0) return;
            var page = (await api.Leaderboards.GetLeaderboardVersionScoresAsync(
                c, c.ServiceToken, project, Id, last.Id, false, 0, 1)).Data;
            b.Previous = last.Id;
            b.FinalCount = page.Total;
            b.FinalRank = old.Rank + 1;
            b.Prize = Rules.Prize(b.FinalRank, b.FinalCount, old.Score);
            if (b.Prize <= 0) return;
            Medals |= 256;
            if (b.Prize >= 60) Medals |= 512;
            if (b.Prize == 150) Medals |= 1024;
            var grants = Read();
            if (PaidWeek != last.Id)
                Offer(grants,last.Id,b.Prize,b.Prize == 150 ? "Laurel" : b.Prize == 100 ? "Comet" : "");
            b.Claimed = PaidWeek == last.Id || grants.Any(x => x.Week == last.Id && !string.IsNullOrEmpty(x.PaidTo));
            Write(grants);
        }

        [CloudCodeFunction("Standings")]
        public async Task<Board> Standings([CloudCodeService] IExecutionContext c, [CloudCodeService] IGameApiClient api)
        {
            var v = await Versions(c, api);
            var project = Project(c);
            var top = (await api.Leaderboards.GetLeaderboardScoresAsync(c, c.ServiceToken, project, Id, true, 0, 10)).Data;
            var b = new Board {
                Week = v.VersionId, Remaining = Math.Max(0, (int)(v.NextReset.ToUniversalTime() - DateTime.UtcNow).TotalSeconds),
                Count = top.Total, Top = new List<Standing>(), MostKills = MostKills, MostHeads = MostHeads,
                MostChain = MostChain, LifetimeBest = LifetimeBest,
                Mode = Rotation(v), Records = Records, Streak = Streak, TotalKills = TotalKills,
                Days = LastWeek == v.VersionId ? DaysPlayed(DayMask) : 0, Nearby = new List<Standing>()
            };
            Standing Display(LeaderboardEntry row)
            {
                var m = row.Metadata as JObject;
                return new Standing { Mine = row.PlayerId == c.PlayerId, Alias = m?.Value<int>("alias") ?? 0,
                    Score = (int)row.Score, Rank = row.Rank+1, Title = m?.Value<int>("title") ?? 0,
                    Badge = m?.Value<string>("badge") ?? "" };
            }
            foreach (var row in top.Results ?? new List<LeaderboardEntry>()) b.Top.Add(Display(row));
            if (top.Total > 0)
            {
                var ids = new LeaderboardPlayerIds(new List<string>{ c.PlayerId });
                var me = (await api.Leaderboards.GetLeaderboardScoresByPlayerIdsAsync(c, c.ServiceToken, project,
                    Id, false, ids)).Data.Results?.FirstOrDefault();
                if (me != null)
                {
                    b.Best = (int)me.Score;
                    b.Rank = me.Rank + 1;
                    var rows = top.Total <= 10 ? top.Results :
                        (await api.Leaderboards.GetLeaderboardScoresAsync(c,c.ServiceToken,project,Id,true,
                            Math.Max(0,me.Rank-3),7)).Data.Results;
                    b.Nearby = rows.Where(x => Math.Abs(x.Rank-me.Rank) <= 3).Select(Display).ToList();
                    var above = rows.FirstOrDefault(x => x.Rank == me.Rank-1);
                    int step = b.Mode == 1 ? 10 : 5;
                    b.ToNext = Math.Max(step, ((int)(above?.Score ?? me.Score) - b.Best) / step * step + step);
                }
            }
            await Previous(b, c, api, v);
            b.Unlocks = Awards();
            b.Offers = Read();
            return b;
        }

        // Receipts survive reset. A retry can only replay the original request.
        [CloudCodeFunction("Claim")]
        public Task<Receipt> Claim([CloudCodeService] IExecutionContext c, string week, string request)
        {
            Project(c);
            if (!Guid.TryParseExact(request, "N", out _)) throw new ArgumentException("Invalid request");
            var grants = Read();
            var award = grants.SingleOrDefault(x => x.Week == week);
            if (award == null || (!string.IsNullOrEmpty(award.PaidTo) && award.PaidTo != request))
                throw new InvalidOperationException("No eligible reward");
            award.PaidTo = request;
            Write(grants);
            return Task.FromResult(award);
        }
    }
}
