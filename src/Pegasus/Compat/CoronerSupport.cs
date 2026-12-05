using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Coroner support (soft dependency): deaths a pegasus causes get their own line on the performance report.
    /// The lines themselves ship in BepInEx/config/EliteMasterEric-Coroner/Strings_en-us_pegasusinajar.xml.
    /// Only the NoInlining methods touch Coroner's types, and only when Coroner is installed.
    /// Each player's own game decides, because KillPlayer runs there; Coroner shares the cause with everyone.</summary>
    internal static class CoronerSupport
    {
        internal const string Guid = "com.elitemastereric.coroner";
        internal const string Taming = "DeathPegasusTaming", FellOff = "DeathPegasusFellOff", Lightning = "DeathPegasusLightning";
        const float FallWindow = 15f, StrikeWindow = 3f, StrikeRange = 12f;

        static bool? present;
        static bool registered;
        static float leftAt = -100f, struckAt = -100f;
        static bool leftWild;
        static Vector3 struckWhere;

        internal static bool Present => present ??= Chainloader.PluginInfos.ContainsKey(Guid);

        internal static void Setup()
        {
            if (!Present) return;
            try { Register(); registered = true; }
            catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't set up Coroner's death lines: " + e.Message); }
        }

        /// <summary>This game's player just came off a pegasus in the air (thrown, let off while it was being tamed, or
        /// fallen off a tame one).</summary>
        internal static void LeftInTheAir(Pegasus p) { leftAt = Time.time; leftWild = p != null && p.Data != null && p.Data.Wild; }

        /// <summary>Lightning has just struck a pegasus here.</summary>
        internal static void Struck(Vector3 at) { struckAt = Time.time; struckWhere = at; }

        static string CauseFor(PlayerControllerB player, CauseOfDeath cause)
        {
            if (cause == CauseOfDeath.Gravity && Time.time - leftAt < FallWindow) return leftWild ? Taming : FellOff;
            if ((cause == CauseOfDeath.Blast || cause == CauseOfDeath.Electrocution || cause == CauseOfDeath.Burning)
                && Time.time - struckAt < StrikeWindow && Vector3.Distance(player.transform.position, struckWhere) < StrikeRange) return Lightning;
            return null;
        }

        /// <summary>Our causes as Coroner built them, by key. Held as object so this class never needs Coroner's types
        /// unless Coroner is installed. Registering a key twice makes Coroner log an error and hand back a cause it doesn't
        /// know, so each key is registered once here and reused for every death.</summary>
        static readonly System.Collections.Generic.Dictionary<string, object> causes = new System.Collections.Generic.Dictionary<string, object>();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Register()
        {
            foreach (var key in new[] { Taming, FellOff, Lightning })
                if (Coroner.API.IsRegistered(key))
                    Plugin.Log.LogWarning($"Coroner already has a death line with this name (another copy of this mod?), so its deaths won't get ours: {key}");
                else causes[key] = Coroner.API.Register(key);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Tell(PlayerControllerB player, string key)
        {
            if (causes.TryGetValue(key, out var cause)) Coroner.API.SetCauseOfDeath(player, (Coroner.AdvancedCauseOfDeath)cause);
        }

        [HarmonyPatch(typeof(PlayerControllerB))]
        internal static class Patches
        {
            /// <summary>Before the game kills this game's own player: if a pegasus was behind it, say so to Coroner.</summary>
            [HarmonyPrefix, HarmonyPatch("KillPlayer")]
            static void Before(PlayerControllerB __instance, CauseOfDeath causeOfDeath)
            {
                if (!registered || __instance != Pegasus.Local || __instance.isPlayerDead) return;
                var key = CauseFor(__instance, causeOfDeath);
                if (key == null) return;
                try { Tell(__instance, key); }
                catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't tell Coroner how a player died: " + e.Message); }
            }
        }
    }
}
