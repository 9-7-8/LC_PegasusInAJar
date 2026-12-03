using System.Collections.Generic;
using UnityEngine;

namespace PegasusMod
{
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
