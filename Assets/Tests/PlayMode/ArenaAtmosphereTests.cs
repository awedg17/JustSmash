using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ArenaAtmosphereTests : PreferenceFixture
{
    void SaveCourtFrame(string label)
    {
        // Camera-only frame: geometry evidence, not a Game View HUD or Android capture.
        var cam = Camera.main;
        var old = cam.targetTexture; var active = RenderTexture.active;
        var target = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, Mathf.Max(1, QualitySettings.antiAliasing));
        var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = target; cam.Render(); RenderTexture.active = target;
            frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); frame.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(EvidenceDirectory, label + ".png"), frame.EncodeToPNG());
        }
        finally { cam.targetTexture = old; RenderTexture.active = active; RenderTexture.ReleaseTemporary(target); Object.Destroy(frame); }
    }

    [UnityTest]
    public IEnumerator OnlyOppositeStandWithTwoDecorativeCourtsAtBothMatchEnds()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot");
        var type = System.Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true);
        var court = Object.FindFirstObjectByType(type);
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        void Call(string n, params object[] args) => type.GetMethod(n, flags).Invoke(court, args);
        var audience = GameObject.Find("TribuneAudience");
        void AssertVenue(int end, bool props)
        {
            var visible = audience.GetComponentsInChildren<MeshRenderer>();
            Assert.That(visible, Is.Not.Empty, "An empty hall is not an opposite stand");
            Assert.That(visible.All(v => end > 0 ? v.bounds.min.z > 10 : v.bounds.max.z < -10), Is.True, "Audience at sideline or behind gameplay camera");
            Assert.That(Camera.main.transform.position.z * end, Is.LessThan(-3));
            var courts = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "DecorativeCourt").OrderBy(t => t.position.x).ToArray();
            Assert.That(courts.Length, Is.EqualTo(2));
            for (int i = 0; i < 2; i++)
            {
                var t = courts[i]; Assert.That(t.position, Is.EqualTo(new Vector3(i == 0 ? -10.5f : 10.5f, 0, 0)));
                Assert.That(t.Find("Markings").GetComponent<MeshFilter>().sharedMesh.triangles.Length, Is.GreaterThanOrEqualTo(12 * 6));
                Assert.That(t.Find("Net").GetComponent<Renderer>(), Is.Not.Null);
                Assert.That(t.GetComponentsInChildren<Collider>(true), Is.Empty); Assert.That(t.GetComponentsInChildren<Animator>(true), Is.Empty);
                Vector3 far = Camera.main.WorldToViewportPoint(t.position + Vector3.forward * (end * 6));
                Assert.That(far.z, Is.Positive); Assert.That(far.x, Is.InRange(0f, 1f));
            }
            Assert.That(GameObject.Find("Umpire") != null, Is.EqualTo(props));
            Assert.That(GameObject.Find("KitBag") != null, Is.EqualTo(props));
            Assert.That(GameObject.Find("SidelineBrand") != null, Is.EqualTo(props));
            Assert.That(GameObject.Find("ArenaBarrier"), Is.Null);
        }
        Call("EnterTraining"); yield return null; SaveCourtFrame("training");
        Call("HandleBack"); yield return null;
        Assert.That(GameObject.Find("Umpire"), Is.Null, "Training pause must not enable match props");
        Call("HandleBack");
        // Collect before/after views even on the red baseline before asserting the new geometry.
        foreach (bool doubles in new[] { false, true })
        {
            Call("ConfigureDiscipline", doubles); Call("BeginExhibition"); Call("AdvanceFlow"); Call("AdvanceFlow"); yield return null;
            SaveCourtFrame(doubles ? "doubles-positive" : "singles-positive");
            var match = type.GetProperty("Match").GetValue(court); match.GetType().GetField("EndsSwapped").SetValue(match, true);
            Call("NextPoint"); yield return null; SaveCourtFrame(doubles ? "doubles-negative" : "singles-negative");
            if (doubles) AssertVenue(-1, true);
            Call("EnterTraining"); yield return null; // Leave the active match before selecting another discipline.
        }
        AssertVenue(1, false);
        foreach (bool doubles in new[] { false, true })
        {
            Call("ConfigureDiscipline", doubles); Call("BeginExhibition"); yield return null; AssertVenue(1, true);
            var match = type.GetProperty("Match").GetValue(court); match.GetType().GetField("EndsSwapped").SetValue(match, true);
            Call("NextPoint"); yield return null; AssertVenue(-1, true);
            Call("HandleBack"); yield return null; AssertVenue(-1, true); Call("HandleBack");
            Call("EnterTraining"); yield return null;
        }
    }

    [UnityTest]
    public IEnumerator IndoorFinishKeepsDecorationOutsidePlayWithoutExtraLights()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot");
        yield return null; // ArenaPart removes primitive colliders at frame end.
        var objects = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        var lining = objects.Where(t => t.name == "HallWallLining").ToArray();
        Assert.That(lining.Length, Is.EqualTo(4));
        foreach (var part in lining)
        {
            Assert.That(part.GetComponent<Collider>(), Is.Null);
            Assert.That(Mathf.Abs(part.position.x) > 16 || Mathf.Abs(part.position.z) > 18, Is.True,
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
        Assert.That(sections.Length, Is.EqualTo(1), "One active combined bay, never one renderer per spectator");
        var allBays = audience.GetComponentsInChildren<MeshFilter>(true);
        Assert.That(allBays.Length, Is.EqualTo(2));
        Assert.That(allBays.Sum(b => b.sharedMesh.triangles.Length / 3), Is.LessThanOrEqualTo(3000));
        Assert.That(sections.Select(section => section.sharedMaterial).Distinct().Count(), Is.EqualTo(1));
        Assert.That(audience.GetComponentsInChildren<Animator>(), Is.Empty);
        Assert.That(audience.GetComponentsInChildren<Collider>(), Is.Empty);
        Assert.That(audience.GetComponentsInChildren<AudioSource>(), Is.Empty);
        foreach (var section in sections)
        {
            Assert.That(section.enabled, Is.True);
            Assert.That(section.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            var mesh = section.GetComponent<MeshFilter>().sharedMesh;
            int heads = (mesh.vertexCount - 3 * 4) / 12; // one fascia quad per row; 4 shoulder + 8 head vertices per spectator.
            Assert.That(heads, Is.InRange(40, 60));
            Assert.That(mesh.subMeshCount, Is.EqualTo(1));
            Assert.That(Mathf.Abs(section.bounds.center.x) - section.bounds.extents.x > 4.7f ||
                section.bounds.min.z > 10f, Is.True, "Audience geometry must clear the court and officials");
        }
    }
}
