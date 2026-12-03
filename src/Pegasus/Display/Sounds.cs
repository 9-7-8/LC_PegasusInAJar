using System;
using System.Collections.Generic;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Every sound is made with code when the game starts, so there are no recordings. The numbers come from a fixed
    /// start, so they're the same every time. Monsters can't hear them.</summary>
    internal static class Sounds
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        /// <summary>Each one's raw sound, from -1 to 1. Nothing here uses Unity's audio, so it can be checked on its own.</summary>
        internal static float[] Make(string name)
        {
            var rnd = new System.Random(name.Length * 7919 + name[0]);
            float Noise() => (float)(rnd.NextDouble() * 2 - 1);
            float[] New(float seconds) => new float[(int)(seconds * Rate)];
            float[] s;
            switch (name)
            {
                case "flap": // a soft rush of air that rises and falls
                {
                    s = New(0.42f); float a = 0, b = 0;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)s.Length, env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)), 2f);
                        float cut = 0.03f + 0.10f * env; // brighter in the middle
                        a += cut * (Noise() - a); b += cut * (a - b);
                        s[i] = b * env * 3f;
                    }
                    break;
                }
                case "hoof": // a low thud with a short click
                {
                    s = New(0.16f); float a = 0;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        a += 0.35f * (Noise() - a);
                        s[i] = Mathf.Sin(2f * Mathf.PI * (95f * t - 130f * t * t)) * Mathf.Exp(-t * 34f) * 0.8f + a * Mathf.Exp(-t * 120f) * 0.7f;
                    }
                    break;
                }
                case "neigh": // a high, shaky voice that slides down
                {
                    s = New(1.5f); double phase = 0; float breath = 0;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)s.Length, sec = i / (float)Rate;
                        float shake = Mathf.Sin(2f * Mathf.PI * (9f + 4f * t) * sec);
                        float pitch = Mathf.Lerp(Mathf.Lerp(620f, 1080f, Mathf.Clamp01(t * 6f)), 360f, Mathf.Pow(t, 1.3f)) * (1f + 0.06f * shake * Mathf.Clamp01(t * 4f));
                        phase += 2 * Math.PI * pitch / Rate;
                        double v = 0;
                        for (int h = 1; h <= 7; h++) v += Math.Sin(phase * h) / Math.Pow(h, h % 2 == 0 ? 1.0 : 1.35);
                        breath += 0.4f * (Noise() - breath);
                        float env = Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 0.8f) * (0.72f + 0.28f * shake);
                        s[i] = ((float)v * 0.30f + breath * 0.30f) * env;
                    }
                    break;
                }
                case "snort": // fluttering breath
                {
                    s = New(0.6f); float a = 0;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)s.Length, sec = i / (float)Rate;
                        float flutter = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (26f - 8f * t) * sec);
                        a += 0.16f * (Noise() - a);
                        s[i] = a * (0.25f + 0.75f * flutter * flutter) * Mathf.Clamp01(t * 20f) * Mathf.Pow(1f - t, 1.3f) * 2f;
                    }
                    break;
                }
                case "munch": // three crunches
                {
                    s = New(1.0f); float a = 0, last = 0;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float sec = i / (float)Rate, bite = sec % 0.33f;
                        float grain = rnd.NextDouble() < 0.09 ? Noise() : 0f;
                        a += 0.55f * (grain * 3f - a);
                        float v = a - last; last = a;
                        s[i] = v * Mathf.Exp(-bite * 11f) * Mathf.Clamp01(bite * 60f) * 1.6f;
                    }
                    break;
                }
                default: throw new ArgumentException(name);
            }
            float most = 0.0001f;
            foreach (var v in s) most = Mathf.Max(most, Mathf.Abs(v));
            int fade = Rate / 200; // 5 ms at each end, so it never clicks
            for (int i = 0; i < s.Length; i++) s[i] = s[i] / most * 0.85f * Mathf.Clamp01(Mathf.Min(i, s.Length - 1 - i) / (float)fade);
            return s;
        }

        internal static readonly string[] Names = { "flap", "hoof", "neigh", "snort", "munch" };

        static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            var data = Make(name);
            c = AudioClip.Create("Pegasus_" + name, data.Length, 1, Rate, false);
            c.hideFlags = HideFlags.HideAndDontSave;
            c.SetData(data, 0);
            return clips[name] = c;
        }

        /// <summary>A speaker on a pegasus, using the game's own sound-effects volume.</summary>
        internal static AudioSource Speaker(GameObject on)
        {
            var a = on.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 2f; a.maxDistance = 32f; a.dopplerLevel = 0f;
            var player = Pegasus.Local;
            if (player != null && player.itemAudio != null) a.outputAudioMixerGroup = player.itemAudio.outputAudioMixerGroup;
            return a;
        }

#if DEBUG
        internal static int Played; // for the test
#endif

        internal static void Play(AudioSource on, string name, float volume, float spread = 0.08f)
        {
            volume *= Plugin.C.Volume.Value;
            if (on == null || volume <= 0f) return;
            on.pitch = 1f + UnityEngine.Random.Range(-spread, spread);
            on.PlayOneShot(Clip(name), volume);
#if DEBUG
            Played++;
#endif
        }
    }
}
