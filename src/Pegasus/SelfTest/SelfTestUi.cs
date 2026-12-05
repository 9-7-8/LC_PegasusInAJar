using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using GameNetcodeStuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>The mod's own screen text follows the style book (lethal-company/STYLEBOOK.md): the game's terminal font, the one
    /// orange, no IMGUI. Part of --pegasus-features.</summary>
    internal static partial class SelfTest
    {
        /// <summary>Where this is on the screen, in pixels, whichever kind of canvas it's on.</summary>
        static Rect ScreenRect(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>()?.rootCanvas;
            var cam = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        static IEnumerator UiPart(Pegasus p, PlayerControllerB me)
        {
            var terminal = Object.FindObjectOfType<Terminal>()?.screenText?.textComponent?.font;
            Check("ui: nothing is drawn with IMGUI (the old default font)", () => typeof(Hud).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) == null ? null : "Hud still has OnGUI");
            Check("ui: the terminal's font is found", () => terminal == null ? "the terminal has no font" : Hud.Font != terminal ? $"Hud uses {Hud.Font?.name}, the terminal {terminal.name}" : null);

            yield return Mount(p, me);
            Hud.Say("Testing the message line");
            yield return Wait(0.3f);
            var shown = Hud.Texts.Where(t => t != null && t.gameObject.activeInHierarchy).ToList();
            Note($"ui: riding, it shows: {string.Join(" | ", shown.Select(t => t.text.Replace("\n", " / ")))}");
            Check("ui: riding, the status line and the message are showing", () => shown.Any(t => t.text.StartsWith("FOOD ")) && shown.Any(t => t.text == "Testing the message line") ? null : "they aren't");
            Check("ui: every text is in the terminal's font, in the orange, with no bold or italics", () =>
            {
                var bad = Hud.Texts.FirstOrDefault(t => t.font != terminal || t.color != Hud.Orange || t.fontStyle != TMPro.FontStyles.Normal);
                return bad == null ? null : $"{bad.name}: {bad.font?.name}, {bad.color}, {bad.fontStyle}";
            });
            Check("ui: the stamina bar shows, in the orange", () => Hud.Bar != null && Hud.Bar.gameObject.activeInHierarchy && Hud.Bar.color == Hud.Orange ? null : "it doesn't");
            Check("ui: the riding panel doesn't cover the game's item slots, control tips or the middle of the view", () =>
            {
                var panel = ScreenRect(Hud.RidePanel);
                var hud = HUDManager.Instance;
                var mid = new Rect(Screen.width * 0.3f, Screen.height * 0.25f, Screen.width * 0.4f, Screen.height * 0.5f);
                foreach (var f in hud.itemSlotIconFrames) if (f != null && panel.Overlaps(ScreenRect(f.rectTransform))) return $"over item slot {f.name}: {panel} / {ScreenRect(f.rectTransform)}";
                foreach (var l in hud.controlTipLines) if (l != null && !string.IsNullOrEmpty(l.text) && panel.Overlaps(ScreenRect(l.rectTransform))) return $"over the tip \"{l.text}\": {panel} / {ScreenRect(l.rectTransform)}";
                return panel.Overlaps(mid) ? $"in the middle of the view: {panel}" : null;
            });
            Note($"ui: the riding panel is at {ScreenRect(Hud.RidePanel)} on a {Screen.width}x{Screen.height} screen");
            ScreenCapture.CaptureScreenshot(Path.Combine(Pictures, "40-hud-riding.png"));
            yield return Wait(0.5f);
            Check("ui: a picture of the riding HUD was saved (40-hud-riding)", () => File.Exists(Path.Combine(Pictures, "40-hud-riding.png")) ? null : "no picture");
            yield return Dismount(p, me);

            // the scan's marker for a tame one, from a few metres away
            Stand(p, Beside(p, 0f)); GoOutdoors(me, Beside(p, 6f));
            yield return Wait(0.3f);
            Hud.ScanUntil = Time.time + 3f;
            yield return Wait(0.3f);
            var marker = Hud.Texts.FirstOrDefault(t => t.gameObject.activeInHierarchy && t.name.StartsWith("Marker"));
            Note($"ui: the scan shows: {marker?.text.Replace("\n", " / ")}");
            Check("ui: the scan marker shows its name in capitals, in the terminal's font", () => marker == null ? "no marker" : !marker.text.StartsWith(p.Data.Name.ToUpperInvariant()) ? marker.text : marker.font != terminal ? "another font" : null);
            Hud.ScanUntil = 0f;
            yield return Wait(0.2f);
        }
    }
}
