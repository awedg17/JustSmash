using System;
using System.Collections.Generic;
using System.Linq;
using Edition = JustSmash.CareerCalendar.SavedEdition;
using Fixture = JustSmash.LocalOpen.Fixture;

namespace JustSmash
{
    [Serializable] public sealed class NationalDraw
    {
        internal const string Main = "MainAccepted", Qualifying = "QualifyingAccepted", Rejected = "Rejected";
        [Serializable] public sealed class Applicant
        {
            public string athleteId, status, reasonCode;
            public int requestedDay, waitingSinceDay, rank, points;
            internal Applicant Copy() => (Applicant)MemberwiseClone();
        }
        public string eventInstanceId, rewardProfileId;
        public int snapshotDay, seed;
        public Applicant[] applicants;
        // Tickets stay in the locked main draw. Winners feed the fixtures, never these arrays.
        public string[] mainSlots, qualifyingSlots;
        public Fixture[] fixtures;
        static readonly string[] Rounds = { "Q", "R16", "QF", "SF", "F" };
        static readonly string[] Labels = { "Kualifikasi", "16 besar", "Perempat final", "Semifinal", "Final" };
        static readonly int[] LosingPoints = { 0, 40, 90, 175, 300 };
        static int Round(int i) => i < 4 ? 0 : i < 12 ? 1 : i < 16 ? 2 : i < 18 ? 3 : 4;
        internal static string Label(string roundId) => Labels[Array.IndexOf(Rounds, roundId)];
        static void Require(bool condition) { if (!condition) throw new ArgumentException("Pendaftar, bagan, atau hasil National Circuit tidak konsisten."); }
        static bool Same(string a, string b) => (a ?? "") == (b ?? "");
        static bool Ticket(string s) => s != null && s.Length == 2 && s[0] == 'Q' && s[1] >= '1' && s[1] <= '4';
        static string N(int n) => n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal static uint Random(ref uint state)
        {
            if (state == 0) state = 0x9e3779b9u;
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return state;
        }
        static void Shuffle<T>(T[] rows, ref uint state)
        {
            for (int i = rows.Length - 1; i > 0; i--) { int j = (int)(Random(ref state) % (uint)(i + 1)); (rows[i], rows[j]) = (rows[j], rows[i]); }
        }
        internal static SinglesMatch Simulate(int matchSeed, double left, double right)
        {
            double p = Math.Max(.15, Math.Min(.85, 1.0 / (1.0 + Math.Exp((right - left) / 12.0))));
            uint rng = unchecked((uint)matchSeed); var m = new SinglesMatch();
            while (m.Winner < 0) m.AwardPoint(Random(ref rng) / 4294967296.0 < p ? 0 : 1);
            return m;
        }
        internal static NationalDraw Lock(Edition e, int snapshot, Applicant[] requests)
        {
            Require(e != null && e.kind == CareerCalendar.NationalKind && !string.IsNullOrEmpty(e.id) && e.rules == "Official15"
                && e.endDay == e.startDay + 4 && e.entryCloseDay == e.startDay - 2 && requests != null);
            // Only the archived opening season predates the slot. C# remainder is negative before epoch.
            bool preseason = e.endDay < 0 && e.id.StartsWith("preseason-", StringComparison.Ordinal);
            Require((preseason || snapshot >= 0) && snapshot == e.entryCloseDay - ((e.entryCloseDay % 7 + 7) % 7));
            int open = preseason ? e.startDay - 14 : CareerCalendar.OpenDay(e);
            var ids = new HashSet<string>(StringComparer.Ordinal); var ranks = new HashSet<int>();
            foreach (var a in requests)
                Require(a != null && !string.IsNullOrWhiteSpace(a.athleteId) && !Ticket(a.athleteId) && ids.Add(a.athleteId)
                    && a.requestedDay >= open && a.requestedDay <= e.entryCloseDay && a.waitingSinceDay <= a.requestedDay
                    && (a.rank == -1 && a.points == 0 || a.rank > 0 && a.points > 0 && ranks.Add(a.rank)));
            var rows = requests.Select(a => a.Copy()).OrderBy(a => a.athleteId, StringComparer.Ordinal).ToArray();
            var ranked = rows.Where(a => a.rank > 0).OrderBy(a => a.rank).ToArray();
            var waiting = rows.Where(a => a.rank == -1).OrderBy(a => a.waitingSinceDay).ThenBy(a => a.requestedDay).ThenBy(a => a.athleteId, StringComparer.Ordinal).ToArray();
            foreach (var a in rows) { a.status = Rejected; a.reasonCode = "DrawFull"; }
            var main = ranked.Take(12).ToArray();
            foreach (var a in main) { a.status = Main; a.reasonCode = "PublishedRank"; }
            var remaining = ranked.Skip(12).ToArray();
            var q = remaining.Take(4 + Math.Max(0, 4 - waiting.Length)).Concat(waiting.Take(4 + Math.Max(0, 4 - remaining.Length))).ToArray();
            foreach (var a in q) { a.status = Qualifying; a.reasonCode = a.rank > 0 ? "QualifyingRank" : "WaitingOrder"; }
            uint rng = unchecked((uint)e.seed);
            var slots = new string[16]; int[] seeded = { 0, 15, 4, 11 };
            if ((Random(ref rng) & 1) != 0) (seeded[2], seeded[3]) = (seeded[3], seeded[2]);
            for (int i = 0; i < Math.Min(4, main.Length); i++) slots[seeded[i]] = main[i].athleteId;
            var free = Enumerable.Range(0, 16).Where(i => slots[i] == null).ToArray(); Shuffle(free, ref rng);
            var others = main.Skip(4).Select(a => a.athleteId).Concat(new[] { "Q1", "Q2", "Q3", "Q4" }).ToArray();
            for (int i = 0; i < others.Length; ++i) slots[free[i]] = others[i];
            var qualifying = new string[8]; var qIds = q.Select(a => a.athleteId).ToArray(); Shuffle(qIds, ref rng);
            var pairs = new[] { 0, 1, 2, 3 }; Shuffle(pairs, ref rng);
            for (int i = 0; i < qIds.Length; i++) qualifying[2 * pairs[i % 4] + i / 4] = qIds[i];
            var d = new NationalDraw { eventInstanceId = e.id, seed = e.seed, snapshotDay = snapshot, rewardProfileId = LocalOpen.Profile,
                applicants = rows, mainSlots = slots, qualifyingSlots = qualifying, fixtures = new Fixture[19] };
            for (int i = 0; i < 19; i++)
            {
                int r = Round(i); string id = e.id + "/" + (r == 0 ? "qualifying/" : "main/") + Rounds[r] + "-" + N(i);
                var f = new Fixture { matchId = id, roundId = Rounds[r], scheduledDay = e.startDay + r,
                    seed = Math.Max(1, unchecked(e.seed * 31 + CareerCalendar.Seed(id)) & int.MaxValue) };
                if (r == 0) { f.leftId = qualifying[2*i]; f.rightId = qualifying[2*i+1]; }
                if (r == 1) { string a = slots[2*(i-4)], b = slots[2*(i-4)+1]; f.leftId = Ticket(a) ? null : a; f.rightId = Ticket(b) ? null : b; }
                d.fixtures[i] = f;
            }
            return d;
        }
        // A seeded athlete waiting on a qualifier still occupies a round, but has no playable match yet.
        internal Fixture NextSlot(string athleteId) => string.IsNullOrEmpty(athleteId) ? null : fixtures.FirstOrDefault(f => !f.Finished && f.Has(athleteId));
        internal Fixture Next(string athleteId) => string.IsNullOrEmpty(athleteId) ? null : fixtures.FirstOrDefault(f => !f.Finished && f.Has(athleteId)
            && !string.IsNullOrEmpty(f.leftId) && !string.IsNullOrEmpty(f.rightId));
        void Record(int i, string winner, int[] scores)
        {
            fixtures[i].winnerId = winner; fixtures[i].gamePoints = scores;
            if (i == 18) return;
            int slot = i < 4 ? Array.IndexOf(mainSlots, "Q" + N(i + 1)) : i - 4;
            var parent = fixtures[(i < 4 ? 4 : 12) + slot / 2];
            if ((slot & 1) == 0) parent.leftId = winner; else parent.rightId = winner;
        }
        internal void ResolveNpcDay(int day, string playerId, Func<string,double> strength)
        {
            for (int i = 0; i < fixtures.Length; i++)
            {
                var f = fixtures[i]; if (f.scheduledDay != day || f.Finished) continue;
                bool l = !string.IsNullOrEmpty(f.leftId), r = !string.IsNullOrEmpty(f.rightId);
                if (!l || !r) { if (l || r) Record(i, l ? f.leftId : f.rightId, null); continue; }
                if (f.Has(playerId)) continue;
                var m = Simulate(f.seed, strength(f.leftId), strength(f.rightId));
                Record(i, m.Winner == 0 ? f.leftId : f.rightId, m.GamePoints);
            }
        }
        static int Points(int i, bool won) => won ? (i == 18 ? 500 : 0) : LosingPoints[Round(i)];
        string RewardKey(string id) => eventInstanceId + "/" + id + "/" + rewardProfileId;
        internal void Complete(Career c, Fixture f, Career.Result r, Func<string,string> name)
        {
            string me = c.LocalAthleteId; int i = Array.IndexOf(fixtures, f);
            if (i < 0 || f != Next(me) || f.scheduledDay != c.day || c.history.Any(v => v.id == f.matchId)) throw new InvalidOperationException("Laga bukan ronde nasional aktif.");
            Require(r != null && r.version == 2 && r.rules == "Official15" && (r.winner == 0 || r.winner == 1));
            CheckScore(r.gamePoints, r.winner);
            bool won = r.winner == 0; int points = Points(i, won); string key = points == 0 ? null : RewardKey(me);
            if (key != null && c.history.Any(v => v.rewardId == key)) throw new InvalidOperationException("Hadiah edisi sudah dicatat.");
            r.opponentId = f.Other(me); r.opponent = name(r.opponentId); r.id = f.matchId; r.eventInstanceId = eventInstanceId;
            r.athleteId = me; r.day = c.day; r.tier = 1; r.round = Round(i); r.roundId = f.roundId;
            r.sp = won ? 8 : 6; r.rankingPoints = points; r.prize = points * 10; r.rewardId = key;
            int[] scores = new int[r.gamePoints.Length]; for (int j = 0; j < scores.Length; j++) scores[j] = r.gamePoints[f.leftId == me ? j : j ^ 1];
            Record(i, won ? me : r.opponentId, scores); c.history.Add(r); c.skillPoints += r.sp; c.matchSnapshot = null;
        }
        internal static void CheckScore(int[] scores, int side)
        {
            Require(scores != null && (scores.Length == 4 || scores.Length == 6) && scores.All(p => p >= 0));
            int[] games = new int[2]; for (int j = 0; j < scores.Length; j+=2) games[scores[j] > scores[j+1] ? 0 : 1]++;
            int last = scores.Length - 2;
            new SinglesMatch { Games = games, GamePoints = scores, Winner = side, Points = new[] { scores[last], scores[last+1] }, GameNumber = last/2+1 }.ValidateGamePoints(false);
        }
        internal IEnumerable<LocalStanding.Placement> PublishedPlacements(int asOf)
        {
            var final = fixtures[18]; if (!final.Finished || final.scheduledDay >= asOf) yield break;
            foreach (var f in fixtures)
            {
                if (asOf - f.scheduledDay >= 364 || !f.Finished) continue;
                string loser = f.Other(f.winnerId);
                if (!string.IsNullOrEmpty(loser)) yield return new LocalStanding.Placement(loser, eventInstanceId, f.roundId, LosingPoints[Array.IndexOf(Rounds, f.roundId)], f.scheduledDay);
                if (f == final) yield return new LocalStanding.Placement(f.winnerId, eventInstanceId, "W", 500, f.scheduledDay);
            }
        }
        internal void Validate(Career c, Edition e, IDictionary<string,Career.Result> receipts, Func<string,string> name)
        {
            Require(e != null && eventInstanceId == e.id && seed == e.seed && rewardProfileId == LocalOpen.Profile && c.day >= e.entryCloseDay && fixtures?.Length == 19);
            // Reconstruct only seeds, admissions and links. Verify historical scores without playing them again.
            var expected = Lock(e, snapshotDay, applicants);
            Require(mainSlots?.Length == 16 && qualifyingSlots?.Length == 8 && mainSlots.Zip(expected.mainSlots, Same).All(v => v) && qualifyingSlots.Zip(expected.qualifyingSlots, Same).All(v => v));
            for (int i = 0; i < applicants.Length; i++)
            {
                var a = applicants[i]; var b = expected.applicants[i]; Require(a.athleteId == b.athleteId && a.status == b.status && a.reasonCode == b.reasonCode);
            }
            string me = c.LocalAthleteId;
            for (int i = 0; i < fixtures.Length; i++)
            {
                var f = fixtures[i]; var b = expected.fixtures[i];
                Require(f != null && f.matchId == b.matchId && f.roundId == b.roundId && f.scheduledDay == b.scheduledDay && f.seed == b.seed && Same(f.leftId,b.leftId) && Same(f.rightId,b.rightId));
                bool l = !string.IsNullOrEmpty(f.leftId), r = !string.IsNullOrEmpty(f.rightId);
                if (!f.Finished)
                {
                    Require((f.gamePoints == null || f.gamePoints.Length == 0) && ((!l && !r) || c.day < f.scheduledDay || c.day == f.scheduledDay && l && r && f.Has(me)));
                    continue;
                }
                Require(c.day >= f.scheduledDay && f.Has(f.winnerId)); expected.Record(i, f.winnerId, null);
                if (!l || !r) { Require(f.gamePoints == null || f.gamePoints.Length == 0); continue; }
                CheckScore(f.gamePoints, f.winnerId == f.leftId ? 0 : 1);
                if (!f.Has(me)) continue;
                bool won = f.winnerId == me; int points = Points(i,won);
                Require(receipts.TryGetValue(f.matchId, out var v) && v.id == f.matchId && v.eventInstanceId == e.id && v.athleteId == me && v.opponentId == f.Other(me)
                    && v.opponent == name(v.opponentId) && v.day == f.scheduledDay && v.tier == 1 && v.round == Round(i) && v.roundId == f.roundId && v.winner == (won ? 0 : 1)
                    && v.sp == (won ? 8 : 6) && v.prize == 10*points && v.rankingPoints == points && Same(v.rewardId, points == 0 ? null : RewardKey(me)) && v.gamePoints?.Length == f.gamePoints.Length);
                for (int j = 0; j < f.gamePoints.Length; j++) Require(v.gamePoints[j] == f.gamePoints[f.leftId == me ? j : j ^ 1]);
                receipts.Remove(f.matchId);
            }
        }
    }
}
