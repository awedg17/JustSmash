using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

// EditTests.asmdef cannot reference Assembly-CSharp. Exercise its actual serializable DTOs by ID.
public sealed class NationalDrawTests
{
    const string Slot = "f25dacf75e2a43aa98bb180a4ce60c7c", Player = Slot + ":athlete:0";
    const int Start = 35, Close = 33, Monday = 28;
    const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static Type Runtime(string type)
    {
        var t = Type.GetType("JustSmash." + type + ", Assembly-CSharp");
        Assert.That(t, Is.Not.Null, "Missing domain type: " + type);
        return t;
    }
    static object New(string type) => Activator.CreateInstance(Runtime(type));
    static T Get<T>(object o, string field) => (T)o.GetType().GetField(field, Members).GetValue(o);
    static void Set(object o, string field, object value) => o.GetType().GetField(field, Members).SetValue(o, value);
    static object Call(object o, string method, params object[] args)
    {
        var m = (o as Type ?? o.GetType()).GetMethod(method, Members);
        Assert.That(m, Is.Not.Null, method);
        try { return m.Invoke(o is Type ? null : o, args); }
        catch (TargetInvocationException ex) when (ex.InnerException != null) { throw ex.InnerException; }
    }
    static object Edition(int? seed = null)
    {
        var editions = (object[])Call(Runtime("CareerCalendar"), "InitialEditions", Slot);
        var e = editions.Single(x => Get<string>(x, "id") == "2027-national-2");
        Assert.That(Get<int>(e, "startDay"), Is.EqualTo(Start)); Assert.That(Get<int>(e, "entryCloseDay"), Is.EqualTo(Close));
        if (seed.HasValue) Set(e, "seed", seed.Value);
        return e;
    }
    static object Request(string id, int rank = -1, int since = 21, int day = 30)
    {
        var a = New("NationalDraw+Applicant");
        Set(a, "athleteId", id); Set(a, "rank", rank); Set(a, "points", rank < 1 ? 0 : 1200 - rank);
        Set(a, "waitingSinceDay", since); Set(a, "requestedDay", day);
        return a;
    }
    static string Npc(int i) => "npc-" + i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
    static object[] Ranked(int n) => Enumerable.Range(1, n).Select(i => Request(Npc(i), i)).ToArray();
    static object Lock(IEnumerable<object> req, object e = null, int at = Monday)
    {
        var list = req.ToArray(); var args = Array.CreateInstance(Runtime("NationalDraw+Applicant"), list.Length);
        Array.Copy(list, args, list.Length);
        return Call(Runtime("NationalDraw"), "Lock", e ?? Edition(), at, args);
    }
    static object[] Rows(object d) => Get<object[]>(d, "applicants");
    static string Id(object a) => Get<string>(a, "athleteId");
    static string[] WithStatus(object d, string status) => Rows(d).Where(a => Get<string>(a, "status") == status).Select(Id).ToArray();

    [Test] public void DeadlineUsesPublishedRanksAndOldestUnrankedEvenWhenPlayerMissesCut()
    {
        var unranked = new[] { Request("wait-C", since: 2), Request(Player, since: 19), Request("wait-B", since: 2),
            Request("old", since: 1), Request("z-early", since: 2, day: 26), Request("wait-A", since: 2) };
        var inputs = Ranked(18).Reverse().Concat(unranked).ToArray();
        var d = Lock(inputs);
        Assert.That(WithStatus(d, "MainAccepted"), Is.EquivalentTo(Enumerable.Range(1, 12).Select(Npc)));
        Assert.That(WithStatus(d, "QualifyingAccepted"), Is.EquivalentTo(new[] { Npc(13), Npc(14), Npc(15), Npc(16), "old", "z-early", "wait-A", "wait-B" }));
        Assert.That(WithStatus(d, "Rejected"), Is.EquivalentTo(new[] { Npc(17), Npc(18), "wait-C", Player }));
        Assert.That(Rows(d).Where(a => Get<string>(a, "status") == "Rejected").All(a => Get<string>(a, "reasonCode") == "DrawFull"), Is.True);
        Assert.That(Rows(d).Length, Is.EqualTo(inputs.Length));
        Set(inputs[0], "points", 42); Set(inputs[0], "athleteId", "changed");
        Assert.That(Get<int>(Rows(d).Single(a => Id(a) == Npc(18)), "points"), Is.EqualTo(1182));
        Assert.That(Get<string>(unranked[0], "status"), Is.Null.Or.Empty, "Lock must not mutate parent requests");
    }

