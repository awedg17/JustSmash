using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class CareerWorldTests
{
    const string Slot = "d1928b6486f0409fac2c6c613b03f233", Player = Slot + ":athlete:0";
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    static Type Model => Type.GetType("JustSmash.CareerWorld, Assembly-CSharp");
    static object New(bool preseason)
    {
        Assert.That(Model, Is.Not.Null, "CareerWorld must exist in the runtime assembly");
        var create = Model.GetMethod("Create", BindingFlags.NonPublic | BindingFlags.Static);
        return create.Invoke(null, new object[] { Slot, Player, preseason });
    }
    static object Call(object w, string method, params object[] args) => Model.GetMethod(method, Hidden).Invoke(w, args);
    static string[] Home(object w) => ((IEnumerable<string>)Model.GetProperty("DomesticNpcIds", Hidden).GetValue(w)).ToArray();
    static object[] Placements(object w, int day) => ((IEnumerable)Call(w, "PreseasonPlacements", day)).Cast<object>().ToArray();

    [Test] public void OpeningDomesticTableComesFromDatedNpcKnockoutsAndSurvivesJson()
    {
        var w = New(true); Call(w, "Validate", Slot, Player);
        var ids = Home(w); var rows = Placements(w, 0);
        object Field(object row, string key) => row.GetType().GetField(key).GetValue(row);
        Assert.That(rows.Length, Is.GreaterThan(47));
        Assert.That(rows.All(p => ids.Contains((string)Field(p,"athleteId")) && (string)Field(p,"athleteId") != Player), Is.True);
        Assert.That(rows.All(p => (int)Field(p,"resultDay") < 0 && (int)Field(p,"resultDay") > -364), Is.True);
        Assert.That(rows.All(p => ((string)Field(p,"eventInstanceId")).StartsWith("preseason-", StringComparison.Ordinal)), Is.True);
        Assert.That(rows.GroupBy(p => (Field(p,"athleteId"), Field(p,"eventInstanceId"))).All(g => g.Count() == 1), Is.True);
        Assert.That(rows.Where(p => (int)Field(p,"points") > 0).Select(p => (string)Field(p,"athleteId")).Distinct().Count(id => (bool)Call(w,"HasNationalLicence",id)), Is.GreaterThanOrEqualTo(16));
        Assert.That(rows.Any(p => (int)Field(p,"points") == 500), Is.True, "A finished pre-season national final, not rank by array position");
        Assert.That(Placements(w, 364), Is.Empty);
        var json = JsonUtility.ToJson(w); var restored = JsonUtility.FromJson(json, Model); Call(restored, "Validate", Slot, Player);
        Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(json)); Assert.That(JsonUtility.ToJson(New(true)), Is.EqualTo(json));
    }

    [Test] public void MigrationHasHomeRosterButNoRetrospectivePoints()
    {
        var w = New(false);
        Call(w, "Validate", Slot, Player);
        var ids = Home(w);
        Assert.That(ids.Distinct().Count(), Is.EqualTo(47));
        Assert.That(ids, Does.Not.Contain(Player));
        var known = new Dictionary<string, string> { {"bima", "Bima Santosa"}, {"tavi", "Tavi Daren"}, {"daru", "Daru Naven"},
            {"arga", "Arga Wijaya"}, {"mika", "Mika Danta"}, {"lino", "Lino Toran"}, {"raka", "Raka Pradana"} };
        foreach (var pair in known) { Assert.That(ids, Does.Contain(pair.Key)); Assert.That(Call(w, "NameOf", pair.Key), Is.EqualTo(pair.Value)); }
        Assert.That(Placements(w, 0), Is.Empty);
        Assert.That(Call(w, "HasNationalLicence", Player), Is.False);
    }
}
