using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CareerSeasonJourneyTests : PreferenceFixture
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    Type type; UnityEngine.Object court;
    object Prop(string name) => type.GetProperty(name, Flags).GetValue(court);
    string ScreenName => (string)Prop("ScreenName");
    object Slot => Prop("ActiveCareer");
    object SlotField(string name) => Slot.GetType().GetField(name, Flags).GetValue(Slot);
    IEnumerator Boot()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot"); yield return null;
        type = Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true);
        court = UnityEngine.Object.FindFirstObjectByType(type);
    }
    void Tap(string action)
    {
        Rect rect = (Rect)type.GetMethod("UiActionRect", Flags).Invoke(court, new object[] { action });
        Assert.That(rect.width, Is.GreaterThanOrEqualTo(48), action + " absent from " + ScreenName);
        type.GetMethod("PointerDown", Flags).Invoke(court, new object[] { 81, rect.center });
        type.GetMethod("PointerUp", Flags).Invoke(court, new object[] { 81 });
    }
    string VisibleTournamentText()
    {
        // Read the rendered labels rather than a second fixture-built version of the draw.
        var label = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
        var labels = UnityEngine.Object.FindObjectsByType(label, FindObjectsSortMode.None);
        return string.Join("\n", Array.ConvertAll(labels, item => (string)label.GetProperty("text").GetValue(item)));
    }
    [UnityTest] public IEnumerator TournamentListKeepsFilterPageAndShowsTheSavedDraw()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet"); Tap("TabKalender");
        string edition = (string)SlotProp("NextEntryId");
        Tap("Filter status"); // Bisa diikuti → Terdaftar; no entry until requested.
        Assert.That(VisibleTournamentText(), Does.Contain("Belum ada turnamen"));
        Tap("Filter status"); Tap("Filter jenis"); // Semua status, Local Open only.
        Tap("Agenda berikut");
        string[] Keys() => (string[])Prop("UiActions");
        string row = Array.Find(Keys(), k => k.StartsWith("Edisi:", StringComparison.Ordinal));
        Assert.That(row, Is.Not.Null); Assert.That(row, Is.Not.EqualTo("Edisi:" + edition));
        var savedRows = Array.FindAll(Keys(), k => k.StartsWith("Edisi:", StringComparison.Ordinal));
        string slotId = (string)SlotField("v2Id");
        string file = System.IO.Path.Combine(DataDirectory, "careers-v2", slotId + ".json");
        var before = System.IO.File.ReadAllBytes(file);
        Tap(row); Assert.That(VisibleTournamentText(), Does.Contain("Local Open").And.Contain("Batas pendaftaran"));
        Tap("Kembali"); Assert.That(Array.FindAll(Keys(), k => k.StartsWith("Edisi:", StringComparison.Ordinal)), Is.EqualTo(savedRows));
        Assert.That(VisibleTournamentText(), Does.Contain("Jenis: Local Open").And.Contain("Status: Semua"));
        Assert.That(System.IO.File.ReadAllBytes(file), Is.EqualTo(before), "Browsing must not change the slot");
        Tap("Filter status"); Tap("Edisi:" + edition); Tap("Daftar Local Open");
        yield return SimulateTo(1); Tap("Konfirmasi Local Open"); yield return SimulateTo(3);
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Tap("TabKalender"); Tap("Filter status");
        Tap("Edisi:" + edition);
        string opponent = (string)SlotProp("Opponent"), me = (string)SlotProp("Name");
        string bracket = VisibleTournamentText();
        // Each quarter fits the same viewport page or the adjacent pair in compact mode.
        if (!bracket.Contains(opponent) || !bracket.Contains(me))
        {
            Tap("Pasangan berikut"); bracket += "\n" + VisibleTournamentText();
        }
        Assert.That(bracket, Does.Contain("Perempat final").And.Contain(opponent).And.Contain(me));
        Tap("Ronde berikut"); Assert.That(VisibleTournamentText(), Does.Contain("Semifinal").And.Contain("Belum ditentukan"));
        Tap("Kembali"); Assert.That(Array.FindAll(Keys(), k => k.StartsWith("Edisi:", StringComparison.Ordinal)), Is.EqualTo(new[] { "Edisi:" + edition }));
        Assert.That((int)SlotField("day"), Is.EqualTo(3));
    }
    [UnityTest] public IEnumerator FirstLocalEntryKeepsRegistrationDayAndOpensScheduledQuarterfinal()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet"); Tap("TabKalender");
        Tap("Daftar Local Open"); Assert.That(SlotField("day"), Is.EqualTo(0), "Registration must not advance 4 January");
        string id = (string)SlotField("v2Id");
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("v2Id"), Is.EqualTo(id));
        Assert.That(SlotField("day"), Is.EqualTo(0));
        Tap("Lanjutkan simulasi");
        float limit = Time.realtimeSinceStartup + 5;
        while ((int)SlotField("day") == 0 && Time.realtimeSinceStartup < limit) yield return null;
        Assert.That(SlotField("day"), Is.EqualTo(1), "Entry decision for 5 January");
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("day"), Is.EqualTo(1));
        Tap("Konfirmasi Local Open"); Assert.That(SlotField("day"), Is.EqualTo(1));
        var bracket = ((System.Collections.IList)SlotField("localOpens"))[0];
        var participants = (string[])bracket.GetType().GetField("participants").GetValue(bracket);
        Assert.That(participants.Length, Is.EqualTo(8));
        Tap("Lanjutkan simulasi"); limit = Time.realtimeSinceStartup + 5;
        while ((int)SlotField("day") < 3 && Time.realtimeSinceStartup < limit) yield return null;
        Assert.That(SlotField("day"), Is.EqualTo(3));
        string matchId = (string)Slot.GetType().GetProperty("PendingMatchId").GetValue(Slot);
        Assert.That(matchId, Does.Contain("/main/QF-"));
        Assert.That(Slot.GetType().GetProperty("RoundLabel").GetValue(Slot), Is.EqualTo("Perempat final"));
        string opponent = (string)Slot.GetType().GetProperty("Opponent").GetValue(Slot);
        Tap("Main laga"); Assert.That(ScreenName, Is.EqualTo("Playing"));
        Assert.That(type.GetField("careerMatchId", Flags).GetValue(court), Is.EqualTo(matchId));
        Assert.That(Prop("OpponentName"), Is.EqualTo(opponent));
        Assert.That(Prop("EventName").ToString(), Does.Contain("LOCAL"));
        TestContext.WriteLine("4 Jan request; 5 Jan accepted; 7 Jan QF | " + id + " | " + matchId + " | " + opponent);
    }
    object SlotProp(string name) => Slot.GetType().GetProperty(name, Flags).GetValue(Slot);
    object Field(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);
    IEnumerator SimulateTo(int day)
    {
        Tap("Lanjutkan simulasi");
        float limit = Time.realtimeSinceStartup + 5;
        while ((int)SlotField("day") < day && Time.realtimeSinceStartup < limit) yield return null;
        Assert.That(SlotField("day"), Is.EqualTo(day));
    }
    [UnityTest] public IEnumerator LocalCourtWinsQuarterAndLosesSemiWithoutPayingTwice()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        string slotId = (string)SlotField("v2Id");
        Tap("TabKalender"); Tap("Daftar Local Open"); yield return SimulateTo(1);
        Tap("Konfirmasi Local Open");
        var ids = new System.Collections.Generic.HashSet<string>();
        for (int stage = 0; stage < 2; stage++)
        {
            yield return SimulateTo(3 + stage);
            string id = (string)SlotProp("PendingMatchId"), opponent = (string)SlotProp("Opponent");
            Assert.That(id, Does.Contain(stage == 0 ? "/main/QF-" : "/main/SF-")); Assert.That(ids.Add(id));
            Tap("Main laga"); Assert.That(ScreenName, Is.EqualTo("Playing"));
            Assert.That(type.GetField("careerMatchId", Flags).GetValue(court), Is.EqualTo(id));
            Assert.That(Prop("OpponentName"), Is.EqualTo(opponent));
            type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
            // Seed only legal match point; the court owns the deciding point, review and durable result.
            object match = Prop("Match"); Type mt = match.GetType();
            mt.GetField("Games").SetValue(match, stage == 0 ? new[] { 1, 0 } : new[] { 0, 1 });
            mt.GetField("GamePoints").SetValue(match, stage == 0 ? new[] { 15, 0 } : new[] { 0, 15 });
            mt.GetField("Points").SetValue(match, stage == 0 ? new[] { 14, 0 } : new[] { 0, 14 });
            mt.GetField("GameNumber").SetValue(match, 2);
            type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { stage });
            type.GetMethod("RecordCareerResult", Flags).Invoke(court, null);
            Assert.That(((IList)SlotField("history")).Count, Is.EqualTo(stage), "Review still open");
            type.GetMethod("ContinuePoint", Flags).Invoke(court, new object[] { 3f }); yield return null;
            var history = (IList)SlotField("history"); Assert.That(history.Count, Is.EqualTo(stage + 1));
            object receipt = history[stage]; Assert.That(Field(receipt, "id"), Is.EqualTo(id));
            Assert.That(Field(receipt, "opponent"), Is.EqualTo(opponent)); Assert.That(Field(receipt, "winner"), Is.EqualTo(stage));
            Assert.That(Field(receipt, "sp"), Is.EqualTo(stage == 0 ? 8 : 6));
            var modelProperty = type.GetProperty("Presentation", Flags);
            Assert.That(modelProperty, Is.Not.Null, "Match HUD and result need the actual Career identity");
            object presentation = modelProperty.GetValue(court);
            object Model(string key) => presentation.GetType().GetProperty(key).GetValue(presentation);
            Assert.That(Model("Round"), Is.EqualTo(stage == 0 ? "Perempat final" : "Semifinal"));
            Assert.That(Model("Event"), Is.EqualTo("LOCAL OPEN")); Assert.That(Model("Opponent"), Is.EqualTo(opponent));
            Assert.That(Model("TeamA"), Is.EqualTo(SlotProp("Name"))); Assert.That(Model("TeamB"), Is.EqualTo(opponent));
            var lines = type.GetProperty("CommittedResultLine", Flags);
            Assert.That(lines, Is.Not.Null, "Result screen must report only the committed Career receipt");
            string expected = stage == 0 ? "Perempat final · +8 SP" : "Semifinal · +6 SP · 35 poin · 350 hadiah";
            Assert.That(lines.GetValue(court), Is.EqualTo(expected));
            string path = System.IO.Path.Combine(DataDirectory, "careers-v2", slotId + ".json");
            var bytes = System.IO.File.ReadAllBytes(path);
            type.GetMethod("RecordCareerResult", Flags).Invoke(court, null);
            Assert.That(System.IO.File.ReadAllBytes(path), Is.EqualTo(bytes));
            Tap("Ke kalender"); Assert.That(ScreenName, Is.EqualTo("CareerSummary"));
            yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("v2Id"), Is.EqualTo(slotId));
            Assert.That(((IList)SlotField("history")).Count, Is.EqualTo(stage + 1));
            Assert.That(SlotField("skillPoints"), Is.EqualTo(stage == 0 ? 8 : 14));
            Assert.That(SlotProp("Prize"), Is.EqualTo(stage == 0 ? 0 : 350));
            TestContext.WriteLine(id + " | " + opponent + " | " + expected);
        }
        Assert.That(SlotProp("PendingMatchId"), Is.Null.Or.Empty); Assert.That(SlotProp("Titles"), Is.EqualTo(0));
        Assert.That(SlotProp("NationalAccessEditionId"), Is.Null.Or.Empty, "Losing the semifinal earns no licence");
    }
    [UnityTest] public IEnumerator LocalFinalistSeesLicenceOnResultAndAfterReopeningWithoutTitle()
    {
#if UNITY_EDITOR
        if (!Application.isBatchMode) yield return CaptureAt1280x720();
#endif
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        string slot = (string)SlotField("v2Id"), edition = (string)SlotProp("NextEntryId");
        const string licence = "Lisensi kualifikasi nasional";
        Tap("TabKalender"); Tap("Daftar Local Open"); yield return SimulateTo(1); Tap("Konfirmasi Local Open");
        for (int round = 0; round < 3; round++)
        {
            yield return SimulateTo(3 + round); Tap("Main laga");
            type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
            // Only the initial match point is seeded. The court, review and slot writer commit the result.
            int side = round == 2 ? 1 : 0;
            var match = Prop("Match"); var mt = match.GetType();
            mt.GetField("Games").SetValue(match, side == 0 ? new[] { 1, 0 } : new[] { 0, 1 });
            mt.GetField("GamePoints").SetValue(match, side == 0 ? new[] { 15, 0 } : new[] { 0, 15 });
            mt.GetField("Points").SetValue(match, side == 0 ? new[] { 14, 0 } : new[] { 0, 14 });
            mt.GetField("GameNumber").SetValue(match, 2);
            type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { side });
            Assert.That(Prop("CommittedResultLine"), Is.Empty, "Review has not committed an award");
            type.GetMethod("ContinuePoint", Flags).Invoke(court, new object[] { 3f }); yield return null;
            string receipt = (string)Prop("CommittedResultLine");
            if (round == 1) Assert.That(receipt, Does.Contain("Semifinal · +8 SP").And.Contain(licence), "The finalist learns of the licence before playing the final");
            else Assert.That(receipt, Does.Not.Contain(licence), "Award only once on the qualifying result");
            if (round == 2) Assert.That(receipt, Does.Contain("Final · +6 SP · 60 poin · 600 hadiah"));
            Tap("Ke kalender"); yield return Boot(); Tap("Karier"); Tap("Slot 3");
            Assert.That(SlotField("v2Id"), Is.EqualTo(slot));
            if (round > 0) Assert.That(SlotProp("NationalAccessEditionId"), Is.EqualTo(edition));
            TestContext.WriteLine($"{slot} | {edition} | {receipt}");
        }
        Assert.That(SlotProp("Titles"), Is.Zero); Tap("TabPeringkat");
        Assert.That(ScreenName, Is.EqualTo("CareerRanking"));
        Assert.That(Prop("CareerRequirementLabel"), Does.StartWith(licence).And.Contain("Finalis Local Open"));
        IEnumerator SaveFrame(string name)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(EvidenceDirectory, name + ".png"), frame.EncodeToPNG()); }
            finally { UnityEngine.Object.Destroy(frame); }
        }
        string saturday = VisibleTournamentText();
        Assert.That(saturday, Does.Contain(licence).And.Contain("Belum berperingkat").And.Not.Contain("#63"), "Peringkat must render published results, not legacy thresholds");
        yield return SaveFrame("lisensi-finalis");
        Tap("TabAtlet"); Tap("Latihan atlet"); Tap("Latihan atlet"); Assert.That(SlotField("day"), Is.EqualTo(7));
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Tap("TabPeringkat");
        Assert.That(Prop("CareerRankingLabel"), Does.Contain("#2").And.Contain("60 poin").And.Not.Contain("Kota"));
        string file = System.IO.Path.Combine(DataDirectory, "careers-v2", slot + ".json"); byte[] bytes = System.IO.File.ReadAllBytes(file);
        string monday = VisibleTournamentText(); Assert.That(monday, Does.Contain("11 Jan"));
        Assert.That(monday, Does.Contain("#2").And.Contain((string)SlotProp("Name")).And.Contain("60 poin").And.Contain(licence));
        yield return SaveFrame("klasemen-senin");
