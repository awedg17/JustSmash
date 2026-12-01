using System;
using System.Collections.Generic;
using System.Linq;
using SavedEdition = JustSmash.CareerCalendar.SavedEdition;

namespace JustSmash
{
    // Draw order is part of the save. QF 0..3 feed SF 4..5, which feed final 6.
    [Serializable] public sealed class LocalOpen
    {
        public const string Profile = "DomesticV1";
        internal const string Requested = "Requested", Accepted = "MainAccepted", Withdrawn = "Withdrawn";
        static readonly string[] NpcIds = { "bima", "tavi", "daru", "arga", "mika", "lino", "raka" };
        static readonly string[] Names = { "Bima Santosa", "Tavi Daren", "Daru Naven", "Arga Wijaya", "Mika Danta", "Lino Toran", "Raka Pradana" };
        internal static readonly string[] RoundIds = { "QF", "SF", "F" };
        static readonly string[] Labels = { "Perempat final", "Semifinal", "Final" };
        public string eventInstanceId, athleteId, status, rewardProfileId;
        public int requestedDay, seed;
        public string[] participants;
        public Fixture[] fixtures;

        [Serializable] public sealed class Fixture
        {
            public string matchId, roundId, leftId, rightId, winnerId;
            public int scheduledDay, seed;
            // Score in draw order (left, right); never assign a score to an unplayed fixture.
            public int[] gamePoints;
            internal bool Has(string id) => leftId == id || rightId == id;
            internal string Other(string id) => leftId == id ? rightId : leftId;
            internal bool Finished => !string.IsNullOrEmpty(winnerId);
        }

        public string ReasonCode => status == Accepted ? "OpenDraw8" : status == Withdrawn ? "DeclinedDeadline" : "AwaitingDeadline";
        internal Fixture Next => status == Accepted ? fixtures.FirstOrDefault(f => !f.Finished && f.Has(athleteId)) : null;
        internal bool Active => status == Requested || Next != null;
        internal string RewardKey => eventInstanceId + "/" + athleteId + "/" + rewardProfileId;
        internal static string NameOf(string id) => Names[Array.IndexOf(NpcIds, id)];
        internal static string Label(string roundId) => Labels[Array.IndexOf(RoundIds, roundId)];
        static int Round(int i) => i < 4 ? 0 : i < 6 ? 1 : 2;
        string MatchKey(int i) => eventInstanceId + "/" + athleteId + "/main/" + RoundIds[Round(i)] + "-" + i;
        int MatchSeed(string id) => Math.Max(1, unchecked(seed * 31 + CareerCalendar.Seed(id)) & int.MaxValue);
        static uint NextRandom(ref uint state)
        {
            if (state == 0) state = 0x9e3779b9u;
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return state;
        }
        internal void Accept(SavedEdition e)
        {
            seed = e.seed;
            rewardProfileId = Profile;
            // First four local seeds occupy separate quarters; shuffle the remaining unranked places.
            uint rng = unchecked((uint)seed);
            string[] others = { NpcIds[4], NpcIds[5], NpcIds[6], athleteId };
            for (int i = others.Length - 1; i > 0; i--)
            {
                int j = (int)(NextRandom(ref rng) % (uint)(i + 1));
                (others[i], others[j]) = (others[j], others[i]);
            }
            participants = new[] { NpcIds[0], others[0], others[1], NpcIds[3], NpcIds[2], others[2], others[3], NpcIds[1] };
            fixtures = new Fixture[7];
            for (int i = 0; i < fixtures.Length; i++)
            {
                string id = MatchKey(i);
                fixtures[i] = new Fixture { matchId = id, roundId = RoundIds[Round(i)], scheduledDay = e.startDay + Round(i), seed = MatchSeed(id),
                    leftId = i < 4 ? participants[i * 2] : null, rightId = i < 4 ? participants[i * 2 + 1] : null };
            }
            status = Accepted;
        }
        void Record(int i, string winner, int[] scores)
        {
            var f = fixtures[i];
            f.winnerId = winner; f.gamePoints = scores;
            if (i == 6) return;
            var parent = fixtures[4 + i / 2];
            if ((i & 1) == 0) parent.leftId = winner; else parent.rightId = winner;
        }
        internal void ResolveNpcDay(int day)
        {
            if (status != Accepted) return;
            for (int i = 0; i < fixtures.Length; i++)
            {
                var f = fixtures[i];
                if (f.scheduledDay != day || f.Finished || f.Has(athleteId)) continue;
                if (string.IsNullOrEmpty(f.leftId) || string.IsNullOrEmpty(f.rightId)) throw new InvalidOperationException("Sumber ronde belum selesai.");
                // ponytail: the seven Local NPCs use equal baseline strength; SinglesMatch enforces Official15.
                var match = new SinglesMatch();
                uint rng = (uint)f.seed;
                while (match.Winner < 0) match.AwardPoint((int)(NextRandom(ref rng) >> 31));
                Record(i, match.Winner == 0 ? f.leftId : f.rightId, match.GamePoints);
            }
        }
        static int Placement(int round, bool won) => won ? (round == 2 ? 100 : 0) : (round == 0 ? 18 : round == 1 ? 35 : 60);
        internal IEnumerable<LocalStanding.Placement> PublishedPlacements(int asOf)
        {
            if (status != Accepted || !fixtures[6].Finished || fixtures[6].scheduledDay >= asOf) yield break;
            for (int i = 0; i < fixtures.Length; i++)
            {
                var f = fixtures[i];
                if (f.scheduledDay <= asOf - 364) continue;
                int round = Round(i);
                yield return new LocalStanding.Placement(f.Other(f.winnerId), eventInstanceId, f.roundId, Placement(round, false), f.scheduledDay);
                if (round == 2) yield return new LocalStanding.Placement(f.winnerId, eventInstanceId, "W", Placement(round, true), f.scheduledDay);
            }
        }
        internal void Complete(Career c, Fixture f, Career.Result r)
        {
            int i = Array.IndexOf(fixtures, f), round = Round(i);
            bool won = r.winner == 0;
            r.eventInstanceId = eventInstanceId; r.athleteId = athleteId; r.opponentId = f.Other(athleteId);
            r.id = f.matchId; r.opponent = NameOf(r.opponentId); r.day = f.scheduledDay; r.tier = 0; r.round = round; r.roundId = f.roundId;
            r.sp = won ? 8 : 6;
            r.rankingPoints = Placement(round, won); r.prize = r.rankingPoints * 10;
            r.rewardId = r.rankingPoints == 0 ? null : RewardKey;
            if (r.rewardId != null && c.history.Any(old => old.rewardId == r.rewardId)) throw new InvalidOperationException("Hadiah edisi sudah dicatat.");
            int[] scores = new int[r.gamePoints.Length];
            for (int p = 0; p < scores.Length; p++) scores[p] = r.gamePoints[f.leftId == athleteId ? p : p ^ 1];
            Record(i, won ? athleteId : r.opponentId, scores);
            c.history.Add(r); c.skillPoints += r.sp; c.matchSnapshot = null;
        }

        static void Require(bool ok) { if (!ok) throw new ArgumentException("Entry, bagan atau hasil Local Open tidak konsisten."); }
        static bool Same(string a, string b) => (a ?? "") == (b ?? "");
        // Check the locked tree, including source winners and the one player receipt per played fixture.
        // Past NPC outcomes are checked as scores, never resimulated on load.
        internal void Validate(Career c, SavedEdition e, IDictionary<string, Career.Result> receipts)
        {
            Require(e != null && e.kind == CareerCalendar.LocalKind && e.endDay == e.startDay + 2 && athleteId == c.LocalAthleteId && c.v2Id != null);
            Require(status == Withdrawn && requestedDay == -1 || requestedDay >= CareerCalendar.OpenDay(e) && requestedDay <= Math.Min(c.day, e.entryCloseDay));
            if (status != Accepted)
            {
                Require(status == Requested ? c.day < e.entryCloseDay || (c.day == e.entryCloseDay && c.pendingDeadlineId == e.id)
                    : status == Withdrawn && c.day >= e.entryCloseDay && c.pendingDeadlineId != e.id);
                Require((fixtures == null || fixtures.Length == 0) && (participants == null || participants.Length == 0));
                return;
            }
            Require(c.day >= e.entryCloseDay && c.pendingDeadlineId != e.id && rewardProfileId == Profile && seed == e.seed);
            Require(participants != null && participants.Length == 8 && new HashSet<string>(participants).SetEquals(NpcIds.Concat(new[] { athleteId })));
            Require(fixtures != null && fixtures.Length == 7);
            for (int i = 0; i < fixtures.Length; i++)
            {
                var f = fixtures[i]; int round = Round(i);
                Require(f != null && f.matchId == MatchKey(i) && f.seed == MatchSeed(f.matchId) && f.roundId == RoundIds[round] && f.scheduledDay == e.startDay + round);
                Require(Same(f.leftId, i < 4 ? participants[i * 2] : fixtures[(i - 4) * 2].winnerId)
                    && Same(f.rightId, i < 4 ? participants[i * 2 + 1] : fixtures[(i - 4) * 2 + 1].winnerId));
                if (!f.Finished)
                {
                    Require((f.gamePoints == null || f.gamePoints.Length == 0) && (f.scheduledDay > c.day || f.scheduledDay == c.day && f.Has(athleteId)));
                    continue;
                }
                Require(f.scheduledDay <= c.day && !string.IsNullOrEmpty(f.leftId) && !string.IsNullOrEmpty(f.rightId) && f.Has(f.winnerId));
                Require(f.gamePoints != null && (f.gamePoints.Length == 4 || f.gamePoints.Length == 6) && f.gamePoints.All(n => n >= 0));
                int last = f.gamePoints.Length - 2, winner = f.leftId == f.winnerId ? 0 : 1;
                int[] games = { 0, 0 };
                for (int p = 0; p <= last; p += 2) games[f.gamePoints[p] > f.gamePoints[p + 1] ? 0 : 1]++;
                new SinglesMatch { Winner = winner, Games = games, Points = new[] { f.gamePoints[last], f.gamePoints[last + 1] }, GameNumber = last / 2 + 1, GamePoints = f.gamePoints }.ValidateGamePoints(false);
                if (!f.Has(athleteId)) continue;
                Require(receipts.TryGetValue(f.matchId, out var r));
                bool won = f.winnerId == athleteId;
                int points = Placement(round, won);
                Require(r.eventInstanceId == e.id && r.athleteId == athleteId && r.opponentId == f.Other(athleteId) && r.opponent == NameOf(r.opponentId)
                    && r.tier == 0 && r.round == round && r.roundId == f.roundId && r.day == f.scheduledDay && (r.winner == 0) == won
                    && r.sp == (won ? 8 : 6) && r.rankingPoints == points && r.prize == points * 10 && Same(r.rewardId, points == 0 ? null : RewardKey)
                    && r.gamePoints.Length == f.gamePoints.Length);
                for (int p = 0; p <= last + 1; p++) Require(r.gamePoints[p] == f.gamePoints[f.leftId == athleteId ? p : p ^ 1]);
                receipts.Remove(f.matchId);
            }
        }
    }
}
