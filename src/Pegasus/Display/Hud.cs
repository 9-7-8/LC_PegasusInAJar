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
        static TextMeshProUGUI holdOn, status, message, staminaLabel;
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
        internal static RectTransform RidePanel => barBack != null ? barBack.rectTransform : null;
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
            staminaLabel.gameObject.SetActive(riding);
            status.gameObject.SetActive(riding && p.Data != null && !p.Data.Wild);
            if (riding)
            {
                barFill.rectTransform.sizeDelta = new Vector2(304f * p.Stamina, 6f);
                barFill.color = p.Stamina > 0.2f ? Orange : Red;
                // the keys are in the game's own control tips (RideTips)
                if (status.gameObject.activeSelf) status.text = State(p) + (p.Data.Bags > 0 ? $"\nBAGS {p.Bagged.Count}/{p.Data.Bags}" : "");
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
            yield return holdOn; yield return status; yield return message; yield return staminaLabel;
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

            // The riding panel sits on the right edge, below the game's control tips (top right) and well above the item
            // slots (bottom centre), so nothing of the game's HUD or the pegasus's head is under it: a near-black panel with a
            // 2 px orange edge, holding the stamina bar and the food / health line.
            barBack = Box(canvasGo.transform, "RidePanelEdge", Orange, new Vector2(344f, 112f), new Vector2(1f, 0.5f), new Vector2(-40f, -60f));
            barBack.rectTransform.pivot = new Vector2(1f, 0.5f);
            var inner = Box(barBack.transform, "RidePanel", Panel, new Vector2(340f, 108f), new Vector2(0.5f, 0.5f), Vector2.zero);
            staminaLabel = Text("StaminaLabel", 18, new Vector2(0f, 1f), new Vector2(14f, -16f), new Vector2(300f, 24f), inner.transform, TextAlignmentOptions.Left);
            staminaLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            staminaLabel.text = "STAMINA";
            var track = Box(inner.transform, "StaminaTrack", Orange, new Vector2(312f, 14f), new Vector2(0.5f, 1f), new Vector2(0f, -40f));
            var trackInside = Box(track.transform, "StaminaTrackInside", Panel, new Vector2(308f, 10f), new Vector2(0.5f, 0.5f), Vector2.zero);
            barFill = Box(trackInside.transform, "Stamina", Orange, new Vector2(304f, 6f), new Vector2(0f, 0.5f), new Vector2(2f, 0f));
            barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            status = Text("Status", 18, new Vector2(0f, 0f), new Vector2(14f, 30f), new Vector2(320f, 48f), inner.transform, TextAlignmentOptions.Left);
            status.rectTransform.pivot = new Vector2(0f, 0.5f);

            // in the middle of the view, above the crosshair's prompt line and clear of the item slots
            holdOn = Text("HoldOn", 26, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900f, 40f));
            holdOn.text = "Hold on!";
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

        static TextMeshProUGUI Text(string name, float size, Vector2 anchor, Vector2 at, Vector2 box, Transform parent = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : canvasGo.transform, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.fontSize = size; t.color = Orange; t.alignment = align; t.raycastTarget = false;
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
