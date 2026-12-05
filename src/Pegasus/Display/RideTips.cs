using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PegasusMod
{
    /// <summary>The riding keys, in the game's own control tips at the top right, for the whole ride (her ask, 2026-12-04: "the
    /// controls for the pegasus both need to be on screen all the time, and they need to be in the right format"). They show the
    /// player's own keys, so a key they've changed shows as that key. Whatever they're holding keeps its tips under ours, as far
    /// as there's room, and gets all of them back when they get off.</summary>
    internal static class RideTips
    {
        static string[] shown;          // the lines we asked for
        static string[] onScreen;       // what the game's tip lines said once we'd set them
        static GrabbableObject heldWhen;
        static bool ours;
        static float checkAt;

        /// <summary>The key this player has for one of the game's actions, as the game writes it: "[E]". With a controller, its
        /// button. "fallback" is for when the game hasn't got the action.</summary>
        internal static string Key(string action, string fallback)
        {
            try
            {
                var a = IngamePlayerSettings.Instance?.playerInput?.actions?.FindAction(action);
                if (a != null)
                {
                    bool pad = StartOfRound.Instance != null && StartOfRound.Instance.localPlayerUsingController;
                    for (int i = 0; i < a.bindings.Count; i++)
                    {
                        var b = a.bindings[i];
                        if (b.isComposite || b.isPartOfComposite) continue;
                        string path = b.effectivePath ?? "";
                        bool keys = path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>");
                        if (path.Length == 0 || keys == pad) continue;
                        string s = a.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                        if (!string.IsNullOrEmpty(s)) return $"[{s}]";
                    }
                }
            }
            catch (System.Exception e) { Plugin.Log.LogDebug($"Couldn't read the key for {action}: {e.Message}"); }
            return $"[{fallback}]";
        }

        internal static string RiseTip => $"Take off / rise : {Key("Jump", "Space")}";
        internal static string SinkTip => $"Sink / land : {Key("Crouch", "Control")}";
        internal static string OffTip => $"Get off : {Key("Interact", "E")}";
        internal static string BailTip => $"Jump off while it's low : {Key("Interact", "E")}";

        /// <summary>The riding lines for this rider now, then the saddlebag keys.</summary>
        internal static List<string> Lines(PlayerControllerB me, Pegasus p)
        {
            // While a wild one is bucking, only jumping off does anything
            var lines = p.Break != Breaking.No ? new List<string> { BailTip } : new List<string> { RiseTip, SinkTip, OffTip };
            lines.AddRange(Cargo.Tips(me, p).Split('\n').Where(t => t.Length > 0));
            return lines;
        }

        /// <summary>The local player, every frame (from Hud).</summary>
        internal static void Tick()
        {
            var me = Pegasus.Local; var hud = HUDManager.Instance;
            if (me == null || hud == null || hud.controlTipLines == null) return;
            var p = me.isPlayerDead ? null : Pegasus.RiddenBy(me);
            if (p == null) { if (ours) GiveBack(me, hud); return; }
            if (Time.time < checkAt) return;
            checkAt = Time.time + 0.2f;
            var want = Lines(me, p);
            var held = me.currentlyHeldObjectServer;
            // Something else may have written over them (picking up an item does), so they're checked as well as worked out
            if (ours && held == heldWhen && shown != null && want.SequenceEqual(shown) && Same(hud)) return;
            var all = new List<string>(want);
            if (held != null && held.itemProperties != null)
            {
                all.Add($"Drop {held.itemProperties.itemName} : [G]");
                if (held.itemProperties.toolTips != null) all.AddRange(held.itemProperties.toolTips);
            }
            hud.ClearControlTips();
            hud.ChangeControlTipMultiple(all.ToArray(), false, null);
            shown = want.ToArray(); heldWhen = held; ours = true;
            onScreen = hud.controlTipLines.Select(t => t != null ? t.text : null).ToArray();
        }

        static bool Same(HUDManager hud)
        {
            var now = hud.controlTipLines;
            if (onScreen == null || now.Length != onScreen.Length) return false;
            for (int i = 0; i < now.Length; i++) if ((now[i] != null ? now[i].text : null) != onScreen[i]) return false;
            return true;
        }

        /// <summary>Off the pegasus: the tips go back to what the game shows for what they're holding, or none.</summary>
        static void GiveBack(PlayerControllerB me, HUDManager hud)
        {
            ours = false; shown = onScreen = null; heldWhen = null;
            var held = me.currentlyHeldObjectServer;
            if (held != null && !me.isPlayerDead) held.SetControlTipsForItem(); else hud.ClearControlTips();
        }

#if DEBUG
        /// <summary>For the test: the game's tip lines, as they are on screen.</summary>
        internal static string[] Showing() => HUDManager.Instance?.controlTipLines?.Select(t => t != null ? t.text : "").ToArray() ?? new string[0];
#endif
    }
}