    static object[] Matches(object draw) => Get<object[]>(draw, "fixtures");
    static string Left(object f) => Get<string>(f, "leftId");
    static string Right(object f) => Get<string>(f, "rightId");
    static string Winner(object f) => Get<string>(f, "winnerId");
    static bool Has(object f, string id) => Left(f) == id || Right(f) == id;
    static bool TwoSides(object f) => !string.IsNullOrEmpty(Left(f)) && !string.IsNullOrEmpty(Right(f));
    static readonly Func<string, string> Name = id => "Nama " + id;
    static readonly Func<string, double> EqualStrength = id => 70;
    static void Tick(object d, int day, Func<string, double> strength = null) => Call(d, "ResolveNpcDay", day, Player, strength ?? EqualStrength);
    static object Next(object d) => Call(d, "Next", Player);
    static object[] Placements(object d, int asOf) => ((IEnumerable)Call(d, "PublishedPlacements", asOf)).Cast<object>().ToArray();
    static object FullField(object e, int playerRank = -1)
    {
        var rows = Ranked(20);
        if (playerRank > 0) Set(rows[playerRank - 1], "athleteId", Player);
        return Lock(rows, e);
    }

    [TestCase(22, 2, 6, 2)]
    [TestCase(13, 9, 1, 7)]
    [TestCase(0, 12, 0, 8)]
    [TestCase(3, 1, 0, 1)]
    [TestCase(0, 0, 0, 0)]
    public void OnlyUnusedQualifyingQuotaTransfers(int ranked, int waiting, int rankedQ, int waitingQ)
    {
        var waits = Enumerable.Range(0, waiting).Select(i => Request("wait-" + i, since: i));
        var d = Lock(Ranked(ranked).Concat(waits));
        var q = WithStatus(d, "QualifyingAccepted");
        Assert.That(WithStatus(d, "MainAccepted"), Is.EquivalentTo(Enumerable.Range(1, Math.Min(12, ranked)).Select(Npc)));
        Assert.That(q, Is.EquivalentTo(Enumerable.Range(13, rankedQ).Select(Npc).Concat(Enumerable.Range(0, waitingQ).Select(i => "wait-" + i))));
        Assert.That(WithStatus(d, "Rejected").Length, Is.EqualTo(ranked + waiting - Math.Min(12, ranked) - q.Length));
    }

    [TestCase(0, 0)] [TestCase(5, 0)] [TestCase(-1, 80)] [TestCase(-2, 0)]
    public void InvalidPublishedRankIsNotAnAdmission(int rank, int points)
    {
        var a = Request(Player); Set(a, "rank", rank); Set(a, "points", points);
        Assert.Throws<ArgumentException>(() => Lock(new[] { a }));
    }

