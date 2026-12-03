using System;
using System.Collections.Generic;

namespace PegasusMod
{
    // Nothing here uses Unity, so tools/coat_preview can make coats without the game.

    internal enum Region : byte { None, Body, Head, Ear, Mane, Tail, FrontLeft, FrontRight, HindLeft, HindRight }

    /// <summary>Where each pixel of the body's texture is on the body, and which part it's on. Made once from the model.</summary>
    internal class CoatMap
    {
        internal const int Size = 512;
        internal readonly Region[] Part = new Region[Size * Size];
        internal readonly float[] X = new float[Size * Size], Y = new float[Size * Size], Z = new float[Size * Size]; // resting pose: right, up, forwards
        internal int Used, Overlaps;

        /// <summary>pos: 3 numbers per point, uv: 2, bones and weights: 4. names: the bones' names.</summary>
        internal CoatMap(float[] pos, float[] uv, int[] bones, float[] weights, int[] tris, string[] names)
        {
            var group = new int[names.Length];
            for (int i = 0; i < names.Length; i++) group[i] = GroupOf(names[i]);
            const int groups = 8;
            int points = pos.Length / 3;
            var share = new float[points * groups];
            for (int p = 0; p < points; p++)
                for (int k = 0; k < 4; k++) share[p * groups + group[bones[p * 4 + k]]] += weights[p * 4 + k];

            var here = new float[groups];
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                float ax = uv[a * 2] * Size, ay = uv[a * 2 + 1] * Size, bx = uv[b * 2] * Size, by = uv[b * 2 + 1] * Size, cx = uv[c * 2] * Size, cy = uv[c * 2 + 1] * Size;
                float area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
                if (Math.Abs(area) < 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Min(ax, Math.Min(bx, cx)) - 1), x1 = Math.Min(Size - 1, (int)Math.Max(ax, Math.Max(bx, cx)) + 1);
                int y0 = Math.Max(0, (int)Math.Min(ay, Math.Min(by, cy)) - 1), y1 = Math.Min(Size - 1, (int)Math.Max(ay, Math.Max(by, cy)) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float wb = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / area, wc = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / area, wa = 1 - wb - wc;
                        if (wa < -0.001f || wb < -0.001f || wc < -0.001f) continue;
                        int i = y * Size + x;
                        float Mix(int o) => pos[a * 3 + o] * wa + pos[b * 3 + o] * wb + pos[c * 3 + o] * wc;
                        float mx = Mix(0), my = Mix(1), mz = Mix(2);
                        // on an edge, two neighbouring triangles share a pixel; that's only an overlap if they're far apart on the body
                        if (Part[i] != Region.None) { if (Math.Abs(X[i] - mx) + Math.Abs(Y[i] - my) + Math.Abs(Z[i] - mz) > 0.05f) Overlaps++; continue; }
                        for (int g = 0; g < groups; g++) here[g] = share[a * groups + g] * wa + share[b * groups + g] * wb + share[c * groups + g] * wc;
                        X[i] = mx; Y[i] = my; Z[i] = mz;
                        Part[i] = PartAt(mx, my, mz, here);
                        Used++;
                    }
            }
            Grow(6);
        }

        static int GroupOf(string bone)
        {
            switch (bone)
            {
                case "b:Bone.003": return 1;                                                          // head
                case "b:Bone.004": return 2;                                                          // ears and forelock
                case "b:Bone.006": case "b:Bone.007": case "b:Bone.008": case "b:Bone.009": return 3; // tail
                case "b:Bone.023": case "b:Bone.024": case "b:Bone.025": return 4;                    // front leg: the model's left, +X in Blender
                case "b:Bone.030": case "b:Bone.031": case "b:Bone.032": return 5;
                case "b:Bone.019": case "b:Bone.020": case "b:Bone.021": case "b:Bone.022": return 6; // hind leg
                case "b:Bone.026": case "b:Bone.027": case "b:Bone.028": case "b:Bone.029": return 7;
                default: return 0;
            }
        }

        // The mane is a thin crest behind this line, up the back of the neck: how high, then how far forwards the line is there
        static readonly float[,] Crest = { { 1.28f, 0.22f }, { 1.35f, 0.25f }, { 1.45f, 0.34f }, { 1.55f, 0.43f }, { 1.65f, 0.55f }, { 1.73f, 0.62f } };
        static bool IsMane(float x, float y, float z)
        {
            if (y < Crest[0, 0] || z < 0.02f || Math.Abs(x) > 0.062f) return false;
            for (int i = 1; i < Crest.GetLength(0); i++)
                if (y <= Crest[i, 0])
                {
                    float t = (y - Crest[i - 1, 0]) / (Crest[i, 0] - Crest[i - 1, 0]);
                    return z < Crest[i - 1, 1] + (Crest[i, 1] - Crest[i - 1, 1]) * t;
                }
            return z < 0.64f;
        }

        static Region PartAt(float x, float y, float z, float[] g)
        {
            if (g[3] > 0.4f && z < -0.74f && y > 0.4f) return Region.Tail;
            if (IsMane(x, y, z)) return Region.Mane;
            if (g[2] > 0.5f) return Math.Abs(x) < 0.045f ? Region.Mane : Region.Ear; // the forelock is between the ears
            if (g[1] > 0.5f) return Region.Head;
            for (int i = 4; i < 8; i++) if (g[i] > 0.5f && y < 0.80f) return (Region)((int)Region.FrontLeft + i - 4);
            return Region.Body;
        }

        /// <summary>Copies each edge pixel outwards, so the gaps between pieces don't show as lines.</summary>
        void Grow(int steps)
        {
            for (int s = 0; s < steps; s++)
            {
                var add = new List<(int to, int from)>();
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        int i = y * Size + x;
                        if (Part[i] != Region.None) continue;
                        if (x > 0 && Part[i - 1] != Region.None) add.Add((i, i - 1));
                        else if (x < Size - 1 && Part[i + 1] != Region.None) add.Add((i, i + 1));
                        else if (y > 0 && Part[i - Size] != Region.None) add.Add((i, i - Size));
                        else if (y < Size - 1 && Part[i + Size] != Region.None) add.Add((i, i + Size));
                    }
                foreach (var (to, from) in add) { Part[to] = Part[from]; X[to] = X[from]; Y[to] = Y[from]; Z[to] = Z[from]; }
            }
        }
    }
}
