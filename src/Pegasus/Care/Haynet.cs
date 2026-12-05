using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>The haynet on the outside of the ship. It's free, but it's only there once hay has been bought for this ship (her
    /// ask, 2026-12-04), and then it stays for good, saved with the ship, even after
    /// the crew is fired (her answer, 2026-12-05). You buy its hay at the terminal, and any
    /// hay left in it disappears when the ship leaves. The host decides how much hay there is and whether the net is up. Every game
    /// makes its own net, because it never moves.</summary>
    internal static class Haynet
    {
        internal const float Tall = 1.15f, Near = 30f, EatSeconds = 1f;
        /// <summary>The top of the net, and which way is away from the hull, from the ship's own point of view. It's round the corner
        /// from the door, on the side without the catwalk. The flat part of the hull there is at z = -9.6 (measured in the game).</summary>
        internal static readonly Vector3 At = new Vector3(-4.1f, 1.35f, -10.1f), Out = Vector3.back;
        internal const float Hull = -9.6f;

        internal static float Hay; // 1 = enough to feed an empty pegasus completely
        internal static bool Up;   // hay has been bought for this ship, so the net is there
        internal static bool Heard; // a player who isn't the host: the host has told us about the net since this game started
        internal static GameObject Net_;
        internal const string SaveKey = "Pegasus_HaynetUp";
        static Transform hay;

        internal static void Make()
        {
            Hay = 0f;
            Up = Heard = false;
            if (Net.IsHost)
                try { Up = ES3.Load(SaveKey, GameNetworkManager.Instance.currentSaveFileName, false); }
                catch (Exception e) { Plugin.Log.LogWarning($"Couldn't load whether the haynet is up: {e.Message}"); }
            var ship = StartOfRound.Instance.elevatorTransform;
            Net_ = new GameObject("PegasusHaynet");
            Net_.transform.SetParent(ship, false);
            Net_.transform.localPosition = At - Vector3.up * Tall; Net_.transform.localRotation = Quaternion.LookRotation(Out);
            Shape.Haynet.Build(Net_.transform, Tall, 0);
            Shape.Haynet.Paint(Net_.transform);
            hay = Net_.transform.Find("Hay");
            // the bracket: a bar from the hull to the hook, with a plate where it's fixed on
            float far = Mathf.Abs(At.z - Hull);
            Bar(new Vector3(0f, Tall, -far / 2f), new Vector3(0.05f, 0.05f, far + 0.06f));
            Bar(new Vector3(0f, Tall, -far + 0.02f), new Vector3(0.22f, 0.30f, 0.04f));
            Set(0f, Up);
            if (!Net.IsHost) Net.Act("askhay", 0); // the host says whether it's up
        }

        /// <summary>Host, while saving in orbit: whether the net is up.</summary>
        internal static void Save()
        {
            try { ES3.Save(SaveKey, Up, GameNetworkManager.Instance.currentSaveFileName); }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't save whether the haynet is up: {e.Message}"); }
        }

        static void Bar(Vector3 at, Vector3 size)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(bar.GetComponent<Collider>()); // nothing can bump into any of it
            bar.name = "Hook"; bar.transform.SetParent(Net_.transform, false);
            bar.transform.localPosition = at; bar.transform.localScale = size;
            Shape.Haynet.Paint(Net_.transform);
        }

        /// <summary>Everyone: this much hay is in it now, and whether the net is there at all.</summary>
        internal static void Set(float amount, bool up)
        {
            Up = up; Set(amount);
        }

        /// <summary>Everyone: this much hay is in it now.</summary>
        internal static void Set(float amount)
        {
            Hay = Mathf.Clamp01(amount);
            if (Net_ != null) Net_.SetActive(Up);
            if (hay == null) return;
            hay.gameObject.SetActive(Hay > 0.004f);
            hay.localScale = new Vector3(Tall, Tall * Mathf.Lerp(0.35f, 1f, Hay), Tall);
        }

        /// <summary>Where a pegasus stands to eat: on the ground in front of the net, so its mouth is by the hay.</summary>
        internal static bool Stand(out Vector3 spot)
        {
            spot = Vector3.zero;
            if (Net_ == null) return false;
            var t = Net_.transform;
            var at = t.position + Vector3.up * 0.6f + t.forward * 1.75f;
            if (!Physics.Raycast(at, Vector3.down, out var hit, 8f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) return false;
            spot = hit.point;
            return true;
        }

        /// <summary>Host: whether this pegasus should go and eat.</summary>
        internal static bool Wants(Pegasus p, out Vector3 spot)
        {
            spot = Vector3.zero;
            var sor = StartOfRound.Instance;
            return Up && Hay > 0.004f && p.Data != null && !p.Data.Wild && !p.Dying && p.Data.Food < 0.9f && sor.shipHasLanded && !sor.shipIsLeaving
                && Stand(out spot) && Vector3.Distance(p.transform.position, spot) <= Near && !Hazard.Body(spot, 0.3f);
        }

        /// <summary>Host: it eats as much as it needs, if there's that much.</summary>
        internal static void Eat(Pegasus p)
        {
            float eaten = Mathf.Min(Hay, 1f - p.Data.Food);
            if (eaten <= 0f) return;
            p.Data.Food += eaten; Set(Hay - eaten);
            Net.SendHay(); Net.SendInfo(p);
        }

        /// <summary>Host: a player has bought hay at the terminal.</summary>
        internal static void Buy()
        {
            var term = Object.FindObjectOfType<Terminal>();
            var sor = StartOfRound.Instance;
            int price = Plugin.C.HayPrice.Value;
            if (term == null || !sor.shipHasLanded || sor.shipIsLeaving || Hay > 0.995f || term.groupCredits < price) return;
            term.groupCredits -= price;
            term.SyncGroupCreditsClientRpc(term.groupCredits, term.numberOfItemsInDropship);
            if (!Up) Plugin.Log.LogInfo("The first hay was bought, so the haynet is up now");
            Set(1f, true); Net.SendHay();
        }

        // ---------------- the terminal ----------------
        static TerminalNode node;
        internal static TerminalNode Answer(Terminal term)
        {
            var sor = StartOfRound.Instance;
            int price = Plugin.C.HayPrice.Value;
            string text;
            if (!sor.shipHasLanded || sor.shipIsLeaving) text = "You can only buy hay after landing. Any hay left in the haynet disappears when the ship leaves.";
            else if (Hay > 0.995f) text = "The haynet is already full.";
            else if (term.groupCredits < price) text = $"You don't have enough credits. Hay costs ${price}, and you have ${term.groupCredits}.";
            else
            {
                text = (Up ? "The haynet on the outside of the ship is now full." : "A haynet has been hung on the outside of the ship, round the corner from the door, and it's now full.")
                    + $" It cost ${price}.\n\nAny hay left in it disappears when the ship leaves.";
                Net.Act("hay", 0);
            }
            if (node == null) { node = ScriptableObject.CreateInstance<TerminalNode>(); node.name = "PegasusHay"; node.hideFlags = HideFlags.HideAndDontSave; }
            node.clearPreviousText = true; node.maxCharactersToType = 35;
            node.displayText = "\n\n\n" + text + "\n\n";
            return node;
        }

        internal static bool IsHay(string typed)
        {
            var words = new string((typed ?? "").ToLowerInvariant().Where(ch => char.IsLetter(ch) || ch == ' ').ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 1 && words[0] == "hay" || words.Length == 2 && words[0] == "buy" && words[1] == "hay";
        }

        [HarmonyPatch(typeof(Terminal))]
        internal static class TerminalPatches
        {
            [HarmonyPrefix, HarmonyPatch("ParsePlayerSentence"), HarmonyPriority(Priority.High)]
            static bool Buy(Terminal __instance, ref TerminalNode __result)
            {
                if (__instance.currentNode != null && __instance.currentNode.overrideOptions) return true; // it's asking them to confirm something else
                string all = __instance.screenText.text;
                if (__instance.textAdded <= 0 || __instance.textAdded > all.Length || !IsHay(all.Substring(all.Length - __instance.textAdded))) return true;
                __result = Answer(__instance);
                return false;
            }

            /// <summary>Adds hay to the end of the store's list of items.</summary>
            [HarmonyPrefix, HarmonyPatch("TextPostProcess")]
            static void List(ref string modifiedDisplayText)
            {
                const string items = "[buyableItemsList]";
                if (modifiedDisplayText != null && modifiedDisplayText.Contains(items))
                    modifiedDisplayText = modifiedDisplayText.Replace(items, items + $"\n* Hay (fills the haynet)  //  Price: ${Plugin.C.HayPrice.Value}");
            }
        }
    }
}
