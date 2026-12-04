using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JustSmash
{
    public sealed partial class CourtPrototype
    {
        readonly List<Material> arenaMaterials = new List<Material>();
        readonly List<Mesh> arenaMeshes = new List<Mesh>();
        Mesh[] seatedMeshes;
        Material[][] peopleMaterials;
        TextMesh arenaScore;
        Transform umpireArm, umpireElbow;
        Quaternion umpireArmRest, umpireElbowRest;
        float officialSignalUntil;
        string arenaScoreKey;
        SinglesMatch arenaMatch;

        Texture2D courtTexture, contactShadowTexture;
        Material contactShadowMaterial;
        void AddContactShadow(Transform parent)
        {
            if (contactShadowMaterial == null)
            {
                contactShadowTexture = new Texture2D(32, 32, TextureFormat.RGBA32, true) { name = "Soft contact shadow", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[32 * 32];
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float radius = new Vector2(x / 31f * 2 - 1, y / 31f * 2 - 1).sqrMagnitude;
                    float fade = Mathf.Clamp01(1 - radius);
                    pixels[y * 32 + x] = new Color(0, 0, 0, .45f * fade * fade);
                }
                contactShadowTexture.SetPixels(pixels); contactShadowTexture.Apply();
                contactShadowMaterial = new Material(SpriteShader) { mainTexture = contactShadowTexture }; arenaMaterials.Add(contactShadowMaterial);
            }
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad); shadow.name = "ContactShadow";
            shadow.transform.SetParent(parent, false); shadow.transform.localPosition = new Vector3(0, .004f, 0);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0); shadow.transform.localScale = new Vector3(.85f, .65f, 1);
            var renderer = shadow.GetComponent<Renderer>(); renderer.sharedMaterial = contactShadowMaterial; renderer.shadowCastingMode = ShadowCastingMode.Off;
            Destroy(shadow.GetComponent<Collider>());
        }
        Material CourtSurface()
        {
            courtTexture = new Texture2D(64, 64, TextureFormat.RGB24, true) { name = "Court matte grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float value = .95f + .04f * Mathf.PerlinNoise(x * .5f, y * .5f);
                pixels[y * 64 + x] = new Color(value, value, value);
            }
            courtTexture.SetPixels(pixels); courtTexture.Apply();
            var material = ArenaMaterial(new Color(.12f, .43f, .27f));
            material.mainTexture = courtTexture; material.mainTextureScale = new Vector2(80, 160); return material;
        }
        Material ArenaMaterial(Color color)
        {
            var material = Mat(color); material.enableInstancing = true;
            arenaMaterials.Add(material); return material;
        }
        Transform ArenaPart(string name, Vector3 position, Vector3 size, Material material, Transform parent = null)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name;
            item.transform.SetParent(parent, false); item.transform.localPosition = position; item.transform.localScale = size;
            var renderer = item.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Destroy(item.GetComponent<Collider>()); return item.transform;
        }
        TextMesh ArenaText(string name, string text, Vector3 position, float size, Color color, Transform parent = null)
        {
            var item = new GameObject(name); item.transform.SetParent(parent, false); item.transform.localPosition = position;
            var label = item.AddComponent<TextMesh>(); label.text = text; label.fontSize = 64; label.characterSize = size;
            label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = color;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var material = new Material(Resources.Load<Shader>("ArenaText")) { mainTexture = label.font.material.mainTexture };
            arenaMaterials.Add(material); label.GetComponent<MeshRenderer>().sharedMaterial = material; return label;
        }
        static void PointBone(Transform bone, Transform child, Vector3 direction)
        {
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;
        }
        static void PoseSeatedOfficial(Transform model)
        {
            var hips = model.Find("Root/Hips"); hips.position = model.TransformPoint(new Vector3(0, .53f, 0));
            foreach (string side in new[] { "Left", "Right" })
            {
                float sign = side == "Left" ? -1 : 1;
                var thigh = hips.Find(side + "UpLeg"); var knee = thigh.Find(side + "Leg"); var foot = knee.Find(side + "Foot");
                PointBone(thigh, knee, model.forward + model.right * sign * .15f);
                PointBone(knee, foot, -model.up + model.forward * .10f);
                var arm = hips.Find("Spine/Spine1/" + side + "Shoulder/" + side + "Arm");
                var elbow = arm.Find(side + "ForeArm"); var hand = elbow.Find(side + "Hand");
                PointBone(arm, elbow, -model.up + model.forward * .28f);
                PointBone(elbow, hand, (hips.position + model.forward * .23f + model.right * sign * .13f) - elbow.position);
            }
        }
        void BakeSeatedOfficial()
        {
            var model = Instantiate(Resources.Load<GameObject>("AthleteNPC")); model.name = "OfficialBakeSource";
            var animator = model.GetComponent<Animator>(); if (animator != null) animator.enabled = false;
            PoseSeatedOfficial(model.transform);
            var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            seatedMeshes = new Mesh[skins.Length]; peopleMaterials = new Material[skins.Length][];
            for (int i = 0; i < skins.Length; i++)
            {
                var mesh = new Mesh { name = "Arena seated " + skins[i].name }; skins[i].BakeMesh(mesh);
                var vertices = mesh.vertices; Matrix4x4 matrix = model.transform.worldToLocalMatrix * skins[i].transform.localToWorldMatrix;
                for (int j = 0; j < vertices.Length; j++) vertices[j] = matrix.MultiplyPoint3x4(vertices[j]);
                mesh.vertices = vertices; mesh.RecalculateNormals(); mesh.RecalculateBounds();
                seatedMeshes[i] = mesh; arenaMeshes.Add(mesh); peopleMaterials[i] = skins[i].sharedMaterials;
                for (int j = 0; j < peopleMaterials[i].Length; j++)
                {
                    var material = new Material(peopleMaterials[i][j]); material.shader = LitShader;
                    material.SetFloat("_Flat", skins[i].name.Contains("tshirt") ? 1 : 0);
                    peopleMaterials[i][j] = material; arenaMaterials.Add(material);
                }
            }
            model.SetActive(false); Destroy(model);
        }
        Transform SeatedPerson(string name, Vector3 position, float yaw, Transform parent = null)
        {
            var person = new GameObject(name).transform; person.SetParent(parent, false);
            person.localPosition = position; person.localRotation = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < seatedMeshes.Length; i++)
            {
                var part = new GameObject("Body"); part.transform.SetParent(person, false);
                part.AddComponent<MeshFilter>().sharedMesh = seatedMeshes[i];
                var renderer = part.AddComponent<MeshRenderer>(); renderer.sharedMaterials = peopleMaterials[i]; renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (seatedMeshes[i].name.Contains("tshirt"))
                {
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_Color", new Color(.10f, .16f, .22f));
                    renderer.SetPropertyBlock(block);
                }
            }
            return person;
        }
        Transform RiggedPerson(string name, Vector3 position, float yaw, Transform parent = null)
        {
            var person = Instantiate(Resources.Load<GameObject>("AthleteNPC"), parent).transform; person.name = name;
            person.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var animator = person.GetComponent<Animator>(); if (animator != null) animator.enabled = false;
            PoseSeatedOfficial(person);
            var skins = person.GetComponentsInChildren<SkinnedMeshRenderer>();
            for (int i = 0; i < skins.Length; i++)
            {
                skins[i].sharedMaterials = peopleMaterials[i]; skins[i].updateWhenOffscreen = true;
                if (!skins[i].name.Contains("tshirt")) continue;
                var block = new MaterialPropertyBlock();
                block.SetColor("_Color", new Color(.10f, .16f, .22f)); skins[i].SetPropertyBlock(block);
            }
            return person;
        }
        const float NetDepth = .76f, NetTapeHeight = .075f;
        static float NetTop(float x)
        {
            float t = Mathf.Clamp(x / BootDiagnostics.Current.doublesHalfWidth, -1, 1);
            return BootDiagnostics.Current.netHeight - .026f * (1 - t * t);
        }
        void BuildNet(Color white)
        {
            const int columns = 64;
            float width = BootDiagnostics.Current.doublesHalfWidth;
            var vertices = new List<Vector3>(); var indices = new List<int>();
            void Strip(Vector3 a, Vector3 b, Vector3 offset)
            {
                int i = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(b + offset); vertices.Add(a + offset);
                vertices.Add(a); vertices.Add(b); vertices.Add(b + offset); vertices.Add(a + offset);
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i + 6, i + 5, i + 4, i + 7, i + 6, i + 4 });
            }
            void Finish(string name, Color color)
            {
                var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); arenaMeshes.Add(mesh);
                var item = new GameObject(name); item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.AddComponent<MeshRenderer>(); renderer.sharedMaterial = ArenaMaterial(color); renderer.shadowCastingMode = ShadowCastingMode.Off;
                vertices.Clear(); indices.Clear();
            }
            for (int i = 0; i < columns; i++)
            {
                float a = Mathf.Lerp(-width, width, i / (float)columns), b = Mathf.Lerp(-width, width, (i + 1f) / columns);
                Strip(new Vector3(a, NetTop(a), 0), new Vector3(b, NetTop(b), 0), Vector3.down * NetTapeHeight);
            }
            Finish("NetTape", white);
            // ponytail: coarse render lattice keeps two draw calls; use authored mesh texture if distant aliasing persists.
            const float cord = .005f;
            for (int i = 0; i <= columns; i++)
            {
                float x = Mathf.Lerp(-width, width, i / (float)columns);
                float a = Mathf.Clamp(x - cord * .5f, -width, width), b = Mathf.Clamp(x + cord * .5f, -width, width);
                Strip(new Vector3(a, NetTop(a) - NetTapeHeight, 0), new Vector3(b, NetTop(b) - NetTapeHeight, 0), Vector3.down * (NetDepth - NetTapeHeight));
            }
            for (int row = 1; row <= 8; row++) for (int i = 0; i < columns; i++)
            {
                float a = Mathf.Lerp(-width, width, i / (float)columns), b = Mathf.Lerp(-width, width, (i + 1f) / columns);
                float depth = Mathf.Lerp(NetTapeHeight, NetDepth, row / 8f);
                Strip(new Vector3(a, NetTop(a) - depth, 0), new Vector3(b, NetTop(b) - depth, 0), Vector3.up * cord);
            }
            Finish("NetMesh", new Color(.12f, .15f, .16f));
            float height = BootDiagnostics.Current.netHeight;
            foreach (float x in new[] { -width, width }) Shape("NetPost", PrimitiveType.Cylinder, new Vector3(x, height * .5f, 0), new Vector3(.05f, height * .5f, .05f), white);
        }
        // At the real match camera the 3.2 x 1.2 seed gave only 19 px for both rows.
        const float BoardWidth = 4.6f, BoardHeight = 3.05f;
        Transform matchFixtures, arenaUmpire, scoreBoard;
        readonly GameObject[] endBays = new GameObject[2];
        int activeArenaEnd;

        void SetArenaEnd(int end)
        {
            if (activeArenaEnd == end || scoreBoard == null) return;
            activeArenaEnd = end;
            endBays[0].SetActive(end < 0); endBays[1].SetActive(end > 0);
            scoreBoard.SetPositionAndRotation(new Vector3(0, 3.62f, end * 14.9f), Quaternion.Euler(0, end < 0 ? 180 : 0, 0));
        }
        void BuildAudience()
        {
            var material = new Material(SpriteShader) { name = "Tribune silhouettes" };
            arenaMaterials.Add(material);
            var audience = new GameObject("TribuneAudience").transform;
            foreach (int end in new[] { -1, 1 })
            {
                var bay = new GameObject(end < 0 ? "SouthStand" : "NorthStand");
                endBays[end < 0 ? 0 : 1] = bay; bay.transform.SetParent(audience, false);
                BuildAudienceSection(bay.transform, material, new Vector3(0, 0, end * 13), Vector3.right * end, Vector3.forward * end);
                bay.SetActive(end > 0);
            }
        }
        void BuildAudienceSection(Transform parent, Material material, Vector3 position, Vector3 across, Vector3 rear)
        {
            const int seatsPerRow = 18;
            const float spacing = .57f;
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            var muted = new Color32(107, 123, 147, 255);
            var cool = new Color32(83, 111, 131, 255);
            var warm = new Color32(134, 123, 128, 255);
            var fascia = new Color32(39, 56, 72, 255);
            var section = new GameObject("TribuneSection");
            section.transform.SetParent(parent, false);
            section.transform.localPosition = position;

            for (int row = 2; row >= 0; row--)
            {
                Vector3 ledge = rear * (row * .82f) + Vector3.up * (.53f + row * .44f);
                float halfWidth = seatsPerRow * spacing / 2 + .14f;
                Vector3 band = ledge - rear * .15f;
                Quad(band, halfWidth, halfWidth, -.47f, .02f, fascia);
                for (int seat = 0; seat < seatsPerRow; seat++)
                {
                    int pattern = seat + row * 3 + (position.x < 0 ? 2 : 0) + (position.z < 0 ? 1 : 0);
                    if (pattern % 7 == 3) continue;
                    float x = (seat - (seatsPerRow - 1) * .5f + row * .22f) * spacing;
                    float height = (pattern % 3 - 1) * .035f;
                    var tint = pattern % 4 == 0 ? warm : pattern % 2 == 0 ? muted : cool;
                    Vector3 person = ledge + across * x;
                    Quad(person, .12f, .17f, 0, .30f + height, tint);
                    int head = vertices.Count;
                    Vector3 center = person + Vector3.up * (.40f + height);
                    for (int corner = 0; corner < 8; corner++)
                    {
                        float angle = corner * (Mathf.PI / 4f);
                        AddVertex(center + across * (Mathf.Cos(angle) * .093f) + Vector3.up * (Mathf.Sin(angle) * .105f), tint);
                    }
                    for (int corner = 1; corner < 7; corner++) Triangle(head, head + corner, head + corner + 1);
                }
            }
            var mesh = new Mesh { name = "Tribune section silhouettes" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.uv = new Vector2[vertices.Count];
            arenaMeshes.Add(mesh);
            section.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = section.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            void Quad(Vector3 origin, float baseWidth, float topWidth, float bottom, float top, Color32 tint)
            {
                int start = vertices.Count;
                AddVertex(origin - across * baseWidth + Vector3.up * bottom, tint);
                AddVertex(origin + across * baseWidth + Vector3.up * bottom, tint);
                AddVertex(origin + across * topWidth + Vector3.up * top, tint);
                AddVertex(origin - across * topWidth + Vector3.up * top, tint);
                Triangle(start, start + 1, start + 2);
                Triangle(start, start + 2, start + 3);
            }
            void AddVertex(Vector3 point, Color32 tint)
            {
                vertices.Add(point);
                colors.Add(tint);
            }
            void Triangle(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
        }
        void BuildSideCourts()
        {
            var surface = ArenaMaterial(new Color(.115f, .245f, .205f));
            var paint = ArenaMaterial(new Color(.53f, .60f, .55f));
            var netMaterial = new Material(SpriteShader) { name = "Practice court net" }; arenaMaterials.Add(netMaterial);
            float w = BootDiagnostics.Current.doublesHalfWidth, s = BootDiagnostics.Current.singlesHalfWidth, l = BootDiagnostics.Current.halfLength;
            var vertices = new List<Vector3>(); var colors = new List<Color32>(); var indices = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 tint)
            {
                int i = vertices.Count; vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int n = 0; n < 4; n++) colors.Add(tint);
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            void Stripe(float x0, float z0, float x1, float z1) => Quad(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0), Color.white);
            Mesh Finish(string name)
            {
                var m = new Mesh { name = name }; m.SetVertices(vertices); m.SetColors(colors); m.SetTriangles(indices, 0); m.RecalculateNormals();
                m.uv = new Vector2[vertices.Count]; arenaMeshes.Add(m); vertices.Clear(); colors.Clear(); indices.Clear(); return m;
            }
            float h = CourtLineWidth * .5f;
            foreach (float x in new[] { -w, -s, s, w }) Stripe(x - h, -l, x + h, l);
            foreach (float z in new[] { -l, -DoublesServiceLine, -ShortServiceLine, ShortServiceLine, DoublesServiceLine, l }) Stripe(-w, z - h, w, z + h);
            Stripe(-h, -l, h, -ShortServiceLine); Stripe(-h, ShortServiceLine, h, l);
            var markings = Finish("Practice court paint");
            void Web(float x0, float y0, float x1, float y1, Color32 tint) => Quad(new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y0, 0), tint);
            float top = BootDiagnostics.Current.netHeight; Color32 cord = new Color32(63, 76, 78, 255), tape = new Color32(161, 173, 167, 255);
            for (int n = 0; n <= 28; n++) { float x = Mathf.Lerp(-w, w, n / 28f); Web(x - .006f, top - NetDepth, x + .006f, top, cord); }
            for (int n = 0; n <= 5; n++) { float y = top - NetDepth * (n / 5f); Web(-w, y, w, y + .012f, cord); }
            Web(-w, top - .045f, w, top, tape);
            foreach (float x in new[] { -w, w }) Web(x - .025f, 0, x + .025f, top, tape);
            var net = Finish("Practice court net and posts");
            void Layer(Transform parent, string name, float y, Mesh mesh, Material mat)
            {
                var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = Vector3.up * y;
                obj.AddComponent<MeshFilter>().sharedMesh = mesh; var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            }
            foreach (int side in new[] { -1, 1 })
            {
                var root = new GameObject("DecorativeCourt").transform; root.position = Vector3.right * (side * 10.5f);
                ArenaPart("Mat", new Vector3(0, -.032f, 0), new Vector3(8, .064f, 16), surface, root);
                Layer(root, "Markings", .003f, markings, paint); Layer(root, "Net", 0, net, netMaterial);
            }
        }
        void BuildArena()
        {
            var ink = ArenaMaterial(new Color(.045f, .075f, .09f));
            var steel = ArenaMaterial(new Color(.28f, .34f, .36f));
            var seats = ArenaMaterial(new Color(.12f, .24f, .26f));
            var teal = ArenaMaterial(new Color(.12f, .27f, .33f));
            // CelCourt ignores ambient/intensity: finish the hall without flooding gameplay.
            GameObject.Find("HallFloor").GetComponent<Renderer>().sharedMaterial.color = new Color(.11f, .17f, .24f);
            GameObject.Find("HallBackWall").GetComponent<Renderer>().sharedMaterial.color = new Color(.15f, .21f, .28f);
            var lining = ArenaMaterial(new Color(.07f, .11f, .17f));
            foreach (int end in new[] { -1, 1 })
            {
                ArenaPart("HallWallLining", new Vector3(0, .72f, end * 18.62f), new Vector3(33.6f, 1.44f, .12f), lining);
                ArenaPart("HallLiningCap", new Vector3(0, 1.46f, end * 18.56f), new Vector3(33.6f, .04f, .20f), steel);
            }
            // ponytail: unlit diffusers imply fixtures; keep the single existing key light.
            var paper = new Material(SpriteShader) { name = "Ceiling diffuser", color = new Color(.70f, .76f, .78f) };
            arenaMaterials.Add(paper);
            BuildAudience(); BuildSideCourts();
            BakeSeatedOfficial();
            matchFixtures = new GameObject("MatchFixtures").transform;
            foreach (int side in new[] { -1, 1 })
            {
                var plaque = ArenaPart("ClubSign", new Vector3(side * 5.3f, .32f, side * 3.5f), new Vector3(.10f, .58f, 1.8f), ink, matchFixtures);
                var sign = ArenaText("SidelineBrand", "JUST SMASH", plaque.position - Vector3.right * (side * .065f), .032f, Color.white, matchFixtures);
                sign.transform.rotation = Quaternion.Euler(0, side < 0 ? -90 : 90, 0);
                ArenaPart("HallWallLining", new Vector3(side * 16.78f, .72f, 0), new Vector3(.12f, 1.44f, 37.2f), lining);
                ArenaPart("HallLiningCap", new Vector3(side * 16.74f, 1.46f, 0), new Vector3(.20f, .04f, 37.2f), steel);
                for (int i = 0; i < 5; i++)
                {
                    ArenaPart("CeilingLampHousing", new Vector3(side * 4.5f, 7.08f, -8 + i * 4), new Vector3(.46f, .12f, 1.6f), ink);
                    ArenaPart("CeilingLamp", new Vector3(side * 4.5f, 7, -8 + i * 4), new Vector3(.30f, .08f, 1.4f), paper);
                }
            }
            var chair = new GameObject("UmpireChair").transform; chair.SetParent(matchFixtures, false); chair.position = new Vector3(-4.05f, 0, 0);
            ArenaPart("ChairSeat", new Vector3(0, 1.75f, 0), new Vector3(.7f, .12f, .65f), teal, chair);
            foreach (float x in new[] { -.28f, .28f }) foreach (float z in new[] { -.25f, .25f })
                ArenaPart("ChairLeg", new Vector3(x, .88f, z), new Vector3(.07f, 1.76f, .07f), steel, chair);
            for (int i = 0; i < 5; i++) ArenaPart("ChairStep", new Vector3(-.32f, .22f + i * .3f, 0), new Vector3(.08f, .05f, .6f), steel, chair);
            ArenaPart("ChairBack", new Vector3(-.32f, 2.02f, 0), new Vector3(.08f, .5f, .65f), teal, chair);
            var umpire = RiggedPerson("Umpire", new Vector3(-4.05f, 1.4f, 0), 90);
            arenaUmpire = umpire;
            umpire.SetParent(matchFixtures, true);
            umpireArm = umpire.Find("Root/Hips/Spine/Spine1/RightShoulder/RightArm");
            umpireElbow = umpireArm.Find("RightForeArm");
            umpireArmRest = umpireArm.localRotation; umpireElbowRest = umpireElbow.localRotation;
            ArenaPart("JudgeSeat", new Vector3(4, .37f, -.25f), new Vector3(.65f, .12f, .65f), teal, matchFixtures);
            SeatedPerson("ServiceJudge", new Vector3(4, 0, -.25f), -90, matchFixtures);
            scoreBoard = ArenaPart("ArenaScoreboard", Vector3.zero, new Vector3(BoardWidth, BoardHeight, .14f), ink);
            arenaScore = ArenaText("ArenaScoreText", "", new Vector3(0, 0, -.59f), .065f, Color.white, scoreBoard);
            arenaScore.transform.localScale = new Vector3(1 / BoardWidth, 1 / BoardHeight, 1 / .14f);
            SetArenaEnd(1);
            ArenaPart("VenueStripe", new Vector3(0, 1.92f, 18.64f), new Vector3(13, .07f, .03f), teal);
            ArenaText("VenueName", "GELANGGANG JUST SMASH", new Vector3(-8.6f, 3.2f, 18.60f), .075f, new Color(.49f, .59f, .59f));
            foreach (int side in new[] { -1, 1 })
            {
                var bench = ArenaPart("PlayerBench", new Vector3(side * 4.1f, .38f, -6.7f), new Vector3(.5f, .12f, 1.6f), seats, matchFixtures);
                ArenaPart("KitBag", bench.position + new Vector3(0, .18f, .3f), new Vector3(.36f, .28f, .55f), ink, matchFixtures);
            }
        }
        void UpdateArena()
        {
            if (arenaScore == null) return;
            bool trainingVenue = screen == GameScreen.Training ||
                (MatchState == "Training" && (screen == GameScreen.Pause || screen == GameScreen.Settings ||
                    screen == GameScreen.Credits || screen == GameScreen.Confirm));
            bool matchVenue = !trainingVenue;
            if (Match == null && !replaying) SetArenaEnd(1);
            if (matchFixtures.gameObject.activeSelf != matchVenue) matchFixtures.gameObject.SetActive(matchVenue);
            var display = Presentation;
            string key = Match != null ? display.Board : trainingVenue ? "LATIHAN" :
                screen == GameScreen.Setup ? display.Discipline : "JUST SMASH";
            if (arenaMatch != Match) { arenaMatch = Match; arenaScoreKey = null; officialSignalUntil = 0; }
            if (key != arenaScoreKey)
            {
                if (arenaScoreKey != null && Match != null) officialSignalUntil = Time.time + (Match.Winner >= 0 ? 5 : 1.5f);
                arenaScoreKey = key;
                arenaScore.text = key;
                arenaScore.characterSize = .065f;
                var size = arenaScore.GetComponent<Renderer>().bounds.size;
                if (size.x > 0 && size.y > 0) arenaScore.characterSize *= Mathf.Min(BoardWidth * .91f / size.x, BoardHeight * .92f / size.y);
            }
            if (Time.timeScale == 0 || replaying) return;
            float cheer = Mathf.Clamp01((officialSignalUntil - Time.time) * 2);
            umpireArm.localRotation = umpireArmRest; umpireElbow.localRotation = umpireElbowRest;
            if (cheer > 0)
            {
                var official = arenaUmpire;
                PointBone(umpireArm, umpireElbow, official.forward + official.right * .35f);
                PointBone(umpireElbow, umpireElbow.Find("RightHand"), official.forward + official.up * .15f);
                umpireArm.localRotation = Quaternion.Slerp(umpireArmRest, umpireArm.localRotation, cheer);
                umpireElbow.localRotation = Quaternion.Slerp(umpireElbowRest, umpireElbow.localRotation, cheer);
            }
        }
        void ReleaseArena()
        {
            Destroy(courtTexture); Destroy(contactShadowTexture);
            foreach (var mesh in arenaMeshes) Destroy(mesh);
            foreach (var material in arenaMaterials) Destroy(material);
        }
    }
}
