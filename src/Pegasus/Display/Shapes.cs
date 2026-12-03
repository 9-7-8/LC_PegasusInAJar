using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>A small model made of plain-coloured parts, from tools/export_goods.py (its format is described in export_jar.py).
    /// They're 1 m tall in the file.</summary>
    internal class Shape
    {
        class Part { public string Name; public Color Colour; public Mesh Mesh; public Material Material; }
        readonly List<Part> parts = new List<Part>();
        static readonly Dictionary<string, Shape> all = new Dictionary<string, Shape>();

        internal static Shape Bag => Get("bag");
        internal static Shape Carrot => Get("carrot");
        internal static Shape Haynet => Get("haynet");

        static Shape Get(string name)
        {
            if (all.TryGetValue(name, out var s)) return s;
            s = new Shape();
            using (var r = new BinaryReader(new MemoryStream(Model.Resource(name + ".bytes"))))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MSH1") throw new InvalidDataException("not a model: " + name);
                for (int n = r.ReadInt32(); n > 0; n--)
                {
                    var p = new Part { Name = Model.Text(r), Colour = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
                    int count = r.ReadInt32();
                    var v = new Vector3[count]; var nn = new Vector3[count];
                    for (int k = 0; k < count; k++) { v[k] = Model.V3(r); nn[k] = Model.V3(r); }
                    var t = new int[r.ReadInt32()];
                    for (int k = 0; k < t.Length; k++) t[k] = r.ReadInt32();
                    p.Mesh = new Mesh { name = "Pegasus" + name + p.Name, hideFlags = HideFlags.HideAndDontSave };
                    p.Mesh.vertices = v; p.Mesh.normals = nn; p.Mesh.triangles = t;
                    p.Mesh.RecalculateBounds();
                    s.parts.Add(p);
                }
            }
            return all[name] = s;
        }

        /// <summary>Adds it under this object, this tall, standing on this object's position. Returns the first part.</summary>
        internal MeshRenderer Build(Transform parent, float height, int layer)
        {
            MeshRenderer first = null;
            foreach (var p in parts)
            {
                var g = new GameObject(p.Name) { layer = layer };
                g.transform.SetParent(parent, false); g.transform.localScale = Vector3.one * height;
                g.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                var r = g.AddComponent<MeshRenderer>();
                if (first == null) first = r;
            }
            return first;
        }

        /// <summary>Puts its materials on. They can't be made until the game has loaded its shaders. Blender's colours are
        /// linear, and Unity's are sRGB.</summary>
        internal void Paint(Transform on)
        {
            foreach (var r in on.GetComponentsInChildren<MeshRenderer>(true))
            {
                var p = parts.Find(x => x.Name == r.name);
                if (p == null) continue;
                if (p.Material == null) p.Material = Model.Lit("Pegasus" + p.Name, p.Colour.gamma, p.Name == "Gold" || p.Name == "Hook" ? 0.6f : 0.15f);
                r.sharedMaterial = p.Material;
            }
        }
    }
}
