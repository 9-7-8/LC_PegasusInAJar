using System;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>Hunger and health. The host keeps both and tells everyone. They're from 0 to 1, and for food, 1 is full.
    /// Nothing changes in the jar, or while a pegasus is staying at the Company.</summary>
    internal static class Care
    {
        internal const float HeavyPounds = 200f; // riding with this much makes it hungry twice as fast

        internal static bool AtCompany => StartOfRound.Instance?.currentLevel != null && StartOfRound.Instance.currentLevel.sceneName == "CompanyBuilding";

        /// <summary>How long a whole trip can last, in real seconds: from landing to midnight.</summary>
        internal static float TripSeconds
        {
            get
            {
                var t = TimeOfDay.Instance;
                if (t == null || t.totalTime <= 0f || t.globalTimeSpeedMultiplier <= 0f) return 700f;
                return Mathf.Clamp((t.totalTime - 100f) / t.globalTimeSpeedMultiplier, 60f, 7200f); // each day starts at 100
            }
        }

        /// <summary>How fast its food changes right now (each second, with 1 being all of it). Wild ones don't get hungry.</summary>
        internal static float FoodRate(Pegasus p)
        {
            if (p.Data == null || p.Data.Wild || p.Dead) return 0f;
            var c = Plugin.C;
            if (p.Rider >= 0)
            {
                var r = p.RiderPlayer;
                float pounds = Cargo.Pounds(p) + (r != null ? Mathf.Max(0f, r.carryWeight - 1f) * 105f : 0f);
                return -c.RidingHunger.Value / 100f / 60f * (1f + pounds / HeavyPounds);
            }
            if (!p.Air && !AtCompany) return c.Grazing.Value / 100f / TripSeconds; // what's left after its normal hunger
            return -c.IdleHunger.Value / 100f / 60f;
        }

        /// <summary>Host, every frame.</summary>
        internal static void Tick(Pegasus p, float dt)
        {
            if (p.Data == null || p.Dead || StartOfRound.Instance.inShipPhase) return;
            p.Data.Food = Mathf.Clamp01(p.Data.Food + FoodRate(p) * dt);
            if (!p.Dying && p.Data.Food > 0.5f) p.Data.Health = Mathf.Clamp01(p.Data.Health + Plugin.C.Healing.Value / 100f / 60f * dt);
            if (p.Data.Food <= 0f && p.Rider >= 0 && !p.Air && p.Break == Breaking.No) { p.SetRider(-1); Net.SendInfo(p); } // too hungry to be ridden
            if (p.Dying && (!p.Air || Time.time > p.DyingSince + 45f)) Die(p);
        }

        /// <summary>Everyone: tells the rider when it's getting hungry.</summary>
        internal static void Warn(Pegasus p, float before, float now)
        {
            if (p.Rider < 0 || p.RiderPlayer != Pegasus.Local) return;
            if (before > 0f && now <= 0f) Hud.Say("It's too hungry to be ridden");
            else if (before > 0.10f && now <= 0.10f) Hud.Say("It's very hungry (10% left)");
            else if (before > 0.25f && now <= 0.25f) Hud.Say("It's getting hungry (25% left)");
        }

        /// <summary>Host: takes off this much health (1 = all of it).</summary>
        internal static void Hurt(Pegasus p, float amount)
        {
            if (p == null || p.Data == null || p.Dead || p.Dying || p.Data.Wild || amount <= 0f) return;
            p.Data.Health = Mathf.Clamp01(p.Data.Health - amount);
            if (p.Data.Health <= 0.0001f)
            {
                // It always lands before it dies, so its rider is safe and its cargo can be reached
                p.Dying = true; p.DyingSince = Time.time;
                if (!p.Air) { Die(p); return; }
            }
            Net.SendInfo(p);
        }

        /// <summary>Host: it's gone for good. Its cargo and its saddlebags are left where it died, and can be used again.</summary>
        static void Die(Pegasus p)
        {
            if (p.Dead) return;
            Plugin.Log.LogInfo($"{p.Data.Name} has died");
            if (p.Rider >= 0) p.SetRider(-1);
            Cargo.DropAll(p);
            int bags = p.Data.Bags;
            p.Data.Bags = 0; p.Data.Health = 0f; p.Dead = true; p.Dying = false; p.Vel = Vector3.zero; p.Air = false;
            Store.All.Remove(p.Data.Id);
            foreach (var j in Object.FindObjectsOfType<Jar>()) if (j.HomeOf == p.Data.Id) j.HomeOf = 0;
            Net.SendInfo(p);
            for (int i = 0; i < bags; i++)
            {
                var at = Cargo.GroundNear(p, i) + Vector3.up * 0.3f;
                var bag = Object.Instantiate(Saddlebag.Item.spawnPrefab, at, Quaternion.identity, StartOfRound.Instance.propsContainer).GetComponent<Saddlebag>();
                bag.fallTime = 0f; bag.isInFactory = false;
                bag.NetworkObject.Spawn();
            }
        }

        // ---------------- hits on the rider also hurt it ----------------
        static bool fromCrew;

        [HarmonyPatch(typeof(PlayerControllerB))]
        internal static class HurtPatches
        {
            [HarmonyPrefix, HarmonyPatch("DamagePlayerFromOtherClientClientRpc")]
            static void Before() => fromCrew = true;
            [HarmonyFinalizer, HarmonyPatch("DamagePlayerFromOtherClientClientRpc")]
            static Exception After(Exception __exception) { fromCrew = false; return __exception; }

            [HarmonyPrefix, HarmonyPatch("DamagePlayer")]
            static void Damage(PlayerControllerB __instance, int damageNumber, out (Pegasus peg, int health) __state)
            {
                var p = __instance == Pegasus.Local && !__instance.isPlayerDead && damageNumber > 0 ? Pegasus.RiddenBy(__instance) : null;
                __state = (p, __instance.health);
            }

            [HarmonyPostfix, HarmonyPatch("DamagePlayer")]
            static void Damaged(PlayerControllerB __instance, int damageNumber, (Pegasus peg, int health) __state)
            {
                if (__state.peg == null || fromCrew && !Plugin.C.CrewCanHurt.Value) return;
                if (__instance.health < __state.health || __instance.isPlayerDead) Net.Act("hurt", __state.peg.Id, (ulong)damageNumber);
            }
        }
    }

    /// <summary>The haynet on the outside of the ship. It's free. You buy its hay at the terminal, and any hay left in it disappears
    /// when the ship leaves. The host decides how much hay there is. Every game makes its own net, because it never moves.</summary>
    internal static class Haynet
    {
        internal const float Tall = 1.15f, Near = 30f, EatSeconds = 1f;
        /// <summary>The top of the net, and which way is away from the hull, from the ship's own point of view. It's round the corner
        /// from the door, on the side without the catwalk. The flat part of the hull there is at z = -9.6 (measured in the game).</summary>
        internal static readonly Vector3 At = new Vector3(-4.1f, 1.35f, -10.1f), Out = Vector3.back;
        internal const float Hull = -9.6f;

        internal static float Hay; // 1 = enough to feed an empty pegasus completely
        internal static GameObject Net_;
        static Transform hay;

        internal static void Make()
        {
            Hay = 0f;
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
            Set(0f);
        }

        static void Bar(Vector3 at, Vector3 size)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(bar.GetComponent<Collider>()); // nothing can bump into any of it
            bar.name = "Hook"; bar.transform.SetParent(Net_.transform, false);
            bar.transform.localPosition = at; bar.transform.localScale = size;
            Shape.Haynet.Paint(Net_.transform);
        }

        /// <summary>Everyone: this much hay is in it now.</summary>
        internal static void Set(float amount)
        {
            Hay = Mathf.Clamp01(amount);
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
            return Hay > 0.004f && p.Data != null && !p.Data.Wild && !p.Dying && p.Data.Food < 0.9f && sor.shipHasLanded && !sor.shipIsLeaving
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
            Set(1f); Net.SendHay();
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
                text = $"The haynet on the outside of the ship is now full. It cost ${price}.\n\nAny hay left in it disappears when the ship leaves.";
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
