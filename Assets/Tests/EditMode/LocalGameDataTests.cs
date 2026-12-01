using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class LocalGameDataTests
{
    const string Opener = "2027-local-opener";
    const string Won15 = "{\"version\":2,\"rules\":\"Official15\",\"winner\":0,\"games\":[2,0],\"finalGamePoints\":[15,11],\"gamePoints\":[15,9,15,11]}";
    const string Lost15 = "{\"version\":2,\"rules\":\"Official15\",\"winner\":1,\"games\":[0,2],\"finalGamePoints\":[11,15],\"gamePoints\":[9,15,11,15]}";

    sealed class SeasonSlot : IDisposable
    {
        readonly Type store = Type.GetType("JustSmash.CareerStore, Assembly-CSharp", true);
        readonly FieldInfo rootField = Type.GetType("JustSmash.LocalGameData, Assembly-CSharp", true)
            .GetField("EditorTestRoot", BindingFlags.Static | BindingFlags.NonPublic);
        readonly object oldRoot;
        readonly string root = Path.Combine(Application.dataPath, "..", ".utmp", Guid.NewGuid().ToString("N"));
        public readonly string id;
        public string FilePath => Path.Combine(root, "careers-v2", id + ".json");
        public object career;
        public SeasonSlot(int start = 0)
        {
            oldRoot = rootField.GetValue(null);
            rootField.SetValue(null, root);
            try { id = (string)Store("CreateV2", 0, start); Reload(); }
            catch { Dispose(); throw; }
        }
        public void Dispose() { rootField.SetValue(null, oldRoot); if (Directory.Exists(root)) Directory.Delete(root, true); }
        object Store(string name, params object[] args) => store.GetMethod(name).Invoke(null, args);
        public void Reload() => career = Store("LoadV2", id);
        public void Save() { Store("SaveV2", id, career); Reload(); }
        public void Tick() { Store("AdvanceV2Day", id, career); Reload(); }
        public void Skip(string edition) { Store("SkipV2Deadline", id, career, edition); Reload(); }
        public void Call(string name, params object[] args)
        {
            var method = career.GetType().GetMethod(name);
            Assert.That(method, Is.Not.Null, "Career." + name);
            method.Invoke(career, args);
        }
        public object Get(string name) => career.GetType().GetProperty(name)?.GetValue(career) ?? career.GetType().GetField(name)?.GetValue(career);
        public void Request(string edition) { Call("RequestEntry", edition); Save(); }
        public void Finish(string match, bool won) { Call("CompleteMatch", match, won ? Won15 : Lost15); Save(); }
        public void Accept() { Request(Opener); Tick(); Request(Opener); }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LocalFinalistRetainsNationalLicenceAfterPointsExpire(bool winsFinal)
    {
        using var s = new SeasonSlot();
        s.Accept(); s.Tick(); s.Tick(); s.Finish((string)s.Get("PendingMatchId"), true);
        Assert.That(s.Get("NationalAccessEditionId"), Is.Null.Or.Empty, "A semifinalist has not reached the final");
        s.Tick(); s.Finish((string)s.Get("PendingMatchId"), true);
        Assert.That(s.Get("NationalAccessEditionId"), Is.EqualTo(Opener), "The committed semifinal win earns the licence");
        s.Tick(); string final = (string)s.Get("PendingMatchId"); s.Finish(final, winsFinal);
        s.Finish(final, !winsFinal); s.Reload();
        Assert.That(s.Get("Titles"), Is.EqualTo(winsFinal ? 1 : 0));
        Assert.That(s.Get("Prize"), Is.EqualTo(winsFinal ? 1000 : 600));
        Assert.That(s.Get("Points"), Is.EqualTo(winsFinal ? 100 : 60));
        Assert.That(s.Get("unlocked"), Is.EqualTo(0), "A seasonal licence is not a legacy tier unlock");
        int expiry = (int)s.Get("day") + 364;
        var advance = s.career.GetType().GetMethod("AdvanceDays", BindingFlags.Instance | BindingFlags.NonPublic);
        while ((int)s.Get("day") < expiry)
        {
            string deadline = (string)s.Get("pendingDeadlineId");
            if (!string.IsNullOrEmpty(deadline)) s.Skip(deadline);
            int before = (int)s.Get("day"); advance.Invoke(s.career, new object[] { expiry - before }); s.Save();
            Assert.That((int)s.Get("day"), Is.GreaterThan(before));
        }
        s.Reload(); Assert.That(s.Get("Points"), Is.Zero);
        Assert.That(s.Get("NationalAccessEditionId"), Is.EqualTo(Opener), "Licence must outlive ranking points");
    }

    [Test] public void NationalStartIsAnOriginNotAnEntryResultOrRanking()
    {
        const string edition = "2027-national-1";
        using var s = new SeasonSlot(2);
        Assert.That(s.Get("NextEntryId"), Is.EqualTo(edition));
        Assert.That(s.Get("ActiveEntryId"), Is.Null.Or.Empty); Assert.That(s.Get("NationalAccessEditionId"), Is.Null.Or.Empty);
        Assert.That(((System.Collections.IList)s.Get("history")).Count, Is.Zero);
        foreach (string key in new[] { "day", "Points", "Titles", "Prize", "WorldPoints", "Rank", "skillPoints" }) Assert.That(s.Get(key), Is.EqualTo(0), key);
        Assert.That(s.Get("stamina"), Is.EqualTo(70)); Assert.That(s.Get("technique"), Is.EqualTo(70));
        s.Request(edition); byte[] before = File.ReadAllBytes(s.FilePath);
        s.career.GetType().GetField("start").SetValue(s.career, 0);
        Assert.That(Assert.Throws<TargetInvocationException>(s.Save).InnerException, Is.TypeOf<ArgumentException>());
        s.Reload(); Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(before));
        for (int day = 1; day <= 5; day++) s.Tick();
        Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(edition)); Assert.That(s.Get("PendingMatchId"), Is.Null.Or.Empty);
        var request = ((System.Collections.IList)s.Get("nationalEntries")).Cast<object>().Single();
        Assert.That(RankField(request, "requestedDay"), Is.EqualTo(0)); Assert.That(RankField(request, "status"), Is.EqualTo("Requested"));
        s.Skip(edition); s.Tick(); Assert.That(s.Get("day"), Is.EqualTo(6)); Assert.That(s.Get("Titles"), Is.EqualTo(0));
    }

    [Test] public void NationalStartStillHonoursAnExplicitLocalRequestAndCannotBeGrantedByEditingAnExistingSlot()
    {
        using (var local = new SeasonSlot())
        {
            byte[] unchanged = File.ReadAllBytes(local.FilePath);
            local.career.GetType().GetField("start").SetValue(local.career, 2);
            Assert.That(Assert.Throws<TargetInvocationException>(local.Save).InnerException, Is.TypeOf<ArgumentException>());
            local.Reload(); Assert.That(File.ReadAllBytes(local.FilePath), Is.EqualTo(unchanged)); Assert.That(local.Get("NextEntryId"), Is.EqualTo(Opener));
        }
        using var s = new SeasonSlot(2);
        s.Request("2027-national-1"); s.Request(Opener); s.Tick(); Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(Opener));
        s.Request(Opener); s.Tick(); s.Tick(); Assert.That((string)s.Get("PendingMatchId"), Does.StartWith(Opener + "/"));
        Assert.That(s.Get("Titles"), Is.EqualTo(0)); Assert.That(s.Get("skillPoints"), Is.EqualTo(0));
    }

    [Test] public void NationalRegistrationPersistsTheFinalistsRequestNotAPlaceInTheDraw()
    {
        using var s = new SeasonSlot();
        const string national = "2027-national-1";
        byte[] untouched = File.ReadAllBytes(s.FilePath);
        var denied = Assert.Throws<TargetInvocationException>(() => s.Request(national));
        Assert.That(denied.InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(untouched));
        s.Accept(); s.Tick();
        for (int round = 0; round < 3; round++) { s.Tick(); s.Finish((string)s.Get("PendingMatchId"), round < 2); }
        Assert.That(s.Get("Titles"), Is.Zero); Assert.That(s.Get("NationalAccessEditionId"), Is.EqualTo(Opener));
        Assert.That(s.Get("NextEntryId"), Is.EqualTo(national), "Runner-up must be able to register on 9 January");
        var series = ((Array)s.Get("seasonEditions")).Cast<object>().Where(e => (string)RankField(e, "kind") == "National Circuit").ToArray();
        Assert.That(series.Length, Is.EqualTo(13));
        for (int i = 0; i < series.Length; ++i)
        {
            int first = 7 + 28 * i; Assert.That(RankField(series[i], "startDay"), Is.EqualTo(first));
            Assert.That(RankField(series[i], "entryCloseDay"), Is.EqualTo(first - 2));
            Assert.That(RankField(series[i], "endDay"), Is.EqualTo(first + 4));
        }
        var oldRev = (int)s.Get("revision"); s.Request(national); s.Reload();
        Assert.That(s.Get("revision"), Is.GreaterThan(oldRev)); Assert.That(s.Get("day"), Is.EqualTo(5));
        Assert.That(s.Get("ActiveEntryId"), Is.EqualTo(national)); Assert.That(s.Get("Event"), Is.EqualTo("National Circuit"));
        Assert.That(s.Get("PendingMatchId"), Is.Null.Or.Empty); Assert.That(s.Get("WorldPoints"), Is.Zero);
        Assert.That(s.Get("Prize"), Is.EqualTo(600)); Assert.That(s.Get("skillPoints"), Is.EqualTo(22));
        var requests = ((System.Collections.IList)s.Get("nationalEntries")).Cast<object>().ToArray();
        Assert.That(requests.Length, Is.EqualTo(1)); var request = requests.Single();
        Assert.That(RankField(request, "eventInstanceId"), Is.EqualTo(national));
        Assert.That(RankField(request, "athleteId"), Is.EqualTo(s.id + ":athlete:0"));
        Assert.That(RankField(request, "requestedDay"), Is.EqualTo(5)); Assert.That(RankField(request, "status"), Is.EqualTo("Requested"));
        Assert.That(RankField(request, "reasonCode"), Is.EqualTo("AwaitingSelection"));
        var bytes = File.ReadAllBytes(s.FilePath);
        foreach (var wrong in new[] { national, "2027-national-2", "unknown-event" })
            Assert.That(Assert.Throws<TargetInvocationException>(() => s.Request(wrong)).InnerException, Is.TypeOf<InvalidOperationException>());
        foreach (var invalid in new (string field, object value)[] { ("athleteId", "foreign"), ("requestedDay", 3), ("status", "MainAccepted") })
        {
            var current = ((System.Collections.IList)s.Get("nationalEntries"))[0]; current.GetType().GetField(invalid.field).SetValue(current, invalid.value);
            Assert.That(Assert.Throws<TargetInvocationException>(s.Save).InnerException, Is.TypeOf<ArgumentException>());
            s.Reload();
        }
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(bytes));
    }

    [Test] public void NationalRegistrationBeforeTheLocalFinalDoesNotHideTheMatchOrRerollTheRequest()
    {
        using var s = new SeasonSlot(); const string national = "2027-national-1";
        s.Accept(); s.Tick(); s.Tick(); s.Finish((string)s.Get("PendingMatchId"), true);
        s.Tick(); s.Finish((string)s.Get("PendingMatchId"), true);
        s.Request(national); s.Tick();
        string final = (string)s.Get("PendingMatchId"); Assert.That(final, Does.StartWith(Opener + "/").And.Contain("/main/F-"));
        Assert.That(s.Get("pendingDeadlineId"), Is.Null.Or.Empty, "Play the local final before resolving the national deadline");
        s.Finish(final, false); s.Reload(); Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(national));
        var request = ((System.Collections.IList)s.Get("nationalEntries"))[0]; Assert.That(RankField(request, "requestedDay"), Is.EqualTo(4));
        Assert.That(RankField(request, "reasonCode"), Is.EqualTo("AwaitingSelection"));
        var bytes = File.ReadAllBytes(s.FilePath);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Tick()).InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(bytes));
        s.Skip(national); s.Reload(); request = ((System.Collections.IList)s.Get("nationalEntries"))[0];
        Assert.That(RankField(request, "status"), Is.EqualTo("Withdrawn")); Assert.That(RankField(request, "requestedDay"), Is.EqualTo(4));
        Assert.That(RankField(request, "withdrawnDay"), Is.EqualTo(5)); Assert.That(s.Get("ActiveEntryId"), Is.Null.Or.Empty);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Request(national)).InnerException, Is.TypeOf<InvalidOperationException>());
        s.Tick(); Assert.That(s.Get("day"), Is.EqualTo(6)); Assert.That(s.Get("Prize"), Is.EqualTo(600));
    }

    [Test] public void NationalSelectionLocksThePublishedFieldOnDeadlineWithoutUsingSaturdaysLocalPoints()
    {
        using var s = new SeasonSlot(); const string national = "2027-national-1";
        s.Accept(); s.Tick();
        for (int r = 0; r < 3; ++r) { s.Tick(); s.Finish((string)s.Get("PendingMatchId"), r < 2); }
        s.Request(national); var pending = File.ReadAllBytes(s.FilePath);
        var publish = s.career.GetType().GetMethod("PublishNationalSelection");
        Assert.That(publish, Is.Not.Null, "The dated request has no way to complete selection at its deadline");
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Call("PublishNationalSelection", "2027-national-2")).InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(pending));
        s.Call("PublishNationalSelection", national); s.Save();
        object Draw() => ((System.Collections.IList)s.Get("nationalDraws")).Cast<object>().Single(d => (string)RankField(d, "eventInstanceId") == national);
        object draw = Draw(); string locked = JsonUtility.ToJson(draw);
        Assert.That(s.Get("day"), Is.EqualTo(5)); Assert.That(s.Get("pendingDeadlineId"), Is.Null.Or.Empty);
        Assert.That(RankField(draw, "snapshotDay"), Is.EqualTo(0), "Use Monday 4 Jan, not Monday 11 Jan");
        var applicants = ((Array)RankField(draw, "applicants")).Cast<object>().ToArray();
        string player = s.id + ":athlete:0"; object me = applicants.Single(a => (string)RankField(a, "athleteId") == player);
        Assert.That(RankField(me, "points"), Is.EqualTo(0)); Assert.That(RankField(me, "rank"), Is.EqualTo(-1));
        Assert.That(RankField(me, "requestedDay"), Is.EqualTo(5));
        var ranked = applicants.Where(a => (int)RankField(a,"points") > 0).OrderBy(a => (int)RankField(a,"rank")).ToArray();
        var unranked = applicants.Where(a => (int)RankField(a,"rank") == -1).OrderBy(a => (int)RankField(a,"waitingSinceDay"))
            .ThenBy(a => (int)RankField(a,"requestedDay")).ThenBy(a => (string)RankField(a,"athleteId"), StringComparer.Ordinal).ToArray();
        Assert.That(ranked.Length, Is.GreaterThanOrEqualTo(16), "A real domestic field, not the eight Local participants");
        string[] Accepted(string status) => applicants.Where(a => (string)RankField(a,"status") == status).Select(a => (string)RankField(a,"athleteId")).ToArray();
        Assert.That(Accepted("MainAccepted"), Is.EquivalentTo(ranked.Take(12).Select(a => RankField(a,"athleteId"))));
        Assert.That(Accepted("QualifyingAccepted"), Is.SupersetOf(ranked.Skip(12).Take(4).Concat(unranked.Take(4)).Select(a => RankField(a,"athleteId")).ToArray()));
        Assert.That(((Array)RankField(draw,"fixtures")).Length, Is.EqualTo(19));
        Assert.That(s.Get("PendingMatchId"), Is.Null.Or.Empty); Assert.That(s.Get("skillPoints"), Is.EqualTo(22)); Assert.That(s.Get("Prize"), Is.EqualTo(600));
        s.Reload(); Assert.That(JsonUtility.ToJson(Draw()), Is.EqualTo(locked));
        var closed = File.ReadAllBytes(s.FilePath);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Call("PublishNationalSelection", national)).InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(closed), "No second draw");
        TestContext.WriteLine($"{national}: {applicants.Length} requests, {ranked.Length} ranked, {unranked.Length} unranked, player {RankField(me, "status")}");
    }

    static object RankField(object row, string name) => row.GetType().GetField(name)?.GetValue(row) ?? row.GetType().GetProperty(name).GetValue(row);
    static object[] LocalTable(SeasonSlot s, int publication)
    {
        var method = s.career.GetType().GetMethod("LocalStandingsAt");
        Assert.That(method, Is.Not.Null, "Klasemen harus berasal dari peserta dan hasil bagan Local");
        return ((Array)method.Invoke(s.career, new object[] { publication })).Cast<object>().ToArray();
    }

    [Test] public void LocalStandingsPublishTheEightDrawnAthletesOnMonday()
    {
        using var s = new SeasonSlot(); s.Accept(); s.Tick();
        for (int round = 0; round < 3; round++) { s.Tick(); s.Finish((string)s.Get("PendingMatchId"), round < 2); }
        int Rank(int tier) => (int)s.career.GetType().GetMethod("TierRank").Invoke(s.career, new object[] { tier });
        Assert.That(Rank(0), Is.Zero, "Saturday payout is not a published Monday rank");
        s.Tick(); s.Tick(); s.Reload(); Assert.That(s.Get("day"), Is.EqualTo(7));
        Assert.That(Rank(0), Is.EqualTo(2)); Assert.That(Rank(1), Is.Zero); Assert.That(Rank(2), Is.Zero);
        var before = File.ReadAllBytes(s.FilePath); var table = LocalTable(s, 7);
        var draw = ((System.Collections.IList)s.Get("localOpens"))[0];
        Assert.That(table.Select(r => RankField(r, "athleteId")), Is.EquivalentTo((string[])RankField(draw, "participants")));
        Assert.That(table.Select(r => RankField(r, "points")), Is.EqualTo(new[] { 100,60,35,35,18,18,18,18 }));
        Assert.That(table.Select(r => RankField(r, "rank")), Is.EqualTo(Enumerable.Range(1, 8)));
        Assert.That(RankField(table[1], "athleteId"), Is.EqualTo(s.id + ":athlete:0"));
        var final = ((Array)RankField(draw, "fixtures")).GetValue(6);
        Assert.That(RankField(table[0], "athleteId"), Is.EqualTo(RankField(final, "winnerId")));
        object counted = ((Array)RankField(table[1], "counted")).Cast<object>().Single();
        Assert.That(RankField(counted, "eventInstanceId"), Is.EqualTo(Opener)); Assert.That(RankField(counted, "resultDay"), Is.EqualTo(5));
        Assert.That(RankField(counted, "finalPlacement"), Is.EqualTo("F"));
        foreach (var tie in table.GroupBy(r => RankField(r, "points")))
        {
            var ids = tie.Select(r => (string)RankField(r, "athleteId")).ToArray();
            Assert.That(ids, Is.EqualTo(ids.OrderBy(id => id, StringComparer.Ordinal)), "Unbroken ties use stable athlete IDs");
        }
        Assert.That(LocalTable(s, 368).Length, Is.EqualTo(2)); Assert.That(LocalTable(s, 369), Is.Empty);
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(before), "Browsing a snapshot must not write the save");
    }

    [Test] public void SeasonRolloverCommitsNextCalendarBeforeEntriesOpenWithoutReplacingPastDraws()
    {
        using var s = new SeasonSlot();
        int Day(int y, int m, int d) => (new DateTime(y, m, d) - new DateTime(2027, 1, 4)).Days;
        object[] Rows() => ((Array)s.Get("seasonEditions")).Cast<object>().ToArray();
        string Id(object e) => (string)RankField(e, "id");
        string[] Season(int year) => Rows().Where(e => Id(e).StartsWith(year + "-", StringComparison.Ordinal)).Select(e => JsonUtility.ToJson(e)).ToArray();
        var advance = s.career.GetType().GetMethod("AdvanceDays", BindingFlags.NonPublic | BindingFlags.Instance);
        void Reach(int target)
        {
            while ((int)s.Get("day") < target)
            {
                if (!string.IsNullOrEmpty((string)s.Get("pendingDeadlineId"))) s.Skip((string)s.Get("pendingDeadlineId"));
                int was = (int)s.Get("day"); advance.Invoke(s.career, new object[] { target - was }); s.Save();
                Assert.That((int)s.Get("day"), Is.GreaterThan(was));
            }
        }
        s.Accept(); s.Tick(); s.Tick(); s.Finish((string)s.Get("PendingMatchId"), false);
        Reach(Day(2027, 11, 30)); string[] oldSeason = Season(2027);
        string oldDraw = JsonUtility.ToJson(((System.Collections.IList)s.Get("localOpens"))[0]);
        string oldReceipt = JsonUtility.ToJson(((System.Collections.IList)s.Get("history"))[0]);
        byte[] before = File.ReadAllBytes(s.FilePath); Assert.That(Season(2028), Is.Empty);
        using (File.Open(s.FilePath + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.That(Assert.Throws<TargetInvocationException>(s.Tick).InnerException, Is.InstanceOf<IOException>());
            Assert.That(s.Get("day"), Is.EqualTo(Day(2027, 11, 30))); Assert.That(Season(2028), Is.Empty);
            Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(before));
        }
        const string next = "2028-local-opener"; s.Tick();
        Assert.That(File.ReadAllText(s.FilePath), Does.Contain(next), "The calendar must be part of the committed day, not generated by browsing");
        string[] newSeason = Season(2028); var all = Rows();
        Assert.That(all.Select(Id).Distinct().Count(), Is.EqualTo(all.Length)); Assert.That(newSeason.Length, Is.EqualTo(65));
        Assert.That(Season(2027), Is.EqualTo(oldSeason)); Assert.That(all.Select(Id), Does.Contain("2028-olympics").And.Contain("2028-thomas-q").And.Contain("2028-thomas").And.Not.Contain("2028-worlds"));
        object Row(string id) => Array.Find(all, e => Id(e) == id);
        Assert.That(RankField(Row(next), "startDay"), Is.EqualTo(Day(2028, 1, 3)), "Only the inaugural 2027 opener starts on 7 January");
        Assert.That(RankField(Row("2028-national-1"), "startDay"), Is.EqualTo(Day(2028, 1, 10)));
        Assert.That(RankField(Row("2028-local-3"), "endDay"), Is.EqualTo(Day(2028, 3, 1)), "Include leap day in the third Local Open");
        Assert.That(RankField(Row(next), "rules"), Is.EqualTo("Official15"));
        Reach(Day(2027, 12, 19)); Assert.That(s.Get("NextEntryId"), Is.Null.Or.Empty); Assert.That(s.Get("NextAgendaDay"), Is.EqualTo(Day(2027, 12, 20)));
        s.Tick(); s.Request(next); Assert.That(s.Get("ActiveEntryId"), Is.EqualTo(next));
        Reach(Day(2028, 1, 1)); Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(next)); s.Request(next); s.Tick(); s.Tick();
        Assert.That((string)s.Get("PendingMatchId"), Does.StartWith(next + "/").And.Contain("/main/QF-"));
        byte[] saved = File.ReadAllBytes(s.FilePath); s.Reload(); Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(saved));
        Assert.That(Season(2028), Is.EqualTo(newSeason)); Assert.That(Season(2027), Is.EqualTo(oldSeason));
        Assert.That(JsonUtility.ToJson(((System.Collections.IList)s.Get("history"))[0]), Is.EqualTo(oldReceipt));
        Assert.That(JsonUtility.ToJson(((System.Collections.IList)s.Get("localOpens"))[0]), Is.EqualTo(oldDraw));
        Assert.That(s.Get("Prize"), Is.EqualTo(180)); Assert.That(s.Get("skillPoints"), Is.EqualTo(6));
        var through = s.career.GetType().GetField("calendarThroughYear", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(through.GetValue(s.career), Is.EqualTo(2028)); through.SetValue(s.career, 2032);
        Assert.That(Assert.Throws<TargetInvocationException>(s.Save).InnerException, Is.TypeOf<ArgumentException>());
        Assert.That(File.ReadAllBytes(s.FilePath), Is.EqualTo(saved));
    }

    [Test] public void LocalStandingsCountTenBestPlacementsNotTenLatest()
    {
        using var s = new SeasonSlot();
        var editions = ((Array)s.Get("seasonEditions")).Cast<object>().Where(e => (string)RankField(e, "kind") == "Local Open").Take(11).ToArray();
        Assert.That(editions.Length, Is.EqualTo(11));
        var advance = s.career.GetType().GetMethod("AdvanceDays", BindingFlags.Instance | BindingFlags.NonPublic);
        for (int i = 0; i < editions.Length; i++)
        {
            object e = editions[i]; string edition = (string)RankField(e, "id");
            int deadline = (int)RankField(e, "entryCloseDay");
            advance.Invoke(s.career, new object[] { deadline - (int)s.Get("day") }); s.Request(edition);
            for (int r = 0; r < 3; r++)
            {
                advance.Invoke(s.career, new object[] { (int)RankField(e, "startDay") + r - (int)s.Get("day") });
                string match = (string)s.Get("PendingMatchId"); if (match != null) s.Finish(match, i == 0 || i < 10 && r < 2);
            }
        }
        s.Save(); s.Tick(); s.Tick();
        var player = LocalTable(s, (int)s.Get("day")).Single(r => (string)RankField(r, "athleteId") == s.id + ":athlete:0");
        Assert.That(RankField(player, "points"), Is.EqualTo(640), "100 + nine runner-up results; last QF excluded");
        var counted = ((Array)RankField(player, "counted")).Cast<object>().ToArray(); Assert.That(counted.Length, Is.EqualTo(10));
        Assert.That(counted.Select(r => RankField(r, "eventInstanceId")), Is.EquivalentTo(editions.Take(10).Select(e => RankField(e, "id"))));
    }

    [Test] public void LocalOpenEntryStopsAtDeadlineAndPublishesOnlyTheDueQuarterfinal()
    {
        using var s = new SeasonSlot();
        Assert.That(s.Get("NextEntryId"), Is.EqualTo(Opener));
        Assert.That(s.Get("NextAgendaDay"), Is.EqualTo(1));
        s.Request(Opener);
        Assert.That(s.Get("day"), Is.EqualTo(0));
        Assert.That(s.Get("ActiveEntryId"), Is.EqualTo(Opener));
        Assert.That(s.Get("PendingMatchId"), Is.Null);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Call("RequestEntry", Opener)).InnerException, Is.TypeOf<InvalidOperationException>());
        s.Tick();
        Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(Opener));
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Tick()).InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Request("2027-worlds")).InnerException, Is.TypeOf<InvalidOperationException>());
        s.Request(Opener);
        Assert.That(s.Get("day"), Is.EqualTo(1));
        Assert.That(string.IsNullOrEmpty((string)s.Get("pendingDeadlineId")), Is.True);
        Assert.That(s.Get("NextAgendaDay"), Is.EqualTo(3));
        Assert.That(s.Get("PendingMatchId"), Is.Null);
        s.Tick(); Assert.That(s.Get("PendingMatchId"), Is.Null);
        s.Tick();
        string match = (string)s.Get("PendingMatchId"), opponent = (string)s.Get("Opponent");
        Assert.That(match, Is.Not.Null.And.Not.Empty);
        Assert.That(opponent, Is.Not.Null.And.Not.Empty);
        Assert.That(s.Get("RoundLabel"), Is.EqualTo("Perempat final"));
        Assert.That(s.Get("Event"), Is.EqualTo("Local Open"));
        Assert.That(s.Get("tier"), Is.EqualTo(-1));
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Tick()).InnerException, Is.TypeOf<InvalidOperationException>());
        s.Reload();
        Assert.That(s.Get("PendingMatchId"), Is.EqualTo(match));
        Assert.That(s.Get("Opponent"), Is.EqualTo(opponent));
    }

    [TestCase(0, 18, 180, 6, 0)]
    [TestCase(1, 35, 350, 14, 0)]
    [TestCase(2, 60, 600, 22, 0)]
    [TestCase(3, 100, 1000, 24, 1)]
    public void LocalOpenPlacementIsPaidOnceAfterReloadAndLaterDay(int wins, int points, int credits, int sp, int titles)
    {
        using var s = new SeasonSlot();
        s.Accept(); s.Tick();
        var matches = new System.Collections.Generic.HashSet<string>();
        var opponents = new System.Collections.Generic.HashSet<string>();
        string terminal = null;
        for (int r = 0; r < Math.Min(3, wins + 1); r++)
        {
            s.Tick();
            terminal = (string)s.Get("PendingMatchId");
            Assert.That(terminal, Is.Not.Null.And.Not.Empty);
            Assert.That(matches.Add(terminal), Is.True);
            Assert.That(opponents.Add((string)s.Get("Opponent")), Is.True);
            Assert.That(s.Get("day"), Is.EqualTo(3 + r));
            Assert.That(s.Get("RoundLabel"), Is.EqualTo(new[] { "Perempat final", "Semifinal", "Final" }[r]));
            Assert.That(s.Get("ActiveEntryId"), Is.EqualTo(Opener));
            Assert.That(s.Get("Prize"), Is.Zero);
            Assert.That(Assert.Throws<TargetInvocationException>(() => s.Finish("wrong-match", true)).InnerException, Is.TypeOf<InvalidOperationException>());
            s.Finish(terminal, r < wins);
            Assert.That(s.Get("PendingMatchId"), Is.Null);
            Assert.That(s.Get("day"), Is.EqualTo(3 + r), "Result callback must not run tomorrow's tick");
        }
        Assert.That(s.Get("ActiveEntryId"), Is.Null);
        while ((int)s.Get("day") <= 5) s.Tick(); // Finish the NPC side even after early elimination.
        s.Finish(terminal, wins != 3); // Conflicting delayed callback cannot change the receipt.
        Assert.That(s.Get("skillPoints"), Is.EqualTo(sp));
        Assert.That(s.Get("Titles"), Is.EqualTo(titles));
        Assert.That(s.Get("Prize"), Is.EqualTo(credits));
        Assert.That(s.Get("Points"), Is.EqualTo(points));
        Assert.That(s.Get("WorldPoints"), Is.Zero);
        var receipts = ((System.Collections.IList)s.Get("history")).Cast<object>().ToArray();
        Assert.That(receipts.Length, Is.EqualTo(matches.Count));
        Assert.That(receipts.Count(x => !string.IsNullOrEmpty((string)x.GetType().GetField("rewardId").GetValue(x))), Is.EqualTo(1));
        var draw = ((System.Collections.IList)s.Get("localOpens"))[0];
        var fixtures = (Array)draw.GetType().GetField("fixtures").GetValue(draw);
        Assert.That(fixtures.Length, Is.EqualTo(7));
        Assert.That(fixtures.Cast<object>().All(f => !string.IsNullOrEmpty((string)f.GetType().GetField("winnerId").GetValue(f))), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LocalOpenSkipStaysClosedAndNextRealEditionCanBeEntered(bool requested)
    {
        using var s = new SeasonSlot();
        if (requested) s.Request(Opener);
        s.Tick(); s.Skip(Opener);
        Assert.That(s.Get("ActiveEntryId"), Is.Null);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Request(Opener)).InnerException, Is.TypeOf<InvalidOperationException>());
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Call("Register", 0)).InnerException, Is.TypeOf<InvalidOperationException>());
        int open = (int)s.Get("NextAgendaDay");
        Assert.That(open, Is.InRange(2, 28));
        while ((int)s.Get("day") < open) s.Tick();
        string next = (string)s.Get("NextEntryId");
        Assert.That(next, Is.Not.Null.And.Not.Empty.And.Not.EqualTo(Opener));
        s.Request(next);
        for (int i = 0; i < 14 && string.IsNullOrEmpty((string)s.Get("pendingDeadlineId")); i++) s.Tick();
        Assert.That(s.Get("pendingDeadlineId"), Is.EqualTo(next));
        s.Request(next); s.Tick(); s.Tick();
        Assert.That(s.Get("PendingMatchId"), Is.Not.Null.And.Not.Empty);
        Assert.That(s.Get("RoundLabel"), Is.EqualTo("Perempat final"));
    }

    [Test] public void LocalOpenDrawAndFixtureIdsSurviveCorruptionWithoutReroll()
    {
        using var s = new SeasonSlot();
        s.Tick(); // Accept on deadline without an earlier request.
        s.Request(Opener);
        object Draw() => ((System.Collections.IList)s.Get("localOpens"))[0];
        var draw = Draw();
        var participants = (string[])draw.GetType().GetField("participants").GetValue(draw);
        Assert.That(participants.Distinct().Count(), Is.EqualTo(8));
        var fixtures = ((Array)draw.GetType().GetField("fixtures").GetValue(draw)).Cast<object>().ToArray();
        string[] ids = fixtures.Select(f => (string)f.GetType().GetField("matchId").GetValue(f)).ToArray();
        Assert.That(ids.Distinct().Count(), Is.EqualTo(7));
        string locked = JsonUtility.ToJson(draw);
        s.Tick();
        Assert.That(JsonUtility.ToJson(Draw()), Is.EqualTo(locked));
        byte[] backup = File.ReadAllBytes(s.FilePath + ".bak");
        s.Tick();
        string match = (string)s.Get("PendingMatchId"), playedDay = JsonUtility.ToJson(Draw());
        Assert.That(ids, Does.Contain(match));
        backup = File.ReadAllBytes(s.FilePath + ".bak");
        string good = File.ReadAllText(s.FilePath);
        File.WriteAllText(s.FilePath, good.Replace(match, "broken-fixture-id"));
        s.Reload();
        Assert.That(s.Get("day"), Is.EqualTo(2), "Invalid match identity must recover the good backup");
        s.Tick();
        Assert.That(File.ReadAllBytes(s.FilePath + ".bak"), Is.EqualTo(backup));
        Assert.That(s.Get("PendingMatchId"), Is.EqualTo(match));
        Assert.That(JsonUtility.ToJson(Draw()), Is.EqualTo(playedDay), "Replaying committed day uses the same locked draw and NPC results");
    }

    [Test] public void LocalOpenUpgradePreservesOldSeasonalPendingAndItsLegacyPayout()
    {
        using var s = new SeasonSlot();
        string old = "{\"version\":2,\"id\":\"" + s.id + "\",\"legacy\":{\"version\":1,\"slot\":1,\"revision\":5,\"day\":1,\"tier\":0,\"round\":0,\"eventNumber\":1,\"unlocked\":0,\"stamina\":70,\"technique\":70,\"history\":[],\"pendingDeadlineId\":\"2027-local-opener\",\"seasonEditions\":[{\"id\":\"2027-local-opener\",\"kind\":\"Local Open\",\"rules\":\"Official15\",\"startDay\":3,\"endDay\":5,\"entryCloseDay\":1,\"rulesetVersion\":1,\"seed\":-5}]}}";
        File.WriteAllText(s.FilePath, old);
        s.Reload();
        Assert.That(File.ReadAllText(s.FilePath), Is.EqualTo(old), "Loading an old season must not write its upgrade");
        Assert.That(s.Get("PendingMatchId"), Is.EqualTo("1:1:0:0"));
        Assert.That(s.Get("NextEntryId"), Is.Null);
        Assert.That(Assert.Throws<TargetInvocationException>(() => s.Request(Opener)).InnerException, Is.TypeOf<InvalidOperationException>());
        s.Skip(Opener); s.Finish("1:1:0:0", true);
        Assert.That(s.Get("PendingMatchId"), Is.EqualTo("1:1:0:1"));
        Assert.That(s.Get("Opponent"), Is.EqualTo("Daru Naven"));
        s.Finish("1:1:0:1", true);
        Assert.That(s.Get("Titles"), Is.EqualTo(1));
        Assert.That(s.Get("Prize"), Is.EqualTo(800));
        Assert.That(s.Get("NextAgendaDay"), Is.InRange(5, 28));
    }

    [Test] public void ImportLegacyCareersKeepsIdenticalAthletesSeparateAndLeavesOriginalsUntouched()
    {
        var data = Type.GetType("JustSmash.LocalGameData, Assembly-CSharp", true);
        var store = Type.GetType("JustSmash.CareerStore, Assembly-CSharp", true);
        var rootField = data.GetField("EditorTestRoot", BindingFlags.Static | BindingFlags.NonPublic);
        var originalRoot = rootField.GetValue(null);
        string root = Path.Combine(Application.dataPath, "..", ".utmp", Guid.NewGuid().ToString("N"));
        string folder = Path.Combine(root, "careers");
        Directory.CreateDirectory(folder);
        rootField.SetValue(null, root);
        try
        {
            string first = Path.Combine(folder, "slot-1-v1.json");
            string second = Path.Combine(folder, "slot-2-v1.json.bak");
            const string a = "{\"version\":1,\"slot\":1,\"athlete\":0,\"revision\":5,\"day\":12,\"tier\":0,\"eventNumber\":2,\"round\":1,\"history\":[]}";
            const string b = "{\"version\":1,\"slot\":2,\"athlete\":0,\"revision\":4,\"day\":13,\"history\":[]}";
            File.WriteAllText(first, a);
            File.WriteAllText(second, b);
            store.GetMethod("Load").Invoke(null, new object[] { 1 });
            Assert.That(Directory.GetFiles(folder).Length, Is.EqualTo(2), "Reading legacy slots must not migrate them");
            var import = store.GetMethod("ImportLegacy", new[] { typeof(int) });
            Assert.That(import, Is.Not.Null, "Explicit import to opaque slot identity is missing");
            string Import(int slot) => (string)import.Invoke(null, new object[] { slot });
            string left = Import(1), right = Import(2);
            Assert.That(Guid.TryParseExact(left, "N", out _) && Guid.TryParseExact(right, "N", out _), Is.True);
            Assert.That(left, Is.Not.EqualTo(right));
            Assert.That(Import(1), Is.EqualTo(left));
            var load = store.GetMethod("LoadImported", new[] { typeof(string) });
            object migrated = load.Invoke(null, new object[] { left });
            var model = migrated.GetType();
            Assert.That(model.GetProperty("PendingMatchId").GetValue(migrated), Is.EqualTo("1:2:0:1"));
            Assert.That(model.GetProperty("Opponent").GetValue(migrated), Is.EqualTo("Tavi Daren"));
            Assert.That(model.GetField("day").GetValue(migrated), Is.EqualTo(12));

            var loadV2 = store.GetMethod("LoadV2");
            var saveV2 = store.GetMethod("SaveV2");
            object Editable(string id) => loadV2.Invoke(null, new object[] { id });
            Assert.That(model.GetProperty("PendingMatchId").GetValue(Editable(left)), Is.EqualTo("1:2:0:1"));
            var editable = Editable(right);
            model.GetMethod("Train").Invoke(editable, null);
            saveV2.Invoke(null, new[] { right, editable });
            Assert.That(model.GetField("day").GetValue(Editable(right)), Is.EqualTo(14));
            Assert.That(model.GetField("day").GetValue(Editable(left)), Is.EqualTo(12));

            const string receipt = "1:2:0:1";
            const string score = "{\"version\":2,\"rules\":\"Official15\",\"winner\":0,\"games\":[2,0],\"finalGamePoints\":[15,11],\"gamePoints\":[15,9,15,11]}";
            var final = Editable(left);
            var complete = model.GetMethod("CompleteMatch");
            complete.Invoke(final, new object[] { receipt, score });
            saveV2.Invoke(null, new[] { left, final });
            final = Editable(left);
            complete.Invoke(final, new object[] { receipt, score });
            Assert.That(model.GetProperty("PendingMatchId").GetValue(final), Is.Null);
            Assert.That(model.GetProperty("Titles").GetValue(final), Is.EqualTo(1));
            Assert.That(model.GetProperty("Prize").GetValue(final), Is.EqualTo(800));
            var history = (System.Collections.IList)model.GetField("history").GetValue(final);
            Assert.That(history.Count, Is.EqualTo(1));
            var entry = history[0];
            Assert.That(entry.GetType().GetField("opponent").GetValue(entry), Is.EqualTo("Tavi Daren"));
            Assert.That(entry.GetType().GetField("gamePoints").GetValue(entry), Is.EqualTo(new[] { 15, 9, 15, 11 }));
            Assert.That(Import(2), Is.EqualTo(right));
            Assert.That(File.ReadAllText(first), Is.EqualTo(a));
            Assert.That(File.ReadAllText(second), Is.EqualTo(b));

            string corrupt = Path.Combine(root, "careers-v2", "legacy-1.json");
            File.Delete(Path.Combine(root, "careers-v2", left + ".json")); // Exercise import lookup, not the edited file.
            File.WriteAllText(corrupt, "{}");
            var listed = (string[])store.GetMethod("ListV2").Invoke(null, null);
            Assert.That(listed, Is.EquivalentTo(new[] { right }));
            Assert.That(model.GetField("day").GetValue(Editable(right)), Is.EqualTo(14));
            Assert.That(File.ReadAllText(corrupt), Is.EqualTo("{}"));
        }
        finally
        {
            rootField.SetValue(null, originalRoot);
            Directory.Delete(root, true);
        }
    }

    [Test] public void CareerV2PersistsFourIndependentSlotsAndRejectsStaleWrites()
    {
        var data = Type.GetType("JustSmash.LocalGameData, Assembly-CSharp", true);
        var store = Type.GetType("JustSmash.CareerStore, Assembly-CSharp", true);
        var rootField = data.GetField("EditorTestRoot", BindingFlags.Static | BindingFlags.NonPublic);
        var originalRoot = rootField.GetValue(null);
        string root = Path.Combine(Application.dataPath, "..", ".utmp", Guid.NewGuid().ToString("N"));
        rootField.SetValue(null, root);
        try
        {
            var create = store.GetMethod("CreateV2");
            Assert.That(create, Is.Not.Null, "Creating an editable v2 slot is not implemented");
            var load = store.GetMethod("LoadV2");
            var save = store.GetMethod("SaveV2");
            var ids = Enumerable.Range(0, 4).Select(_ => (string)create.Invoke(null, new object[] { 0, 0 })).ToArray();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(4));
            object Load(string id) => load.Invoke(null, new object[] { id });
            var fourth = Load(ids[3]);
            var stale = Load(ids[3]);
            var model = fourth.GetType();
            var editions = model.GetField("seasonEditions");
            Assert.That(editions, Is.Not.Null, "Slot-owned calendar missing");
            var initial = (Array)editions.GetValue(fourth);
            var kinds = initial.Cast<object>().Select(e => (string)RankField(e, "kind")).ToArray();
            Assert.That(kinds.Count(k => k == "Local Open"), Is.EqualTo(13));
            Assert.That(kinds.Count(k => k == "National Circuit"), Is.EqualTo(13));
            Assert.That(kinds.Count(k => k != "Local Open" && k != "National Circuit"), Is.EqualTo(37));
            Assert.That(initial.Length, Is.EqualTo(63));
            Assert.That(initial.Cast<object>().Select(e => (string)RankField(e, "id")).Distinct().Count(), Is.EqualTo(63));
            var opener = initial.Cast<object>().Single(e => (string)e.GetType().GetField("id").GetValue(e) == "2027-local-opener");
            Assert.That(opener.GetType().GetField("startDay").GetValue(opener), Is.EqualTo(3));
            Assert.That(opener.GetType().GetField("entryCloseDay").GetValue(opener), Is.EqualTo(1));
            Assert.That(opener.GetType().GetField("rules").GetValue(opener), Is.EqualTo("Official15"));
            string[] EditionJson(object value) => ((Array)editions.GetValue(value)).Cast<object>().Select(e => JsonUtility.ToJson(e)).ToArray();
            string[] before = EditionJson(fourth);
            var day = model.GetField("day");
            model.GetMethod("Train").Invoke(fourth, null);
            save.Invoke(null, new[] { ids[3], fourth });
            Assert.That(EditionJson(Load(ids[3])), Is.EqualTo(before));
            Assert.That(day.GetValue(Load(ids[3])), Is.EqualTo(1));
            Assert.That(day.GetValue(Load(ids[0])), Is.EqualTo(0));
            var conflict = Assert.Throws<TargetInvocationException>(() => save.Invoke(null, new[] { ids[3], stale }));
            Assert.That(conflict.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(day.GetValue(Load(ids[3])), Is.EqualTo(1));
            string path = Path.Combine(root, "careers-v2", ids[3] + ".json");
            byte[] backup = File.ReadAllBytes(path + ".bak");
            var newer = Load(ids[3]);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"day\":1", "\"day\":-1"));
            fourth = Load(ids[3]);
            Assert.That(day.GetValue(fourth), Is.Zero);
            model.GetMethod("Train").Invoke(fourth, null);
            save.Invoke(null, new[] { ids[3], fourth });
            Assert.That(day.GetValue(Load(ids[3])), Is.EqualTo(1));
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(backup));
            var rejected = Assert.Throws<TargetInvocationException>(() => save.Invoke(null, new[] { ids[3], newer }));
            Assert.That(rejected.InnerException, Is.TypeOf<InvalidOperationException>());
            File.Copy(Path.Combine(root, "careers-v2", ids[0] + ".json"), path, true);
            var ownBackup = Load(ids[3]);
            Assert.That(day.GetValue(ownBackup), Is.Zero);
            save.Invoke(null, new[] { ids[3], ownBackup });
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(backup));
            Assert.That(Directory.Exists(Path.Combine(root, "careers")), Is.False);
        }
        finally
        {
            rootField.SetValue(null, originalRoot);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SeasonalActionsPersistAndRespectPendingDeadline(bool register)
    {
        var data = Type.GetType("JustSmash.LocalGameData, Assembly-CSharp", true);
        var store = Type.GetType("JustSmash.CareerStore, Assembly-CSharp", true);
        var field = data.GetField("EditorTestRoot", BindingFlags.Static | BindingFlags.NonPublic);
        var old = field.GetValue(null);
        string root = Path.Combine(Application.dataPath, "..", ".utmp", Guid.NewGuid().ToString("N"));
        field.SetValue(null, root);
        try
        {
            string id = (string)store.GetMethod("CreateV2").Invoke(null, new object[] { 0, 0 });
            object Load() => store.GetMethod("LoadV2").Invoke(null, new object[] { id });
            var c = Load(); var type = c.GetType();
            if (register)
            {
                type.GetMethod("RequestEntry").Invoke(c, new object[] { Opener });
                Assert.That(type.GetField("day").GetValue(c), Is.Zero);
            }
            type.GetMethod("Train").Invoke(c, null);
            store.GetMethod("SaveV2").Invoke(null, new[] { id, c });
            c = Load();
            Assert.That(type.GetField("pendingDeadlineId").GetValue(c), Is.EqualTo("2027-local-opener"));
            foreach (string action in new[] { "Train", "Register" })
                Assert.That(Assert.Throws<TargetInvocationException>(() => type.GetMethod(action).Invoke(c, action == "Train" ? null : new object[] { 0 })).InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(type.GetField("day").GetValue(c), Is.EqualTo(1));
            store.GetMethod("SkipV2Deadline").Invoke(null, new[] { id, c, "2027-local-opener" });
            Assert.That(string.IsNullOrEmpty((string)type.GetField("pendingDeadlineId").GetValue(Load())), Is.True);
        }
        finally { field.SetValue(null, old); if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [TestCase(2027, "World Championships", 1)]
    [TestCase(2028, "Olympics", 3)]
    [TestCase(2029, "World Championships", 1)]
    [TestCase(2032, "Olympics", 3)]
    public void CareerSeasonKeepsTourAndMajorDatesSeparate(int year, string major, int majorCount)
    {
        var type = Type.GetType("JustSmash.CareerCalendar, Assembly-CSharp");
        Assert.That(type, Is.Not.Null, "Season calendar missing");
        var rows = ((Array)type.GetMethod("BuildSeason").Invoke(null, new object[] { year })).Cast<object>().ToArray();
        object Get(object row, string field) => row.GetType().GetField(field).GetValue(row);
        string Kind(object row) => (string)Get(row, "Kind");
        DateTime Start(object row) => (DateTime)Get(row, "Start");
        DateTime End(object row) => (DateTime)Get(row, "End");
        var tour = rows.Where(row => Kind(row).StartsWith("Super ")).ToArray();
        var majors = rows.Where(row => Kind(row) == major || Kind(row).StartsWith("Thomas")).ToArray();
        Assert.That(majors.Length, Is.EqualTo(majorCount));
        Assert.That(tour.Length, Is.EqualTo(35));
        Assert.That(tour.Select(Start).Distinct().Count(), Is.EqualTo(35));
        Assert.That(rows.Count(row => Kind(row) == "World Tour Finals"), Is.EqualTo(1));
        Assert.That(rows.Any(row => Kind(row) == (major == "Olympics" ? "World Championships" : "Olympics")), Is.False);
        Assert.That(tour.Any(row => majors.Any(block => Start(row) <= End(block) && End(row) >= Start(block))), Is.False);
        Assert.That(Start(majors.Single(row => Kind(row) == major)), Is.EqualTo(new DateTime(year, 7, major == "Olympics" ? 15 : 14)));
        if (year == 2027)
        {
            var local = rows.Where(row => Kind(row) == "Local Open").OrderBy(Start).ToArray();
            Assert.That(local.Length, Is.EqualTo(13));
            Assert.That(Start(local[1]), Is.EqualTo(Start(local[0]).AddDays(28)));
            var opener = local[0];
            Assert.That(Start(opener), Is.EqualTo(new DateTime(2027, 1, 7)));
            Assert.That(Get(opener, "EntryClose"), Is.EqualTo(new DateTime(2027, 1, 5)));
        }
    }

    [Test] public void CareerAdvancePersistsFirstDeadlineBeforeContinuing()
    {
        var data = Type.GetType("JustSmash.LocalGameData, Assembly-CSharp", true);
        var store = Type.GetType("JustSmash.CareerStore, Assembly-CSharp", true);
        var rootField = data.GetField("EditorTestRoot", BindingFlags.Static | BindingFlags.NonPublic);
        var previousRoot = rootField.GetValue(null);
        string root = Path.Combine(Application.dataPath, "..", ".utmp", Guid.NewGuid().ToString("N"));
        rootField.SetValue(null, root);
        try
        {
            string id = (string)store.GetMethod("CreateV2").Invoke(null, new object[] { 0, 0 });
            object Load() => store.GetMethod("LoadV2").Invoke(null, new object[] { id });
            var advance = store.GetMethod("AdvanceV2Day");
            Assert.That(advance, Is.Not.Null, "Durable day advance missing");
            var start = Load();
            var model = start.GetType();
            var day = model.GetField("day");
            var decision = model.GetField("pendingDeadlineId");
            advance.Invoke(null, new[] { id, start });
            Assert.That(day.GetValue(start), Is.Zero, "Caller still owns the old committed snapshot");
            var checkpoint = Load();
            Assert.That(day.GetValue(checkpoint), Is.EqualTo(1));
            Assert.That(decision.GetValue(checkpoint), Is.EqualTo("2027-local-opener"));
            var error = Assert.Throws<TargetInvocationException>(() => advance.Invoke(null, new[] { id, checkpoint }));
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(day.GetValue(Load()), Is.EqualTo(1));

            var skip = store.GetMethod("SkipV2Deadline");
            Assert.That(skip, Is.Not.Null, "Explicit deadline skip missing");
            var wrong = Assert.Throws<TargetInvocationException>(() => skip.Invoke(null, new[] { id, checkpoint, "wrong-edition" }));
            Assert.That(wrong.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(decision.GetValue(Load()), Is.EqualTo("2027-local-opener"));
            skip.Invoke(null, new[] { id, checkpoint, "2027-local-opener" });
            var resolved = Load();
            Assert.That(day.GetValue(resolved), Is.EqualTo(1));
            Assert.That(string.IsNullOrEmpty((string)decision.GetValue(resolved)), Is.True);
            Assert.That(model.GetField("tier").GetValue(resolved), Is.EqualTo(-1));
            advance.Invoke(null, new[] { id, resolved });
            Assert.That(day.GetValue(Load()), Is.EqualTo(2));
        }
        finally
        {
            rootField.SetValue(null, previousRoot);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Test] public void HostPreferencesStayInsideWorkspaceAndPreserveMalformedValue()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("JustSmash.LocalGameData")).FirstOrDefault(t => t != null);
        Assert.That(type, Is.Not.Null, "LocalGameData missing");
        string root = (string)type.GetProperty("Root").GetValue(null);
        string expected = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".hermes", "local-game-data"));
        Assert.That(root, Is.EqualTo(expected));
        string key = "test-" + Guid.NewGuid().ToString("N");
        string path = Path.Combine(root, "prefs", key + ".txt");
        object Call(string name, params object[] args) => type.GetMethod(name).Invoke(null, args);
        try
        {
            Call("SetFloat", key, .75f);
            Assert.That((float)Call("GetFloat", key, 0f), Is.EqualTo(.75f));
            Call("SetString", key, "malformed");
            Assert.That((float)Call("GetFloat", key, .5f), Is.EqualTo(.5f));
            Assert.That(File.ReadAllText(path), Is.EqualTo("malformed"));
            var error = Assert.Throws<TargetInvocationException>(() => Call("SetString", "../escape", "bad"));
            Assert.That(error.InnerException, Is.TypeOf<ArgumentException>());
        }
        finally
        {
            foreach (string suffix in new[] { "", ".tmp", ".bak" })
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
        }
    }
}
