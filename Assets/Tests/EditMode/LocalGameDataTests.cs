using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class LocalGameDataTests
{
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
            Assert.That(initial.Length, Is.EqualTo(38));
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
            type.GetMethod(register ? "Register" : "Train").Invoke(c, register ? new object[] { 0 } : null);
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
            var opener = rows.Single(row => Kind(row) == "Local Open");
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
