using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Loads the pegasus and jar models that tools/export.py and tools/export_jar.py make (their formats are described there).</summary>
    internal static class Model
    {
        internal class Clip { public string Name; public float Seconds; public bool Loop; public int Frames; public float[] Data; }

        internal const float Scale = 1.45f;        // how much bigger than the original model it is in the game
        internal const float WalkSpeed = 0.701f;   // the walk's own speed, before Scale (export.py prints it)

        internal static string[] Bones;
        internal static int[] Parents;
        static Matrix4x4[] bind;
        internal static readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        static Mesh mesh, jarGlass, jarLid;
        static Material eyes, glass, lid;
        static Texture2D wingTexture;
        static Vector3[] bodyPoints; static int[] bodyBones;   // each point of its body, and the bone it follows most
        static System.Lazy<CoatMap> map;   // worked out once, off the main thread


        internal static byte[] Resource(string name)
        {
            using (var s = typeof(Model).Assembly.GetManifestResourceStream("Pegasus." + name))
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        internal static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
        internal static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        internal static void Load()
        {
            using (var r = new BinaryReader(new MemoryStream(Resource("pegasus.bytes"))))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "PEG1") throw new InvalidDataException("not a pegasus file");
                int n = r.ReadInt32();
                Bones = new string[n]; Parents = new int[n]; bind = new Matrix4x4[n];
                for (int i = 0; i < n; i++)
                {
                    Bones[i] = Text(r); Parents[i] = r.ReadInt32();
                    var m = new Matrix4x4();
                    for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) m[y, x] = r.ReadSingle();
                    bind[i] = m;
                }
                var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var weights = new List<BoneWeight>();
                int parts = r.ReadInt32();
                var tris = new int[parts][];
                for (int p = 0; p < parts; p++)
                {
                    string part = Text(r);
                    int first = verts.Count, count = r.ReadInt32();
                    for (int i = 0; i < count; i++)
                    {
                        verts.Add(V3(r)); normals.Add(V3(r)); uvs.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
                        var b = r.ReadBytes(4);
                        weights.Add(new BoneWeight
                        {
                            boneIndex0 = b[0], boneIndex1 = b[1], boneIndex2 = b[2], boneIndex3 = b[3],
                            weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle(),
                        });
                    }
                    tris[p] = new int[r.ReadInt32()];
                    for (int i = 0; i < tris[p].Length; i++) tris[p][i] = r.ReadInt32() + first;
                    if (part == "body") MapFrom(verts, uvs, weights, first, tris[p]);
                }
                if (map == null) throw new InvalidDataException("the pegasus has no body");
                mesh = new Mesh { name = "Pegasus", subMeshCount = parts, hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uvs);
                for (int p = 0; p < parts; p++) mesh.SetTriangles(tris[p], p);
                mesh.boneWeights = weights.ToArray(); mesh.bindposes = bind;
                mesh.RecalculateTangents(); mesh.RecalculateBounds();

                for (int c = r.ReadInt32(); c > 0; c--)
                {
                    var clip = new Clip { Name = Text(r), Seconds = r.ReadSingle(), Loop = r.ReadByte() != 0, Frames = r.ReadInt32() };
                    clip.Data = new float[clip.Frames * n * 8];
                    for (int i = 0; i < clip.Data.Length; i++) clip.Data[i] = r.ReadSingle();
                    Clips[clip.Name] = clip;
                }
            }
            using (var r = new BinaryReader(new MemoryStream(Resource("jar.bytes"))))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MSH1") throw new InvalidDataException("not a jar file");
                for (int p = r.ReadInt32(), i = 0; i < p; i++)
                {
                    Text(r); for (int k = 0; k < 4; k++) r.ReadSingle();
                    int count = r.ReadInt32();
                    var v = new Vector3[count]; var nn = new Vector3[count];
                    for (int k = 0; k < count; k++) { v[k] = V3(r); nn[k] = V3(r); }
                    var t = new int[r.ReadInt32()];
                    for (int k = 0; k < t.Length; k++) t[k] = r.ReadInt32();
                    var m = new Mesh { name = "PegasusJar" + i, vertices = v, normals = nn, triangles = t, hideFlags = HideFlags.HideAndDontSave };
                    m.RecalculateBounds();
                    if (i == 0) jarGlass = m; else jarLid = m;
                }
            }
        }

        /// <summary>Copies what the coat painter needs, because it can't use Unity's types on another thread.</summary>
        static void MapFrom(List<Vector3> verts, List<Vector2> uvs, List<BoneWeight> weights, int first, int[] tris)
        {
            int n = verts.Count - first;
            var pos = new float[n * 3]; var uv = new float[n * 2]; var bones = new int[n * 4]; var share = new float[n * 4];
            for (int i = 0; i < n; i++)
            {
                var v = verts[first + i]; var u = uvs[first + i]; var w = weights[first + i];
                pos[i * 3] = v.x; pos[i * 3 + 1] = v.y; pos[i * 3 + 2] = v.z; uv[i * 2] = u.x; uv[i * 2 + 1] = u.y;
                bones[i * 4] = w.boneIndex0; bones[i * 4 + 1] = w.boneIndex1; bones[i * 4 + 2] = w.boneIndex2; bones[i * 4 + 3] = w.boneIndex3;
                share[i * 4] = w.weight0; share[i * 4 + 1] = w.weight1; share[i * 4 + 2] = w.weight2; share[i * 4 + 3] = w.weight3;
            }
            bodyPoints = new Vector3[n]; bodyBones = new int[n];
            for (int i = 0; i < n; i++)
            {
                bodyPoints[i] = verts[first + i];
                int best = 0;
                for (int k = 1; k < 4; k++) if (share[i * 4 + k] > share[i * 4 + best]) best = k;
                bodyBones[i] = bones[i * 4 + best];
            }
            var own = new int[tris.Length];
            for (int i = 0; i < own.Length; i++) own[i] = tris[i] - first;
            var names = Bones;
            map = new System.Lazy<CoatMap>(() => new CoatMap(pos, uv, bones, share, own, names));
        }

        internal static Material Lit(string name, Color c, float smooth, Texture tex = null)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = name, hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            if (tex != null) m.SetTexture("_BaseColorMap", tex);
            return m;
        }

        /// <summary>Made once the game's shaders are loaded. Kept between lobbies.</summary>
        static void Materials()
        {
            if (eyes != null) return;
            wingTexture = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = "PegasusWings", hideFlags = HideFlags.HideAndDontSave };
            ImageConversion.LoadImage(wingTexture, Resource("wings.jpg"));
            eyes = Lit("PegasusEyes", new Color(0.03f, 0.02f, 0.02f), 0.85f);
            lid = Lit("PegasusJarLid", new Color(0.02f, 0.30f, 0.06f), 0.6f);
            glass = Lit("PegasusJarGlass", new Color(0.75f, 0.95f, 0.9f, 0.16f), 0.92f);
            glass.SetFloat("_SurfaceType", 1f); glass.SetFloat("_BlendMode", 0f); glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(glass);
            glass.renderQueue = 3000;
        }

        /// <summary>One coat's materials, shared by every model that's wearing it. The texture is painted on another thread,
        /// and until it's ready the body is one plain colour.</summary>
        internal class Look
        {
            internal readonly int Number;
            internal Material[] Materials;
            internal Texture2D Texture;
            internal int Users; internal float Left;
            Task<byte[]> job;
            internal bool Ready => job == null;

            internal Look(int number)
            {
                Number = number;
                Model.Materials();
                var coat = new Coat(number);
                coat.Plain(out var r, out var g, out var b); coat.Wings(out var wr, out var wg, out var wb);
                Materials = new[]
                {
                    Lit("PegasusBody", new Color((float)r, (float)g, (float)b), 0.06f),
                    Lit("PegasusWings", new Color((float)wr, (float)wg, (float)wb), 0.03f, wingTexture),
                    eyes,
                };
                job = Task.Run(() => coat.Paint(map.Value));
            }

            /// <summary>Puts the texture on once it's been painted. Only on the main thread.</summary>
            internal void Finish()
            {
                if (job == null || !job.IsCompleted) return;
                var done = job; job = null;
                if (done.IsFaulted) { Plugin.Log.LogError($"Pegasus coat {Number} couldn't be painted: {done.Exception.GetBaseException()}"); return; }
                if (Materials == null) return; // nothing is using it any more
                Texture = new Texture2D(CoatMap.Size, CoatMap.Size, TextureFormat.RGB24, true) { name = "PegasusCoat" + Number, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                Texture.SetPixelData(done.Result, 0);
                Texture.Apply(true, true);
                Materials[0].SetTexture("_BaseColorMap", Texture);
                Materials[0].SetColor("_BaseColor", Color.white);
            }

            internal void Destroy()
            {
                Object.Destroy(Materials[0]); Object.Destroy(Materials[1]);
                if (Texture != null) Object.Destroy(Texture);
                Materials = null; Texture = null;
            }
        }

        internal static readonly Dictionary<int, Look> Looks = new Dictionary<int, Look>();
        internal const int SpareLooks = 6; // how many coats nothing is wearing are kept, so opening a jar doesn't paint its pegasus again

        /// <summary>Swaps one coat for another. 0 is none.</summary>
        internal static Look Wear(Look old, int number)
        {
            Look next = null;
            if (number != 0)
            {
                if (!Looks.TryGetValue(number, out next)) Looks[number] = next = new Look(number);
                next.Users++;
            }
            if (old != null && --old.Users <= 0)
            {
                old.Left = Time.realtimeSinceStartup;
                Look oldest = null; int spare = 0;
                foreach (var l in Looks.Values)
                    if (l.Users <= 0) { spare++; if (oldest == null || l.Left < oldest.Left) oldest = l; }
                if (spare > SpareLooks) { Looks.Remove(oldest.Number); oldest.Destroy(); }
            }
            return next;
        }

        /// <summary>Adds an animated pegasus under this object. Its coat can be set now, or later if it isn't known yet (0).</summary>
        internal static PegAnim Build(Transform parent, float scale, int layer, int coat)
        {
            Materials();
            var root = new GameObject("PegasusModel") { layer = layer };
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var bones = new Transform[Bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(Bones[i]).transform;
                bones[i].SetParent(Parents[i] < 0 ? root.transform : bones[Parents[i]], false);
            }
            var skin = new GameObject("Skin") { layer = layer };
            skin.transform.SetParent(root.transform, false);
            var r = skin.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = bones; r.rootBone = root.transform;
            r.localBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(7f, 6f, 5f)); // big enough for the wings in any pose
            r.quality = SkinQuality.Bone4;
            var a = root.AddComponent<PegAnim>();
            a.Bones = bones; a.Skin = r;
            a.SetCoat(coat);
            a.Play("idle", 1f, 0f);
            return a;
        }

        /// <summary>The bone that something hanging here should follow: the nearest part of its body that isn't a leg, so that it
        /// doesn't swing. The place is from its resting pose, before Scale.</summary>
        internal static int BoneNear(Vector3 at)
        {
            int best = 0; float near = float.MaxValue;
            for (int i = 0; i < bodyPoints.Length; i++)
            {
                string bone = Bones[bodyBones[i]];
                if (bone.StartsWith("b:Bone.") && int.TryParse(bone.Substring(7), out int n) && n >= 19) continue; // the legs
                float d = (bodyPoints[i] - at).sqrMagnitude;
                if (d < near) { near = d; best = bodyBones[i]; }
            }
            return best;
        }

        /// <summary>Hangs something from this bone, at this place in its resting pose (before Scale).</summary>
        internal static void Hang(Transform thing, Transform[] bones, int bone, Vector3 at, Quaternion turn)
        {
            var m = bind[bone];
            thing.SetParent(bones[bone], false);
            thing.localPosition = m.MultiplyPoint3x4(at);
            thing.localRotation = m.rotation * turn;
            thing.localScale = m.lossyScale;
        }

        /// <summary>The jar's mesh and materials, as one object under this one, this tall.</summary>
        internal static MeshRenderer BuildJar(Transform parent, float height, int layer)
        {
            MeshRenderer Part(string name, Mesh m)
            {
                var g = new GameObject(name) { layer = layer };
                g.transform.SetParent(parent, false); g.transform.localScale = Vector3.one * height;
                g.AddComponent<MeshFilter>().sharedMesh = m;
                return g.AddComponent<MeshRenderer>();
            }
            Part("Lid", jarLid);
            return Part("Glass", jarGlass);
        }

        /// <summary>Puts the real materials on a jar (they can't be made before the game has loaded its shaders).</summary>
        internal static void PaintJar(Transform jar)
        {
            Materials();
            foreach (var r in jar.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Glass") r.sharedMaterial = glass; else if (r.name == "Lid") r.sharedMaterial = lid;
        }
    }

    /// <summary>Plays the clips on one pegasus, fading from each to the next.</summary>
    internal class PegAnim : MonoBehaviour
    {
        internal Transform[] Bones;
        internal SkinnedMeshRenderer Skin;
        internal string Current => now?.Name;
        internal Model.Look Look { get; private set; }

        /// <summary>Wears this coat. Nothing happens if it already is. It can't be seen until it has one.</summary>
        internal void SetCoat(int number)
        {
            if (Look != null && Look.Number == number) return;
            Look = Model.Wear(Look, number);
            if (Look != null) Skin.sharedMaterials = Look.Materials;
            Skin.forceRenderingOff = Look == null;
        }

        internal float Phase => t;
        /// <summary>Starts the clip it's playing again, if it has finished.</summary>
        internal void Again() { if (now != null && !now.Loop && t >= 1f) t = 0f; }
        readonly List<GameObject> bags = new List<GameObject>();
        internal IReadOnlyList<GameObject> Bags => bags;

        /// <summary>Shows this many saddlebags.</summary>
        internal void SetBags(int count)
        {
            count = Mathf.Clamp(count, 0, Cargo.MostBags);
            while (bags.Count > count) { Destroy(bags[bags.Count - 1]); bags.RemoveAt(bags.Count - 1); }
            while (bags.Count < count)
            {
                var place = Cargo.BagPlaces[bags.Count / 2];
                float side = bags.Count % 2 == 0 ? 1f : -1f;
                var bag = new GameObject("Saddlebag") { layer = gameObject.layer };
                var at = new Vector3(place.Out * side, place.Up, place.Forward) / Model.Scale;
                var turn = Quaternion.AngleAxis(place.Tip * side, Vector3.forward) * Quaternion.AngleAxis(place.Turn * side, Vector3.up);
                Model.Hang(bag.transform, Bones, Model.BoneNear(at), at, turn);
                var middle = new GameObject("Middle").transform; // the model stands on its place, but it should be in the middle of it
                middle.SetParent(bag.transform, false);
                middle.localPosition = Vector3.down * (Cargo.BagTall / Model.Scale / 2f);
                Shape.Bag.Build(middle, Cargo.BagTall / Model.Scale, gameObject.layer);
                Shape.Bag.Paint(middle);
                bags.Add(bag);
            }
        }

        void Update() { if (Look != null && !Look.Ready) Look.Finish(); }
        void OnDestroy() { Look = Model.Wear(Look, 0); }
        Model.Clip now, before;
        float t, tBefore, rate = 1f, rateBefore, fade = 1f, fadeTime;

        /// <summary>Plays this clip (or changes how fast it plays, if it's already playing).</summary>
        internal void Play(string clip, float speed, float fadeSeconds = 0.3f)
        {
            if (now != null && now.Name == clip) { rate = speed; return; }
            before = now; tBefore = t; rateBefore = rate;
            now = Model.Clips[clip]; t = 0f; rate = speed;
            fade = before == null || fadeSeconds <= 0f ? 1f : 0f; fadeTime = fadeSeconds;
        }

        static float Step(Model.Clip c, float at, float by)
        {
            at += by / c.Seconds;
            return c.Loop ? Mathf.Repeat(at, 1f) : Mathf.Clamp01(at);
        }

        static void Sample(Model.Clip c, float at, int bone, int bones, out Vector3 p, out Quaternion q, out float s)
        {
            float f = at * (c.Loop ? c.Frames : c.Frames - 1);
            int a = Mathf.Min((int)f, c.Frames - 1), b = c.Loop ? (a + 1) % c.Frames : Mathf.Min(a + 1, c.Frames - 1);
            float k = Mathf.Clamp01(f - a);
            int i = (a * bones + bone) * 8, j = (b * bones + bone) * 8;
            var d = c.Data;
            p = Vector3.Lerp(new Vector3(d[i], d[i + 1], d[i + 2]), new Vector3(d[j], d[j + 1], d[j + 2]), k);
            q = Quaternion.Slerp(new Quaternion(d[i + 3], d[i + 4], d[i + 5], d[i + 6]), new Quaternion(d[j + 3], d[j + 4], d[j + 5], d[j + 6]), k);
            s = Mathf.Lerp(d[i + 7], d[j + 7], k);
        }

        void LateUpdate()
        {
            if (now == null || Bones == null) return;
            float dt = Time.deltaTime;
            t = Step(now, t, dt * rate);
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + dt / fadeTime);
                tBefore = Step(before, tBefore, dt * rateBefore);
            }
            if (Skin != null && !Skin.isVisible && fade >= 1f) return; // nobody can see it
            float mix = Mathf.SmoothStep(0f, 1f, fade);
            for (int i = 0; i < Bones.Length; i++)
            {
                Sample(now, t, i, Bones.Length, out var p, out var q, out var s);
                if (fade < 1f)
                {
                    Sample(before, tBefore, i, Bones.Length, out var p0, out var q0, out var s0);
                    p = Vector3.Lerp(p0, p, mix); q = Quaternion.Slerp(q0, q, mix); s = Mathf.Lerp(s0, s, mix);
                }
                Bones[i].localPosition = p; Bones[i].localRotation = q; Bones[i].localScale = new Vector3(s, s, s);
            }
        }
    }
}
