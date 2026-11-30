using System;
using NUnit.Framework;
using UnityEngine;

public class ContactResponseTests
{
    [TestCase(1)] [TestCase(-1)]
    public void R2_G02_ContactOffsetMirrorsEndsWithoutRandomError(int end)
    {
        var type = Type.GetType("JustSmash.ContactResponseProfile, Assembly-CSharp");
        Assert.That(type, Is.Not.Null, "Contact response missing");
        Vector3 Offset(float x, float height, float vx, int skill) => (Vector3)type.GetMethod("Offset").Invoke(null,
            new object[] { new Vector3(x * end, height, 0), new Vector3(vx * end, 0, 0), true, end, (float)skill });
        Assert.That(Offset(0, 2.1f, 0, 1), Is.EqualTo(Vector3.zero));
        // 0.4 m lateral displacement, incoming speed 4 m/s: closest time +/-0.1 s.
        var early = Offset(.4f, 2.1f, -4, 70); var late = Offset(.4f, 2.1f, 4, 70);
        Assert.That(early.x * end, Is.EqualTo(.125f).Within(.0001f));
        Assert.That(early.z * end, Is.EqualTo(.175f).Within(.0001f));
        Assert.That(late, Is.EqualTo(-early));
        Assert.That(Offset(.4f, 2.1f, -4, 100).x, Is.EqualTo(.85f * early.x).Within(.0001f));
        Assert.That(Offset(.9f, 1.75f, 0, 70).x * end, Is.GreaterThan(0));
        Assert.That(Offset(-.9f, 1.75f, 0, 70).x * end, Is.LessThan(0));
    }
}
