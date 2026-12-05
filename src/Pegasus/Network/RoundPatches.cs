using System.Linq;
using HarmonyLib;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    [HarmonyPatch]
    internal static class RoundPatches
    {
        [HarmonyPatch(typeof(StartOfRound), "Awake"), HarmonyPrefix]
        static void Early() { Pegasus.All.Clear(); if (Net.IsHost) Store.Load(); } // before the ship's items load

        [HarmonyPatch(typeof(StartOfRound), "Start"), HarmonyPostfix]
        static void Begin() { Net.Init(); Jar.Borrow(); Haynet.Make(); }

        [HarmonyPatch(typeof(StartOfRound), "OnShipLandedMiscEvents"), HarmonyPostfix]
        static void Landed() { Area.Work(); Hazard.Forget(); Wild.Landed(); }

        /// <summary>The ship starts to take off (every game runs this; ShipLeaveAutomatically goes through it too): pegasi inside it
        /// become figurines before it moves.</summary>
        [HarmonyPatch(typeof(StartOfRound), "ShipLeave"), HarmonyPostfix]
        static void TakingOff() { Net.LeftFrom = StartOfRound.Instance.elevatorTransform.position; Figurine.TakeOff(); }

        [HarmonyPatch(typeof(StartOfRound), "ShipHasLeft"), HarmonyPostfix]
        static void Left() { Haynet.Set(0f); if (Net.IsHost) Net.SendHay(); Net.LeaveBehind(); } // this happens on every game

        // Being fired doesn't take the haynet down: once hay has been bought, it stays for good (her answer, 2026-12-05).
        // Its hay has already gone when the ship left, and the game's reset after firing keeps our save key.

        /// <summary>Before the game clears what was left outside, so the jars are still there to look at.</summary>
        [HarmonyPatch(typeof(RoundManager), "DespawnPropsAtEndOfRound"), HarmonyPrefix]
        static void Cleared() => Net.LeaveBehind();

        [HarmonyPatch(typeof(GameNetworkManager), "SaveGame"), HarmonyPrefix]
        static void Saving()
        {
            if (!Net.IsHost || StartOfRound.Instance == null) return;
            // The game only saves the ship's items in orbit, and Company R&D only saves its stored items then too. Saving during a
            // visit could put pegasi out of step with their jars. After a crash, or quitting, they all go back to the last save.
            if (!StartOfRound.Instance.inShipPhase) return;
            // Only pegasi in a jar or a figurine on the ship, or kept at the Company, can still exist now
            var jarred = Object.FindObjectsOfType<Jar>().Where(j => j.Peg > 0).Select(j => j.Peg)
                .Concat(Object.FindObjectsOfType<Figurine>().Where(f => f.Peg > 0 && !f.deactivated).Select(f => f.Peg)).ToList();
            foreach (var d in Store.All.Values.ToList())
                if (jarred.Contains(d.Id)) d.Stays = d.Kept = false;
                else if (!d.Stays && !d.Kept) Store.All.Remove(d.Id);
            Store.Save();
            Haynet.Save();
        }
    }
}