#if UNITY_EDITOR
        if (!Application.isBatchMode) yield return CaptureAtResolution(640, 320);
#endif
        Tap("Top 10");
        for (int n = 0; Array.IndexOf((string[])Prop("UiActions"), "Halaman berikut") >= 0; n++)
        {
            Assert.That(n, Is.LessThan(8), "Eight athletes must fit in at most eight pages"); Tap("Halaman berikut");
        }
        string lastPage = VisibleTournamentText();
        Assert.That(lastPage, Does.Contain("#8").And.Contain("Sekitar pemain").And.Contain((string)SlotProp("Name")));
        yield return SaveFrame("top-10-halaman-akhir");
        Tap("Rincian poin"); string detail = VisibleTournamentText();
        Assert.That(detail, Does.Contain("9 Jan").And.Contain("Local Open").And.Contain("Finalis").And.Contain("60 poin"));
        yield return SaveFrame("rincian-60-poin");
        Tap("Kembali"); Assert.That(ScreenName, Is.EqualTo("CareerRanking"));
        Assert.That(VisibleTournamentText().Split('\n'), Is.EquivalentTo(lastPage.Split('\n')), "Back restores the same Top 10 page and rows");
        Assert.That(System.IO.File.ReadAllBytes(file), Is.EqualTo(bytes), "Viewing standings and scores must not write the slot");
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        Assert.That(SlotField("v2Id"), Is.Not.EqualTo(slot)); Assert.That(SlotProp("NationalAccessEditionId"), Is.Null.Or.Empty);
        Assert.That(Prop("CareerRequirementLabel"), Does.Contain("Capai final Local Open").And.Not.Contain("Finalis Local Open"));
    }

    [UnityTest] public IEnumerator NationalRegistrationUsesTheChosenEditionAndSurvivesBoot()
    {
#if UNITY_EDITOR
        if (!Application.isBatchMode) yield return CaptureAt1280x720();
#endif
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        string id = (string)SlotField("v2Id"); const string national = "2027-national-1";
        Tap("TabKalender"); Tap("Daftar Local Open"); yield return SimulateTo(1); Tap("Konfirmasi Local Open");
        for (int r = 0; r < 3; r++)
        {
            yield return SimulateTo(3 + r); Tap("Main laga"); type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
            var m = Prop("Match"); var mt = m.GetType(); int side = r == 2 ? 1 : 0;
            mt.GetField("Games").SetValue(m, side == 0 ? new[] { 1, 0 } : new[] { 0, 1 });
            mt.GetField("GamePoints").SetValue(m, side == 0 ? new[] { 15, 0 } : new[] { 0, 15 });
            mt.GetField("Points").SetValue(m, side == 0 ? new[] { 14, 0 } : new[] { 0, 14 });
            mt.GetField("GameNumber").SetValue(m, 2);
            type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { side });
            type.GetMethod("ContinuePoint", Flags).Invoke(court, new object[] { 3f }); yield return null;
            Tap("Ke kalender");
        }
        Assert.That(SlotProp("Titles"), Is.Zero); Assert.That(SlotProp("NationalAccessEditionId"), Is.EqualTo("2027-local-opener"));
        Tap("TabKalender"); Tap("Edisi:" + national);
        string file = System.IO.Path.Combine(DataDirectory, "careers-v2", id + ".json");
        var before = System.IO.File.ReadAllBytes(file);
        using (System.IO.File.Open(file + ".lock", System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None))
        {
            Tap("Daftar National Circuit"); Assert.That(ScreenName, Is.EqualTo("CareerCalendar"));
            Assert.That(VisibleTournamentText(), Does.Contain("penyimpanan tidak dapat diakses"));
            Assert.That(SlotProp("ActiveEntryId"), Is.Null.Or.Empty);
            Assert.That(System.IO.File.ReadAllBytes(file), Is.EqualTo(before));
        }
        Tap("Daftar National Circuit");
        Assert.That(ScreenName, Is.EqualTo("CareerSummary")); Assert.That(SlotField("day"), Is.EqualTo(5));
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("v2Id"), Is.EqualTo(id));
        Assert.That(SlotProp("ActiveEntryId"), Is.EqualTo(national)); Assert.That(SlotProp("PendingMatchId"), Is.Null.Or.Empty);
        Tap("TabKalender"); Tap("Filter status"); Tap("Edisi:" + national);
        var registered = System.IO.File.ReadAllBytes(file);
        Assert.That(VisibleTournamentText(), Does.Contain("National Circuit").And.Contain("Menunggu seleksi").And.Contain("Didaftarkan: 9 Jan").And.Contain("Undian belum tersedia"));
        Assert.That((string[])Prop("UiActions"), Does.Not.Contain("Daftar National Circuit").And.Not.Contain("Main laga"));
        if (!Application.isBatchMode)
        {
            yield return new WaitForEndOfFrame(); var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(EvidenceDirectory, "pendaftaran-nasional.png"), frame.EncodeToPNG()); }
            finally { UnityEngine.Object.Destroy(frame); }
        }
        TestContext.WriteLine(id + " | " + national + " | day=" + SlotField("day") + " | " + VisibleTournamentText());
        Tap("TabRingkasan"); Tap("Lihat pendaftaran");
        Assert.That(VisibleTournamentText(), Does.Contain("Didaftarkan: 9 Jan"));
        Assert.That(System.IO.File.ReadAllBytes(file), Is.EqualTo(registered), "Reviewing a request must not resubmit it");
        Tap("Tarik pendaftaran"); Assert.That(VisibleTournamentText(), Does.Contain("Ditarik"));
        yield return Boot(); Tap("Karier"); Tap("Slot 3");
        Assert.That(SlotProp("ActiveEntryId"), Is.Null.Or.Empty); Assert.That(SlotProp("NationalAccessEditionId"), Is.EqualTo("2027-local-opener"));
    }

    [UnityTest] public IEnumerator NationalStartCanRequestFromBootWithoutAFreeWinOrAutomaticEntry()
    {
        const string edition = "2027-national-1";
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Titik awal"); Tap("Titik awal");
        Assert.That(type.GetMethod("CareerLabel", Flags).Invoke(court, new object[] { "Titik awal" }), Is.EqualTo("Kualifikasi nasional"));
        Tap("Buat Atlet"); string id = (string)SlotField("v2Id");
        Assert.That(SlotProp("NextEntryId"), Is.EqualTo(edition)); Assert.That(SlotProp("ActiveEntryId"), Is.Null.Or.Empty);
        Assert.That(SlotField("start"), Is.EqualTo(2)); Assert.That(SlotField("skillPoints"), Is.EqualTo(0));
        Tap("TabPeringkat"); Assert.That(VisibleTournamentText(), Does.Contain("Jalur awal").And.Contain("Belum berperingkat").And.Not.Contain("Finalis Local Open"));
        Tap("TabKalender"); Tap("Edisi:" + edition); Tap("Daftar National Circuit");
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("v2Id"), Is.EqualTo(id));
        Assert.That(SlotProp("ActiveEntryId"), Is.EqualTo(edition)); Assert.That(SlotField("day"), Is.EqualTo(0));
        Assert.That(SlotProp("PendingMatchId"), Is.Null.Or.Empty); Assert.That(SlotProp("WorldPoints"), Is.EqualTo(0));
        Assert.That(((IList)SlotField("history")).Count, Is.Zero); Assert.That(SlotProp("Prize"), Is.EqualTo(0));
        yield return SimulateTo(5); Assert.That(SlotField("pendingDeadlineId"), Is.EqualTo(edition));
        Tap("Lihat pendaftaran"); Assert.That(VisibleTournamentText(), Does.Contain("Didaftarkan: 4 Jan").And.Contain("Menunggu seleksi"));
    }

    [UnityTest] public IEnumerator NationalSelectionPublishesTheDrawOnlyAfterTheSlotCommit()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        const string national = "2027-national-1"; string id = (string)SlotField("v2Id");
        Tap("TabKalender"); Tap("Daftar Local Open"); yield return SimulateTo(1); Tap("Konfirmasi Local Open");
        for (int r = 0; r < 3; r++)
        {
            yield return SimulateTo(3 + r); Tap("Main laga"); type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
            var m = Prop("Match"); Type mt = m.GetType(); bool win = r < 2;
            mt.GetField("Games").SetValue(m, win ? new[] { 1,0 } : new[] { 0,1 });
            mt.GetField("GamePoints").SetValue(m, win ? new[] { 15,0 } : new[] { 0,15 });
            mt.GetField("Points").SetValue(m, win ? new[] { 14,0 } : new[] { 0,14 }); mt.GetField("GameNumber").SetValue(m, 2);
            type.GetMethod("ScorePoint",Flags).Invoke(court,new object[] { win ? 0 : 1 });
            type.GetMethod("ContinuePoint",Flags).Invoke(court,new object[] { 3f }); yield return null; Tap("Ke kalender");
        }
        Tap("TabKalender"); Tap("Edisi:" + national); Tap("Daftar National Circuit"); Tap("Lihat pendaftaran");
        string file = System.IO.Path.Combine(DataDirectory,"careers-v2",id + ".json"); byte[] requested = System.IO.File.ReadAllBytes(file);
        using (System.IO.File.Open(file + ".lock", System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None))
        {
            Tap("Ikuti seleksi"); Assert.That(VisibleTournamentText(), Does.Contain("Menunggu seleksi").And.Contain("penyimpanan tidak dapat diakses"));
            Assert.That(System.IO.File.ReadAllBytes(file), Is.EqualTo(requested));
        }
        Tap("Ikuti seleksi"); Assert.That(SlotField("day"), Is.EqualTo(5)); Assert.That(SlotField("pendingDeadlineId"), Is.Null.Or.Empty);
        string published = VisibleTournamentText(); Assert.That(published, Does.Contain("Kualifikasi").And.Not.Contain("Undian belum tersedia"));
        var draw = ((IList)SlotField("nationalDraws"))[0]; string locked = JsonUtility.ToJson(draw);
        Tap("Ronde berikut"); Assert.That(VisibleTournamentText(), Does.Contain("16 besar").IgnoreCase);
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(JsonUtility.ToJson(((IList)SlotField("nationalDraws"))[0]), Is.EqualTo(locked));
        Assert.That(SlotProp("PendingMatchId"), Is.Null.Or.Empty, "No match on selection day");
        Assert.That(SlotProp("Prize"), Is.EqualTo(600)); Assert.That(SlotField("skillPoints"), Is.EqualTo(22));
        yield return SimulateTo(7);
        string matchId = (string)SlotProp("PendingMatchId"), opponent = (string)SlotProp("Opponent");
        Assert.That(matchId, Does.StartWith(national + "/")); Assert.That(SlotProp("RoundLabel"), Is.EqualTo("Kualifikasi"));
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Tap("Main laga");
        Assert.That(ScreenName, Is.EqualTo("Playing")); Assert.That(Field(court, "careerMatchId"), Is.EqualTo(matchId));
        Assert.That(Prop("OpponentName"), Is.EqualTo(opponent)); Assert.That(Field(court, "careerEvent"), Is.EqualTo("National Circuit"));
        type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
        var live = Prop("Match"); var matchType = live.GetType();
        matchType.GetField("Games").SetValue(live, new[] { 0, 1 }); matchType.GetField("GamePoints").SetValue(live, new[] { 9, 15 });
        matchType.GetField("Points").SetValue(live, new[] { 11, 14 }); matchType.GetField("GameNumber").SetValue(live, 2);
        type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { 1 });
        type.GetMethod("ContinuePoint", Flags).Invoke(court, new object[] { 3f }); yield return null; Tap("Ke kalender");
        yield return Boot(); Tap("Karier"); Tap("Slot 3");
        var history = (IList)SlotField("history"); Assert.That(history.Count, Is.EqualTo(4));
        var loss = history[3]; Assert.That(Field(loss, "id"), Is.EqualTo(matchId)); Assert.That(Field(loss, "opponent"), Is.EqualTo(opponent));
        Assert.That(Field(loss, "sp"), Is.EqualTo(6)); Assert.That(Field(loss, "rankingPoints"), Is.Zero); Assert.That(Field(loss, "prize"), Is.Zero);
        Assert.That(SlotProp("Prize"), Is.EqualTo(600)); Assert.That(SlotField("skillPoints"), Is.EqualTo(28));
        TestContext.WriteLine("9 Jan: locked draw; 11 Jan: qualifying loss 9:15 11:15, +6 SP, no placement | " + matchId);
    }

    [UnityTest] public IEnumerator PauseSaveExitRetriesSameQuarterAfterLockedSlot()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        Tap("TabKalender"); Tap("Daftar Local Open"); yield return SimulateTo(1); Tap("Konfirmasi Local Open"); yield return SimulateTo(3);
        string id = (string)SlotProp("PendingMatchId"), slotId = (string)SlotField("v2Id"), opponent = (string)SlotProp("Opponent");
        Tap("Main laga"); Tap("Teruskan"); Tap("Teruskan");
        type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { 1 }); type.GetMethod("NextPoint", Flags).Invoke(court, null);
        object live = Prop("Match"); int[] points = (int[])((int[])Field(live, "Points")).Clone(); int server = (int)Field(live, "Server");
        Tap("Pause"); string path = System.IO.Path.Combine(DataDirectory, "careers-v2", slotId + ".json");
        byte[] before = System.IO.File.ReadAllBytes(path);
        using (System.IO.File.Open(path + ".bak", System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read))
        {
            Tap("Simpan & keluar"); Assert.That(ScreenName, Is.EqualTo("Pause")); Assert.That(Prop("Match"), Is.SameAs(live));
            Assert.That(Prop("MenuNotice").ToString(), Does.Contain("belum tersimpan"));
            Assert.That(System.IO.File.ReadAllBytes(path), Is.EqualTo(before));
        }
        Tap("Ulangi simpan & keluar"); Assert.That(ScreenName, Is.EqualTo("CareerSummary"));
        Assert.That(SlotProp("PendingMatchId"), Is.EqualTo(id)); Assert.That(SlotField("matchSnapshot"), Is.Not.Null.And.Not.Empty);
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Tap("Lanjut laga");
        Assert.That(ScreenName, Is.EqualTo("Playing")); Assert.That(type.GetField("careerMatchId", Flags).GetValue(court), Is.EqualTo(id));
        Assert.That(Prop("OpponentName"), Is.EqualTo(opponent)); Assert.That(Field(Prop("Match"), "Points"), Is.EqualTo(points));
        Assert.That(Field(Prop("Match"), "Server"), Is.EqualTo(server)); Assert.That(((IList)SlotField("history")).Count, Is.Zero);
    }
    [UnityTest] public IEnumerator StopDuringDiskCommitLeavesOneDayThenResumesToJan12()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet"); yield return SimulateTo(1); Tap("Lewati pendaftaran");
        string id = (string)SlotField("v2Id"); string slotFile = System.IO.Path.Combine(DataDirectory, "careers-v2", id + ".json");
        string control = System.IO.Path.Combine(DataDirectory, "control"); System.IO.Directory.CreateDirectory(System.IO.Path.Combine(control, "careers-v2"));
        string controlFile = System.IO.Path.Combine(control, "careers-v2", id + ".json");
        System.IO.File.Copy(slotFile, controlFile); System.IO.File.Copy(slotFile + ".bak", controlFile + ".bak");
        var store = type.Assembly.GetType("JustSmash.CareerStore"); var job = type.Assembly.GetType("JustSmash.CareerTimeAdvance");
        Assert.That(job, Is.Not.Null, "Calendar disk commit must not hold the input frame");
        var hook = job.GetField("BeforeCommit", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(hook, Is.Not.Null); var entered = new System.Threading.ManualResetEventSlim(); var release = new System.Threading.ManualResetEventSlim();
        int uiThread = System.Threading.Thread.CurrentThread.ManagedThreadId, writerThread = 0;
        hook.SetValue(null, (Action<int>)(day => { if (day != 5) return; writerThread = System.Threading.Thread.CurrentThread.ManagedThreadId; entered.Set(); if (!release.Wait(4000)) throw new System.IO.IOException("Input did not reach Stop while disk was held"); }));
        try
        {
            Tap("TabKalender"); Tap("Simulasi 7 hari"); float limit = Time.realtimeSinceStartup + 8;
            while (!entered.IsSet && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(entered.IsSet); Assert.That(writerThread, Is.Not.EqualTo(uiThread));
            Assert.That(SlotField("day"), Is.EqualTo(4), "Only 8 January is committed");
            var watch = System.Diagnostics.Stopwatch.StartNew(); Tap("Hentikan");
            Assert.That(Prop("CareerTimeStatus").ToString(), Is.EqualTo("Stopping"));
            string status = (string)type.GetMethod("SeasonalAgenda", Flags).Invoke(court, new[] { Slot });
            Assert.That(status, Does.StartWith("Menghentikan")); watch.Stop();
            Assert.That(watch.Elapsed.TotalMilliseconds, Is.LessThanOrEqualTo(100)); TestContext.WriteLine("Visible stop feedback: " + watch.Elapsed.TotalMilliseconds + " ms");
            release.Set(); limit = Time.realtimeSinceStartup + 5;
            while (Prop("CareerTimeStatus").ToString() != "Stopped" && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(SlotField("day"), Is.EqualTo(5)); yield return new WaitForSecondsRealtime(.55f); Assert.That(SlotField("day"), Is.EqualTo(5));
            yield return SimulateTo(8); Assert.That(Prop("CareerTimeStatus").ToString(), Is.EqualTo("Completed"));
        }
        finally { release.Set(); hook.SetValue(null, null); }
        var rootField = type.Assembly.GetType("JustSmash.LocalGameData").GetField("EditorTestRoot", BindingFlags.NonPublic | BindingFlags.Static);
        try
        {
            rootField.SetValue(null, control); var controlSlot = store.GetMethod("LoadV2").Invoke(null, new object[] { id });
            for (int day = 2; day <= 8; day++) controlSlot = store.GetMethod("AdvanceV2Day").Invoke(null, new[] { (object)id, controlSlot });
        }
        finally { rootField.SetValue(null, DataDirectory); }
        Assert.That(System.IO.File.ReadAllBytes(slotFile), Is.EqualTo(System.IO.File.ReadAllBytes(controlFile)), "Stopped and uninterrupted calendar must commit the same complete slot");
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("day"), Is.EqualTo(8)); yield return new WaitForSecondsRealtime(.4f); Assert.That(SlotField("day"), Is.EqualTo(8));
    }
    [UnityTest] public IEnumerator SeasonRolloverOpensJanuaryQuarterfinalFromTheSameSlot()
    {
        const string edition = "2028-local-opener";
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        string slotId = (string)SlotField("v2Id"); var store = type.Assembly.GetType("JustSmash.CareerStore");
        // Fast-forward the setup through domain days; decline 2027 invitations, never seed an edition, draw or score.
        int beforeWindow = (new DateTime(2027, 12, 19) - new DateTime(2027, 1, 4)).Days;
        while ((int)SlotField("day") < beforeWindow)
        {
            string due = (string)SlotField("pendingDeadlineId");
            if (!string.IsNullOrEmpty(due)) Slot.GetType().GetMethod("Decline", Flags).Invoke(Slot, new object[] { due });
            int previous = (int)SlotField("day");
            Slot.GetType().GetMethod("AdvanceDays", Flags).Invoke(Slot, new object[] { beforeWindow - previous });
            Assert.That((int)SlotField("day"), Is.GreaterThan(previous));
        }
        store.GetMethod("SaveV2").Invoke(null, new object[] { slotId, Slot });
        yield return Boot(); Tap("Karier"); Tap("Slot 3");
        Assert.That(SlotProp("NextAgendaDay"), Is.EqualTo(beforeWindow + 1), "Beranda must have an agenda beyond the last 2027 Local");
        yield return SimulateTo(beforeWindow + 1); Tap("TabKalender"); Tap("Edisi:" + edition);
        Assert.That(VisibleTournamentText(), Does.Contain("Local Open").And.Contain("1 Januari 2028"));
        Tap("Daftar Local Open"); Assert.That(SlotProp("ActiveEntryId"), Is.EqualTo(edition));
        yield return SimulateTo(362); Assert.That(SlotField("pendingDeadlineId"), Is.EqualTo(edition));
        Tap("Konfirmasi Local Open"); yield return SimulateTo(364);
        string matchId = (string)SlotProp("PendingMatchId"), opponent = (string)SlotProp("Opponent");
        Assert.That(matchId, Does.StartWith(edition + "/").And.Contain("/main/QF-"));
        yield return Boot(); Tap("Karier"); Tap("Slot 3"); Assert.That(SlotField("v2Id"), Is.EqualTo(slotId));
        Assert.That(SlotProp("PendingMatchId"), Is.EqualTo(matchId)); Tap("Main laga");
        Assert.That(ScreenName, Is.EqualTo("Playing")); Assert.That(type.GetField("careerMatchId", Flags).GetValue(court), Is.EqualTo(matchId));
        Assert.That(Prop("OpponentName"), Is.EqualTo(opponent));
        // Play the closing point on court, through review and the normal result transaction.
        Tap("Teruskan"); Tap("Teruskan"); type.GetProperty("ReplayMode", Flags).SetValue(court, 2);
        var m = Prop("Match"); var mt = m.GetType(); mt.GetField("Games").SetValue(m, new[] { 0, 1 });
        mt.GetField("GamePoints").SetValue(m, new[] { 8, 15 }); mt.GetField("Points").SetValue(m, new[] { 0, 14 }); mt.GetField("GameNumber").SetValue(m, 2);
        type.GetMethod("ScorePoint", Flags).Invoke(court, new object[] { 1 }); type.GetMethod("ContinuePoint", Flags).Invoke(court, new object[] { 3f }); yield return null;
        Assert.That(Prop("CommittedResultLine"), Is.EqualTo("Perempat final · +6 SP · 18 poin · 180 hadiah"));
        Tap("Ke kalender"); yield return Boot(); Tap("Karier"); Tap("Slot 3");
        var history = (IList)SlotField("history"); Assert.That(history.Count, Is.EqualTo(1));
        Assert.That(Field(history[0], "id"), Is.EqualTo(matchId)); Assert.That(Field(history[0], "eventInstanceId"), Is.EqualTo(edition));
        Assert.That(SlotProp("Prize"), Is.EqualTo(180)); Assert.That(SlotProp("Titles"), Is.Zero);
        TestContext.WriteLine($"{slotId} | 20 Dec request | 1 Jan deadline | 3 Jan QF | {opponent} | {matchId}");
    }

    [UnityTest] public IEnumerator NewAndReopenedSeasonalSlotStartsAtItsOwnHub()
    {
        yield return Boot(); Tap("Karier"); Tap("Tambah slot"); Tap("Buat Atlet");
        Assert.That(ScreenName, Is.EqualTo("CareerSummary"), "Creation must land on Beranda, not the tournament list");
        string id = (string)SlotField("v2Id"); Assert.That(id, Is.Not.Null.And.Not.Empty);
        Assert.That(SlotField("day"), Is.EqualTo(0));
        Tap("TabKalender"); Assert.That(ScreenName, Is.EqualTo("CareerCalendar"));
        yield return Boot(); Tap("Karier"); Tap("Slot 3");
        Assert.That(ScreenName, Is.EqualTo("CareerSummary"));
        Assert.That(SlotField("v2Id"), Is.EqualTo(id)); Assert.That(SlotField("day"), Is.EqualTo(0));
    }
}
