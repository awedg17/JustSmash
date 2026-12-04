using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class AthleteVisualTests : PreferenceFixture
{
    [UnityTest] public IEnumerator SidePartChangesOneHeadWithoutChangingBandOrReach()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot"); yield return null;
        var court = (Behaviour)UnityEngine.Object.FindFirstObjectByType(Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true));
        court.enabled = false;
        var vt = Type.GetType("JustSmash.AthleteVisual, Assembly-CSharp", true);
        var at = Type.GetType("JustSmash.AvatarAppearance, Assembly-CSharp", true);
        var player = GameObject.Find("Player").transform; var rival = GameObject.Find("Opponent").transform;
        var visual = player.Find("AthleteVisual"); var other = rival.Find("AthleteVisual");
        var driver = visual.GetComponent(vt); var apply = vt.GetMethod("ApplyAppearance");
        const string path = "Root/Hips/Spine/Spine1/Neck/Head";
        var head = visual.Find(path); var boundPart = head.Find("CourtSidePart");
        Assert.That(boundPart, Is.Not.Null, "Mesh belah samping harus terikat, bukan fallback");
        var part = boundPart.GetComponent<MeshRenderer>();
        var old = visual.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name.Contains("haircut"));
        var otherPart = other.Find(path + "/CourtSidePart").GetComponent<MeshRenderer>();
        var mesh = Resources.Load<Mesh>("CourtSidePart"); Assert.That(mesh, Is.Not.Null);
        Assert.That(part.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh)); Assert.That(part.enabled, Is.False);
        Assert.That(otherPart.enabled, Is.True); // Away default uses the fitted cut, independently of slot choices.
        var look = JsonUtility.FromJson("{\"faceId\":2,\"hairStyleId\":1}", at); // Legacy tone and accessory, no new mesh key.
        apply.Invoke(driver, new[] { look });
        Assert.That(part.enabled, Is.False); Assert.That(old.enabled, Is.True);
        Assert.That(head.Find("Headband").gameObject.activeSelf, Is.True);
        var bed = (Transform)vt.GetProperty("StringBed").GetValue(driver); var atRest = bed.localToWorldMatrix;
        var hit = player.TransformPoint(new Vector3(.4f, 2.1f, .35f)); var miss = player.TransformPoint(new Vector3(2f, 2.1f, .35f));
        string Reach(Vector3 p) => (string)vt.GetMethod("ReachFailure").Invoke(driver, new object[] { p, "Smash" });
        string missBefore = Reach(miss); Assert.That(missBefore, Is.Not.Empty);
        at.GetField("hairMeshId").SetValue(look, 1); at.GetField("hairStyleId").SetValue(look, 0);
        apply.Invoke(driver, new[] { JsonUtility.FromJson(JsonUtility.ToJson(look), at) });
        Assert.That(part.enabled, Is.True); Assert.That(old.enabled, Is.False); Assert.That(missBefore, Is.EqualTo(Reach(miss)));
        Assert.That(head.Find("Headband").gameObject.activeSelf, Is.False); Assert.That(bed.localToWorldMatrix, Is.EqualTo(atRest));
        Assert.That(Reach(hit), Is.Empty); vt.GetMethod("Present").Invoke(driver, new object[] { "Smash", 0f, hit, Vector3.zero, 0f, 0f });
        Assert.That(Vector3.Distance(bed.position, hit), Is.LessThan(.05f));
        Vector3 corner = mesh.bounds.max; Vector3 after = part.transform.TransformPoint(corner);
        Assert.That(Vector3.Distance(head.InverseTransformPoint(after), corner), Is.LessThan(.0001f));
        apply.Invoke(driver, new object[] { null }); Assert.That(part.enabled, Is.False); Assert.That(otherPart.enabled, Is.True);
    }

    [UnityTest] public IEnumerator SmashRollKeepsVisibleForefootOutOfFloor()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot"); yield return null;
        var court = (Behaviour)UnityEngine.Object.FindFirstObjectByType(Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true));
        court.enabled = false;
        var vt = Type.GetType("JustSmash.AthleteVisual, Assembly-CSharp", true);
        var baked = new Mesh();
        try
        {
            foreach (string name in new[] { "Player", "Opponent" })
            foreach (bool back in new[] { false, true })
            {
                var root = GameObject.Find(name).transform; var model = root.Find("AthleteVisual");
                var skin = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name.Contains("shoe"));
                var driver = model.GetComponent(vt); var hit = root.TransformPoint(new Vector3(back ? -.4f : .4f, 2.1f, .35f));
                void Pose(float t) => vt.GetMethod("Present").Invoke(driver, new object[] { "Smash", t, hit, Vector3.zero, 0f, 0f });
                float Sole()
                {
                    skin.BakeMesh(baked);
                    return baked.vertices.Select(p => root.InverseTransformPoint(skin.transform.TransformPoint(p)))
                        .Where(p => back ? p.x < 0 : p.x > 0).Min(p => p.y);
                }
                for (int i = 0; i < 24; ++i) Pose(1f);
                Pose(0); float sole = Sole();
                foreach (float t in new[] { .08f, .14f, .18f, .265f, .37f, .65f })
                {
                    Pose(t);
                    Assert.That(Sole(), Is.GreaterThanOrEqualTo(sole - .0005f), name + " tip sinks at " + t);
                }
            }
        }
        finally { UnityEngine.Object.Destroy(baked); }
    }

    [UnityTest] public IEnumerator OverheadRecoveryPivotsOnForefootAndSeparatesStrokes()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot"); yield return null;
        var courtType = Type.GetType("JustSmash.CourtPrototype, Assembly-CSharp", true);
        var court = (Behaviour)UnityEngine.Object.FindFirstObjectByType(courtType);
        courtType.GetMethod("ConfigureDiscipline").Invoke(court, new object[] { true });
        court.enabled = false;
        foreach (var actor in new[] { "Player", "Opponent", "Partner", "OpponentPartner" })
        foreach (float yaw in new[] { 0f, 180f })
        foreach (bool back in new[] { false, true })
        {
            var root = GameObject.Find(actor).transform;
            Vector3 position = new Vector3(0, 0, yaw == 0 ? -4 : 4);
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            root.SetPositionAndRotation(position, rotation);
            var model = root.Find("AthleteVisual"); var driver = model.GetComponent(Type.GetType("JustSmash.AthleteVisual, Assembly-CSharp", true));
            var type = driver.GetType(); var present = type.GetMethod("Present");
            string trail = back ? "Left" : "Right", support = back ? "Right" : "Left";
            Transform Foot(string s) => model.Find("Root/Hips/" + s + "UpLeg/" + s + "Leg/" + s + "Foot");
            var shoe = Foot(trail); var toe = shoe.Find(trail + "ToeBase"); var other = Foot(support);
            var wrist = model.Find("Root/Hips/Spine/Spine1/LeftShoulder/LeftArm/LeftForeArm/LeftHand");
            var bed = (Transform)type.GetProperty("StringBed").GetValue(driver);
            var hit = root.TransformPoint(new Vector3(back ? -.4f : .4f, 2.1f, .35f));
            void Pose(string shot, float t) => present.Invoke(driver, new object[] { shot, t, hit, Vector3.zero, 0f, 0f });
            for (int i = 0; i < 24; ++i) Pose("Clear", 1f);
            Vector3 toeAtRest = toe.position, footAtRest = shoe.position, planted = other.position;
            Quaternion neutral = shoe.rotation;
            var lift = new float[3]; var freeHand = new Vector3[3];
            var strokes = new[] { "Clear", "Drop", "Smash" };
            for (int i = 0; i < strokes.Length; ++i)
            {
                var shot = strokes[i]; Pose(shot, 0);
                Assert.That(Vector3.Distance(bed.position, hit), Is.LessThan(.05f), actor + " immediate " + shot);
                Assert.That(Quaternion.Angle(shoe.rotation, neutral), Is.LessThan(.05f), "No anticipatory heel jerk on impact");
                Pose(shot, .18f);
                lift[i] = shoe.position.y - footAtRest.y; freeHand[i] = wrist.position;
                Assert.That(Vector3.Distance(toe.position, toeAtRest), Is.LessThan(.004f), "Ball of shoe slides during pivot");
                Assert.That(Vector3.Distance(other.position, planted), Is.LessThan(.004f), "Support shoe moved");
                var captured = type.GetMethod("CaptureFeet").Invoke(driver, null);
                var knee = shoe.parent.position; var shoeRotation = shoe.rotation;
                Pose("Lift", .31f);
                type.GetMethod("RestorePose").Invoke(driver, new object[] { shot, .18f, hit, Vector3.zero, 0f, 0f, captured });
                Assert.That(Vector3.Distance(wrist.position, freeHand[i]), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(shoe.parent.position, knee), Is.LessThan(.001f));
                Assert.That(Quaternion.Angle(shoe.rotation, shoeRotation), Is.LessThan(.05f));
                Assert.That(type.GetMethod("TakeFootContacts").Invoke(driver, null), Is.EqualTo(0));
                Pose(shot, .65f);
                Assert.That(Vector3.Distance(toe.position, toeAtRest), Is.LessThan(.004f));
                Assert.That(Quaternion.Angle(shoe.rotation, neutral), Is.LessThan(.05f));
            }
            if (back) Assert.That(lift[0], Is.GreaterThan(.014f), "Backhand turns on the other forefoot");
            else
            {
                Assert.That(lift[2] - lift[1], Is.GreaterThan(.025f), "Smash transfers more load than a compact drop");
                Assert.That(lift[0], Is.InRange(lift[1] + .006f, lift[2] - .006f));
                Assert.That(Vector3.Distance(freeHand[2], freeHand[0]), Is.GreaterThan(.04f), "Counterweight cannot be the same wrist gesture");
            }
            Assert.That(root.position, Is.EqualTo(position));
            Assert.That(Quaternion.Angle(root.rotation, rotation), Is.LessThan(.05f));
        }
    }

    [UnityTest] public IEnumerator BothAthletesUseSkinnedVisualWithoutReplacingGameplayRig()
    {
        LogAssert.Expect(LogType.Log, "[boot] config v1; scene=Boot");
        yield return SceneManager.LoadSceneAsync("Boot"); yield return null;
        var camera = Camera.main;
        var target = new RenderTexture(960,540,24); var previous = RenderTexture.active;
        try
        {
            camera.targetTexture=target; camera.Render(); RenderTexture.active=target;
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,960,540),0,0); image.Apply();
            System.IO.File.WriteAllBytes(EvidenceDirectory + "/D045-integrated-court.png",image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
        }
        finally { camera.targetTexture=null; RenderTexture.active=previous; target.Release(); UnityEngine.Object.Destroy(target); }
        foreach (string name in new[]{"Player","Opponent"})
        {
            var athlete = GameObject.Find(name).transform;
            Assert.That(athlete.Find("Hips/Spine/Chest/ShoulderRight/ElbowRight/Racket"), Is.Not.Null, "Gameplay contact rig lost");
            var skins = athlete.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.That(skins.Length, Is.GreaterThan(0), name + " NPC visual missing");
            foreach(var skin in skins)
            {
                Assert.That(skin.sharedMesh, Is.Not.Null);
                Assert.That(skin.bones.All(b => b != null), Is.True, "Missing skin bone");
                Assert.That(skin.bounds.size.y, Is.LessThan(3), "Exploded skin bounds");
            }
        }
    }
}
