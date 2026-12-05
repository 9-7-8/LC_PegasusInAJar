using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PegasusMod
{
    /// <summary>The rider's stamina bar and status line, short messages, and the scan's markers, which show every tame pegasus
    /// wherever it is. Drawn in the game's own style (her style book, lethal-company/STYLEBOOK.md): the terminal's font,
    /// copied from the ship's terminal when it's there (no font of our own), one orange tint, a near-black panel, square
    /// edges, no shadows. Status lines are in capitals; messages are in sentence case like the game's own.</summary>
    internal class Hud : MonoBehaviour
    {
        /// <summary>The one orange used for everything this mod draws (the same as Company R&D's).</summary>
        internal static readonly Color Orange = new Color(1f, 0.42f, 0f, 1f);
        internal static readonly Color Red = new Color(1f, 0.1f, 0.05f, 1f);
        static readonly Color Panel = new Color(0f, 0f, 0f, 0.85f);

        internal static float ScanUntil;
        static string say; static float sayUntil;
        internal static string Said => Time.time < sayUntil ? say : null;

        static GameObject canvasGo;
        static TextMeshProUGUI holdOn, status, message;
        static Image barBack, barFill;
        static readonly List<TextMeshProUGUI> markers = new List<TextMeshProUGUI>();
        static TMP_FontAsset font;

        internal static void Say(string text) { say = text; sayUntil = Time.time + 2.5f; }

        void Update()
        {
            CompanyStay.Tick(); Figurine.Tick(); Cargo.Keys(); RideTips.Tick();
            Draw();
        }

        /// <summary>The game's terminal font, once the ship's terminal exists.</summary>
        internal static TMP_FontAsset Font
        {
            get
            {
                if (font == null) font = FindObjectOfType<Terminal>()?.screenText?.textComponent?.font;
                return font;
            }
        }

#if DEBUG
        /// <summary>For the test: every piece of text this draws.</summary>
        internal static IEnumerable<TextMeshProUGUI> Texts => holdOn != null ? Texts0() : new TextMeshProUGUI[0];
        internal static Image Bar => barFill;
#endif

        static void Draw()
        {
            var me = Pegasus.Local;
            if (me == null || me.gameplayCamera == null || StartOfRound.Instance == null) { if (canvasGo != null) canvasGo.SetActive(false); return; }
            Ensure();
            canvasGo.SetActive(true);
            foreach (var t in Texts0()) if (t.font != Font && Font != null) t.font = Font; // the terminal may not have existed at first

            var p = Pegasus.RiddenBy(me);
            bool riding = p != null && !me.isPlayerDead;
            barBack.gameObject.SetActive(riding);
            holdOn.gameObject.SetActive(riding && p.Break != Breaking.No);
            status.gameObject.SetActive(riding && p.Data != null && !p.Data.Wild);
            if (riding)
            {
                barFill.rectTransform.sizeDelta = new Vector2(296f * p.Stamina, 6f);
                barFill.color = p.Stamina > 0.2f ? Orange : Red;
                // the keys are in the game's own control tips (RideTips)
                if (status.gameObject.activeSelf) status.text = State(p) + (p.Data.Bags > 0 ? $"   BAGS {p.Bagged.Count}/{p.Data.Bags}" : "");
            }
            var said = Said;
            message.gameObject.SetActive(said != null);
            if (said != null) message.text = said;

            int used = 0;
            if (Time.time < ScanUntil && !me.isPlayerDead)
            {
                var scaler = canvasGo.GetComponent<RectTransform>();
                float w = scaler.rect.width, h = scaler.rect.height;
                foreach (var x in Pegasus.All)
                {
                    if (x == null || x == p || x.Dead || x.Data == null || x.Data.Wild) continue; // wild ones are a surprise
                    var v = me.gameplayCamera.WorldToViewportPoint(x.transform.position + Vector3.up * 2.4f);
                    // Off screen or behind: at the edge, on the side it's on
                    if (v.z < 0f) { v.x = v.x < 0.5f ? 1f : 0f; v.y = 0.5f; }
                    var m = Marker(used++);
                    m.text = $"{(x.Data.Name ?? "Pegasus").ToUpperInvariant()}\n{Vector3.Distance(me.transform.position, x.transform.position):0} M\n{State(x)}";
                    m.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(v.x, 0.06f, 0.94f) * w, Mathf.Clamp(v.y, 0.1f, 0.9f) * h);
                    m.gameObject.SetActive(true);
                }
            }
            for (int i = used; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
        }

        static IEnumerable<TextMeshProUGUI> Texts0()
        {
            yield return holdOn; yield return status; yield return message;
            foreach (var m in markers) yield return m;
        }

        static string State(Pegasus p) => $"FOOD {Mathf.CeilToInt(p.Data.Food * 100f)}%   HEALTH {Mathf.CeilToInt(p.Data.Health * 100f)}%";

        // ---------------- building it ----------------
        static void Ensure()
        {
            if (canvasGo != null) return;
            canvasGo = new GameObject("Pegasus.Hud", typeof(RectTransform));
            DontDestroyOnLoad(canvasGo);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;

            // the stamina bar: a black panel with a 2 px orange edge, and the orange fill inside it
            barBack = Box(canvasGo.transform, "StaminaEdge", Orange, new Vector2(304f, 14f), new Vector2(0.5f, 0f), new Vector2(0f, 120f));
            var inner = Box(barBack.transform, "StaminaPanel", Panel, new Vector2(300f, 10f), new Vector2(0.5f, 0.5f), Vector2.zero);
            barFill = Box(inner.transform, "Stamina", Orange, new Vector2(296f, 6f), new Vector2(0f, 0.5f), new Vector2(2f, 0f));
            barFill.rectTransform.pivot = new Vector2(0f, 0.5f);

            holdOn = Text("HoldOn", 26, new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(900f, 40f));
            holdOn.text = "Hold on!";
            status = Text("Status", 20, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(900f, 30f));
            message = Text("Message", 24, new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(1400f, 40f));
        }

        static Image Box(Transform parent, string name, Color c, Vector2 size, Vector2 anchor, Vector2 at)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>(); img.color = c; img.raycastTarget = false; // a plain square: no sprite, no rounding
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = at;
            return img;
        }

        static TextMeshProUGUI Text(string name, float size, Vector2 anchor, Vector2 at, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvasGo.transform, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.fontSize = size; t.color = Orange; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            t.fontStyle = FontStyles.Normal; t.enableWordWrapping = false; t.richText = false;
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = box; rt.anchoredPosition = at;
            go.SetActive(false);
            return t;
        }

        static TextMeshProUGUI Marker(int n)
        {
            while (markers.Count <= n)
            {
                var m = Text("Marker" + markers.Count, 18, Vector2.zero, Vector2.zero, new Vector2(360f, 90f));
                m.lineSpacing = -10f;
                markers.Add(m);
            }
            return markers[n];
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