    [Test] public void DrawOrderSeedsAndQualifierDestinationsSurviveQualifying()
    {
        var rows = Ranked(20); var e = Edition(); var d = Lock(rows, e); var reverse = Lock(rows.Reverse(), e);
        var main = Get<string[]>(d, "mainSlots").ToArray(); var q = Get<string[]>(d, "qualifyingSlots").ToArray();
        Assert.That(main, Is.EquivalentTo(Enumerable.Range(1, 12).Select(Npc).Concat(new[] { "Q1", "Q2", "Q3", "Q4" })));
        Assert.That(q, Is.EquivalentTo(Enumerable.Range(13, 8).Select(Npc)));
        Assert.That(Get<string[]>(reverse, "mainSlots"), Is.EqualTo(main)); Assert.That(Get<string[]>(reverse, "qualifyingSlots"), Is.EqualTo(q));
        var four = Enumerable.Range(1, 4).Select(i => Array.IndexOf(main, Npc(i))).ToArray();
        Assert.That(four[0] / 8, Is.Not.EqualTo(four[1] / 8)); Assert.That(four.Select(i => i / 4).Distinct().Count(), Is.EqualTo(4));
        var fixtures = Matches(d); Assert.That(fixtures.Length, Is.EqualTo(19));
        var ids = fixtures.Select(f => Get<string>(f, "matchId")).ToArray(); var seeds = fixtures.Select(f => Get<int>(f, "seed")).ToArray();
        Assert.That(ids.All(id => !string.IsNullOrEmpty(id)), Is.True); Assert.That(ids.Distinct().Count(), Is.EqualTo(19));
        for (int i = 0; i < 19; i++)
        {
            int r = i < 4 ? 0 : i < 12 ? 1 : i < 16 ? 2 : i < 18 ? 3 : 4;
            Assert.That(Get<string>(fixtures[i], "roundId"), Is.EqualTo(new[] { "Q", "R16", "QF", "SF", "F" }[r]));
            Assert.That(Get<int>(fixtures[i], "scheduledDay"), Is.EqualTo(Start + r));
        }
        for (int i = 0; i < 4; i++)
        {
            Assert.That(Left(fixtures[i]), Is.EqualTo(q[i * 2])); Assert.That(Right(fixtures[i]), Is.EqualTo(q[i * 2 + 1]));
            int slot = Array.IndexOf(main, "Q" + (i + 1)); var opponent = main[slot ^ 1];
            if (rows.Any(a => Id(a) == opponent))
                Assert.That(Call(d, "Next", opponent), Is.Null, "A ticket isn't a playable opponent");
        }
        Tick(d, Start);
        for (int i = 0; i < 4; i++)
        {
            int slot = Array.IndexOf(main, "Q" + (i + 1)); var destination = fixtures[4 + slot / 2];
            Assert.That(slot % 2 == 0 ? Left(destination) : Right(destination), Is.EqualTo(Winner(fixtures[i])));
        }
        Assert.That(Get<string[]>(d, "mainSlots"), Is.EqualTo(main)); Assert.That(Get<string[]>(d, "qualifyingSlots"), Is.EqualTo(q));
        Assert.That(Matches(d).Select(f => Get<int>(f, "seed")), Is.EqualTo(seeds)); Assert.That(Matches(d).Select(f => Get<string>(f, "matchId")), Is.EqualTo(ids));
    }

    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(7)] [TestCase(13)]
    public void SparseFieldAdvancesOnlyActualAthletesAndNeverScoresABye(int count)
    {
        // A sole unranked applicant starts in qualifying; no published rank is invented to fill a vacancy.
        var requests = count == 1 ? new[] { Request("one") } : Ranked(count);
        var actual = new HashSet<string>(requests.Select(Id)); var d = Lock(requests);
        Assert.That(Next(d), Is.Null); Assert.That(Get<string[]>(d, "mainSlots").Length, Is.EqualTo(16)); Assert.That(Get<string[]>(d, "qualifyingSlots").Length, Is.EqualTo(8));
        Func<string, double> strength = id => { Assert.That(actual.Contains(id), Is.True, "Strength requested for non-entrant: " + id); return 69; };
        for (int day = Start; day <= Start + 4; day++) Tick(d, day, strength);
        int played = 0;
        foreach (var f in Matches(d))
        {
            var scores = Get<int[]>(f, "gamePoints");
            if (TwoSides(f)) { played++; Assert.That(scores?.Length, Is.EqualTo(4).Or.EqualTo(6)); Assert.That(actual.Contains(Winner(f)) && Has(f, Winner(f)), Is.True); }
            else
            {
                Assert.That(scores == null || scores.Length == 0, Is.True, "Bye must not acquire a score");
                Assert.That(Winner(f) ?? "", Is.EqualTo(!string.IsNullOrEmpty(Left(f)) ? Left(f) : Right(f) ?? ""));
            }
        }
        Assert.That(played, Is.EqualTo(Math.Max(0, count - 1)));
        var placed = Placements(d, Start + 5); Assert.That(placed.Select(Id), Is.EquivalentTo(actual));
        Assert.That(placed.Select(Id).Distinct().Count(), Is.EqualTo(placed.Length));
        if (count != 0) Assert.That(Get<int>(placed.Single(a => Get<string>(a, "finalPlacement") == "W"), "points"), Is.EqualTo(500));
    }

    static object Career(object e, int day)
    {
        var c = New("Career"); Set(c, "v2Id", Slot); Set(c, "slot", 1); Set(c, "day", day);
        var editions = Array.CreateInstance(e.GetType(), 1); editions.SetValue(e, 0); Set(c, "seasonEditions", editions);
        return c;
    }
    static object Result(bool won)
    {
        var r = New("Career+Result"); Set(r, "version", 2); Set(r, "rules", "Official15"); Set(r, "winner", won ? 0 : 1);
        Set(r, "games", won ? new[] { 2, 1 } : new[] { 1, 2 }); Set(r, "finalGamePoints", won ? new[] { 21, 20 } : new[] { 20, 21 });
        Set(r, "gamePoints", won ? new[] { 15, 10, 12, 15, 21, 20 } : new[] { 10, 15, 15, 12, 20, 21 });
        return r;
    }
    static IDictionary Receipts(object c)
    {
        var t = typeof(Dictionary<,>).MakeGenericType(typeof(string), Runtime("Career+Result"));
        var receipts = (IDictionary)Activator.CreateInstance(t);
        foreach (var r in Get<IList>(c, "history")) receipts.Add(Get<string>(r, "id"), r);
        return receipts;
    }
    static void Validate(object d, object c, object e, IDictionary receipts) => Call(d, "Validate", c, e, receipts, Name);
    static void Complete(object d, object c, object f, object r) => Call(d, "Complete", c, f, r, Name);

    [TestCase("Q", 0, 6)] [TestCase("R16", 40, 14)] [TestCase("QF", 90, 22)]
    [TestCase("SF", 175, 30)] [TestCase("F", 300, 38)] [TestCase("W", 500, 40)]
    public void QualifierReceivesSpOnlyForPlayedMatchesAndOnePrize(string last, int points, int sp)
    {
        var e = Edition(); var d = FullField(e, 20); var c = Career(e, Close);
        for (int day = Start; day <= Start + 4; day++)
        {
            Set(c, "day", day); Tick(d, day);
            var f = Next(d); if (f == null) continue;
            Assert.That(Get<int>(f, "scheduledDay"), Is.EqualTo(day));
            bool won = Get<string>(f, "roundId") != last; var r = Result(won);
            Set(c, "matchSnapshot", "in progress"); Complete(d, c, f, r);
            Assert.That(Get<string>(c, "matchSnapshot"), Is.Null.Or.Empty);
            Assert.That(Get<string>(r, "athleteId"), Is.EqualTo(Player));
            var other = Left(f) == Player ? Right(f) : Left(f);
            Assert.That(Get<string>(r, "opponentId"), Is.EqualTo(other)); Assert.That(Get<string>(r, "opponent"), Is.EqualTo(Name(other)));
            Assert.That(Get<int>(r, "sp"), Is.EqualTo(won ? 8 : 6));
            var courtScores = Get<int[]>(r, "gamePoints");
            Assert.That(Get<int[]>(f, "gamePoints"), Is.EqualTo(Enumerable.Range(0, courtScores.Length).Select(i => courtScores[Left(f) == Player ? i : i ^ 1])));
            try { Complete(d, c, f, Result(won)); } catch (InvalidOperationException) { /* rejecting a duplicate is also safe */ }
            Assert.That(Get<IList>(c, "history").Count, Is.EqualTo(day - Start + 1));
        }
        Assert.That(Next(d), Is.Null); Assert.That(Get<int>(c, "skillPoints"), Is.EqualTo(sp));
        var history = Get<IList>(c, "history").Cast<object>().ToArray();
        Assert.That(history.Sum(r => Get<int>(r, "rankingPoints")), Is.EqualTo(points)); Assert.That(history.Sum(r => Get<int>(r, "prize")), Is.EqualTo(points * 10));
        Assert.That(history.Count(r => !string.IsNullOrEmpty(Get<string>(r, "rewardId"))), Is.EqualTo(points == 0 ? 0 : 1));
        var receipts = Receipts(c); receipts.Add("other-edition", Result(true)); Validate(d, c, e, receipts);
        Assert.That(receipts.Keys, Is.EquivalentTo(new[] { "other-edition" }));
        var rows = Placements(d, Start + 5).Where(a => Id(a) == Player && Get<int>(a, "points") != 0).ToArray();
        Assert.That(rows.Length, Is.EqualTo(points == 0 ? 0 : 1)); if (points != 0) Assert.That(Get<int>(rows[0], "points"), Is.EqualTo(points));
        var bad = Receipts(c); bad.Remove(Get<string>(history[0], "id")); Assert.Throws<ArgumentException>(() => Validate(d, c, e, bad));
        Set(history[0], "sp", 100); Assert.Throws<ArgumentException>(() => Validate(d, c, e, Receipts(c)));
    }

    [Test] public void EarlyForeignAndNpcFixturesCannotPayThePlayer()
    {
        var e = Edition(); var d = FullField(e, 20); var c = Career(e, Close); var f = Next(d);
        Assert.That(f, Is.Not.Null); Assert.Throws<InvalidOperationException>(() => Complete(d, c, f, Result(true)));
        Set(c, "day", Start);
        Assert.Throws<InvalidOperationException>(() => Complete(d, c, Next(FullField(e, 20)), Result(true)));
        Assert.Throws<InvalidOperationException>(() => Complete(d, c, Matches(d).Take(4).First(x => !Has(x, Player)), Result(true)));
        Assert.That(Get<IList>(c, "history").Count, Is.Zero); Assert.That(Get<int>(c, "skillPoints"), Is.Zero); Assert.That(Winner(f), Is.Null.Or.Empty);
    }

    [Test] public void PublicationKeepsActualIdsAndExpiresEachResultOnItsOwnDay()
    {
        var e = Edition(); var d = FullField(e); var c = Career(e, Start + 4);
        for (int day = Start; day < Start + 4; day++) Tick(d, day);
        Assert.That(Placements(d, Start + 6), Is.Empty, "No publication before the final finishes"); Tick(d, Start + 4);
        void NoMoreSimulation(string id) => Assert.Fail("Second tick asked for strength: " + id);
        Tick(d, Start + 4, id => { NoMoreSimulation(id); return 70; });
        Assert.That(Placements(d, Start + 4), Is.Empty);
        var rows = Placements(d, Start + 5).Where(a => Get<int>(a, "points") > 0).ToArray();
        var prices = Enumerable.Repeat(40, 8).Concat(Enumerable.Repeat(90, 4)).Concat(new[] { 175, 175, 300, 500 });
        Assert.That(rows.Select(a => Get<int>(a, "points")), Is.EquivalentTo(prices));
        var main = Enumerable.Range(1, 12).Select(Npc).Concat(Matches(d).Take(4).Select(Winner));
        Assert.That(rows.Select(Id), Is.EquivalentTo(main));
        Assert.That(Placements(d, Start + 1 + 364).Count(a => Get<int>(a, "points") > 0), Is.EqualTo(8));
        Assert.That(Placements(d, Start + 4 + 364), Is.Empty);
        var final = Matches(d)[18]; bool left = Winner(final) == Left(final);
        var legal = left ? new[] { 15, 0, 21, 20 } : new[] { 0, 15, 20, 21 };
        Set(final, "gamePoints", legal); Validate(d, c, e, Receipts(c)); // Historical legal score, not the RNG's score.
        Assert.That(Get<int[]>(final, "gamePoints"), Is.EqualTo(legal));
        Set(final, "gamePoints", new[] { 15, 14, 15, 14 }); Assert.Throws<ArgumentException>(() => Validate(d, c, e, Receipts(c)));
    }

    [TestCase("seed")] [TestCase("id")] [TestCase("ticket")] [TestCase("source")] [TestCase("winner")] [TestCase("award")]
    public void ValidationRejectsCorruptedLockedTree(string change)
    {
        var e = Edition(); var d = FullField(e); var c = Career(e, Start);
        Tick(d, Start); Validate(d, c, e, Receipts(c));
        var f = Matches(d)[0];
        switch (change)
        {
            case "seed": Set(f, "seed", Get<int>(f, "seed") ^ 1); break;
            case "id": Set(f, "matchId", "an-unrelated-match"); break;
            case "ticket": var slots = Get<string[]>(d, "mainSlots"); slots[Array.IndexOf(slots, "Q1")] = "Q2"; break;
            case "source": Set(Matches(d)[4], "rightId", "invented"); break;
            case "winner": Set(f, "winnerId", "invented"); break;
            case "award": Set(d, "rewardProfileId", "wrong-profile"); break;
        }
        Assert.Throws<ArgumentException>(() => Validate(d, c, e, Receipts(c)));
    }
}
