using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ArenaAtmosphereTests : PreferenceFixture
{
    [UnityTest]
    public IEnumerator TrainingShowsOnlyFarTribuneAndExhibitionRestoresSidelines()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot");
        var type = System.Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true);
        var court = Object.FindFirstObjectByType(type);
        var audience = GameObject.Find("TribuneAudience");
        type.GetMethod("EnterTraining").Invoke(court, null);
        yield return null;
        var training = audience.GetComponentsInChildren<MeshRenderer>();
        Assert.That(training.Length, Is.GreaterThan(0));
        Assert.That(training.All(r => r.bounds.min.z > 10f), Is.True,
            "Training should only show the far stand");
        Assert.That(GameObject.Find("Umpire"), Is.Null);
        Assert.That(GameObject.Find("SidelineBrand"), Is.Null);
        Assert.That(GameObject.Find("KitBag"), Is.Null);

        var back = type.GetMethod("HandleBack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        back.Invoke(court, null);
        yield return null;
        Assert.That(GameObject.Find("Umpire"), Is.Null, "Pausing training must not restore match props");
        back.Invoke(court, null);

        type.GetMethod("BeginExhibition").Invoke(court, null);
        yield return null;
        var match = audience.GetComponentsInChildren<MeshRenderer>();
        Assert.That(match.Any(r => r.bounds.min.x > 4.7f && r.bounds.min.z < 10f), Is.True);
        Assert.That(match.Any(r => r.bounds.max.x < -4.7f && r.bounds.min.z < 10f), Is.True);
        Assert.That(GameObject.Find("Umpire"), Is.Not.Null);
        Assert.That(GameObject.Find("SidelineBrand"), Is.Not.Null);
        Assert.That(GameObject.Find("KitBag").GetComponent<Collider>(), Is.Null);
    }

    [UnityTest]
    public IEnumerator IndoorFinishKeepsDecorationOutsidePlayWithoutExtraLights()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot");
        yield return null; // ArenaPart removes primitive colliders at frame end.
        var objects = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        var lining = objects.Where(t => t.name == "HallWallLining").ToArray();
        Assert.That(lining.Length, Is.EqualTo(3));
        foreach (var part in lining)
        {
            Assert.That(part.GetComponent<Collider>(), Is.Null);
            Assert.That(Mathf.Abs(part.position.x) > 9 || part.position.z > 15, Is.True,
                "Wall finish must stay outside court/runoff");
            Assert.That(part.GetComponent<Renderer>().enabled, Is.True);
        }
        Assert.That(objects.Count(t => t.name == "CeilingLampHousing"), Is.EqualTo(10));
        var lamps = objects.Where(t => t.name == "CeilingLamp").ToArray();
        Assert.That(lamps.Length, Is.EqualTo(10));
        foreach (var lamp in lamps)
        {
            Assert.That(lamp.GetComponent<Collider>(), Is.Null);
            var material = lamp.GetComponent<Renderer>().sharedMaterial;
            Assert.That(material.name, Is.EqualTo("Ceiling diffuser"));
            Assert.That(material.shader.name, Is.EqualTo("Sprites/Default").Or.EqualTo("UI/Default"));
            Assert.That(material.color.maxColorComponent, Is.LessThanOrEqualTo(.8f));
        }
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Assert.That(lights.Length, Is.EqualTo(1));
        Assert.That(lights[0].type, Is.EqualTo(LightType.Directional));
        Assert.That(GameObject.Find("Court").transform.localScale, Is.EqualTo(new Vector3(8, .1f, 16)));
        Assert.That(GameObject.Find("NetTape"), Is.Not.Null);
        Assert.That(GameObject.Find("NetMesh"), Is.Not.Null);
        Assert.That(GameObject.Find("Umpire"), Is.Not.Null);
        Assert.That(GameObject.Find("ServiceJudge"), Is.Not.Null);
        var audience = GameObject.Find("TribuneAudience");
        Assert.That(audience, Is.Not.Null);
        var sections = audience.GetComponentsInChildren<MeshRenderer>();
        Assert.That(sections.Length, Is.EqualTo(6));
        Assert.That(sections.Select(section => section.sharedMaterial).Distinct().Count(), Is.EqualTo(1));
        Assert.That(audience.GetComponentsInChildren<Animator>(), Is.Empty);
        Assert.That(audience.GetComponentsInChildren<Collider>(), Is.Empty);
        Assert.That(audience.GetComponentsInChildren<AudioSource>(), Is.Empty);
        foreach (var section in sections)
        {
            Assert.That(section.enabled, Is.True);
            Assert.That(section.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            var mesh = section.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.InRange(100, 210));
            Assert.That(mesh.subMeshCount, Is.EqualTo(1));
            Assert.That(Mathf.Abs(section.bounds.center.x) - section.bounds.extents.x > 4.7f ||
                section.bounds.min.z > 10f, Is.True, "Audience geometry must clear the court and officials");
        }
    }
}
