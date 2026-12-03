using HarmonyLib;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>The rider's stamina bar, short messages, and the scan's markers, which show every tame pegasus wherever it is.</summary>
    internal class Hud : MonoBehaviour
    {
        internal static float RideHint, ScanUntil;
        static string say; static float sayUntil;
        GUIStyle label, marker;

        internal static void Say(string text) { say = text; sayUntil = Time.time + 2.5f; }

        void Update() { CompanyStay.Tick(); Cargo.Keys(); }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var me = Pegasus.Local;
            if (me == null || me.gameplayCamera == null) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                marker = new GUIStyle(label);
            }
            float u = Screen.height / 1080f;
            label.fontSize = Mathf.RoundToInt(22 * u); marker.fontSize = Mathf.RoundToInt(20 * u);

            var p = Pegasus.RiddenBy(me);
            if (p != null && !me.isPlayerDead)
            {
                var bar = new Rect(Screen.width / 2f - 150 * u, Screen.height - 130 * u, 300 * u, 10 * u);
                Fill(bar, new Color(0f, 0f, 0f, 0.55f));
                Fill(new Rect(bar.x, bar.y, bar.width * p.Stamina, bar.height), p.Stamina > 0.2f ? new Color(0.65f, 0.85f, 1f, 0.9f) : new Color(1f, 0.45f, 0.25f, 0.95f));
                if (p.Break != Breaking.No) Text(new Rect(0f, bar.y - 42 * u, Screen.width, 34 * u), "Hold on!    E: jump off while it's still low", label, Color.white);
                else if (Time.time < RideHint)
                    Text(new Rect(0f, bar.y - 42 * u, Screen.width, 34 * u), "Jump: take off / rise    Crouch: sink / land    E: get off", label, Color.white);
                else
                {
                    string keys = Cargo.Tips(me, p).Trim('\n').Replace("\n", "    ");
                    if (keys.Length > 0) Text(new Rect(0f, bar.y - 42 * u, Screen.width, 34 * u), keys, label, Color.white);
                }
                if (p.Data != null && !p.Data.Wild) Text(new Rect(0f, bar.yMax + 4 * u, Screen.width, 30 * u), State(p) + (p.Data.Bags > 0 ? $"    Bags {p.Bagged.Count}/{p.Data.Bags}" : ""), marker, Color.white);
            }
            if (Time.time < sayUntil) Text(new Rect(0f, Screen.height * 0.62f, Screen.width, 34 * u), say, label, Color.white);
            if (Time.time < ScanUntil && !me.isPlayerDead)
                foreach (var x in Pegasus.All)
                {
                    if (x == null || x == p || x.Dead || x.Data == null || x.Data.Wild) continue; // wild ones are a surprise
                    var at = x.transform.position + Vector3.up * 2.4f;
                    var v = me.gameplayCamera.WorldToViewportPoint(at);
                    string text = $"{x.Data.Name ?? "Pegasus"}\n{Vector3.Distance(me.transform.position, x.transform.position):0} m\n{State(x)}";
                    // Off screen or behind: at the edge, on the side it's on
                    if (v.z < 0f) { v.x = v.x < 0.5f ? 1f : 0f; v.y = 0.5f; }
                    float sx = Mathf.Clamp(v.x, 0.06f, 0.94f) * Screen.width, sy = (1f - Mathf.Clamp(v.y, 0.1f, 0.9f)) * Screen.height;
                    Text(new Rect(sx - 120 * u, sy - 45 * u, 240 * u, 90 * u), text, marker, new Color(0.65f, 0.9f, 1f));
                }
        }

        static string State(Pegasus p) => $"Food {Mathf.CeilToInt(p.Data.Food * 100f)}%    Health {Mathf.CeilToInt(p.Data.Health * 100f)}%";

        static void Fill(Rect r, Color c) { var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = was; }

        static void Text(Rect r, string s, GUIStyle style, Color c)
        {
            style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, style);
            style.normal.textColor = c;
            GUI.Label(r, s, style);
        }

        [HarmonyPatch(typeof(HUDManager), "PingScan_performed")]
        internal static class ScanPatch
        {
            static void Prefix(HUDManager __instance, out float __state) { __state = __instance.playerPingingScan; }
            static void Postfix(HUDManager __instance, float __state)
            {
                if (__instance.playerPingingScan > __state && __instance.playerPingingScan > 0f) ScanUntil = Time.time + 5f; // the scan really happened
            }
        }
    }
}
