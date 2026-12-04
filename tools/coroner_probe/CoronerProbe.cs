// Test-only helper (never shipped): turns the Modpack Builder smoke test's death into a "fell off a pegasus" death, so
// Pegasus in a Jar's Coroner support runs exactly as in play: the pegasus code is told the local player just came off a
// pegasus in the air, and the death becomes a fall (Gravity). Pegasus's own KillPlayer prefix then picks the line and
// tells Coroner. Afterwards it logs what Coroner stored and the text Coroner would put on the performance report.
// Only acts with --pegasus-coroner-probe on the command line, and only on the local player's first death.
using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using GameNetcodeStuff;
using HarmonyLib;

namespace PegasusCoronerProbe
{
    [BepInPlugin("nine78.pegasuscoronerprobe", "Pegasus Coroner probe (test only)", "1.0.0")]
    [BepInDependency("nine78.pegasusinajar")]
    [BepInDependency("com.elitemastereric.coroner")]
    public class Probe : BaseUnityPlugin
    {
        static ManualLogSource log;
        static bool done;

        void Awake()
        {
            log = Logger;
            if (!Environment.GetCommandLineArgs().Contains("--pegasus-coroner-probe")) return;
            var h = new Harmony("nine78.pegasuscoronerprobe");
            var kill = AccessTools.Method(typeof(PlayerControllerB), "KillPlayer");
            h.Patch(kill, prefix: new HarmonyMethod(typeof(Probe), nameof(Before)) { priority = Priority.First },
                          postfix: new HarmonyMethod(typeof(Probe), nameof(After)));
            log.LogInfo("PROBE armed");
        }

        static bool armed;

        static void Before(PlayerControllerB __instance, ref CauseOfDeath causeOfDeath)
        {
            if (done || __instance != StartOfRound.Instance?.localPlayerController || __instance.isPlayerDead) return;
            var cs = AccessTools.TypeByName("PegasusMod.CoronerSupport");
            AccessTools.Method(cs, "LeftInTheAir").Invoke(null, new object[] { null });
            log.LogInfo($"PROBE the local player came off a pegasus in the air; death cause {causeOfDeath} -> Gravity");
            causeOfDeath = CauseOfDeath.Gravity;
            armed = true;
        }

        static void After(PlayerControllerB __instance)
        {
            if (!armed || done) return;
            done = true;
            try
            {
                var api = AccessTools.TypeByName("Coroner.API");
                var get = api.GetMethods(BindingFlags.Public | BindingFlags.Static).First(m => m.Name == "GetCauseOfDeath" && m.GetParameters()[0].ParameterType == typeof(PlayerControllerB));
                object cause = get.Invoke(null, new object[] { __instance });
                string key = cause == null ? "(none)" : (string)AccessTools.Method(cause.GetType(), "GetLanguageTag").Invoke(cause, null);
                var str = api.GetMethods(BindingFlags.Public | BindingFlags.Static).First(m => m.Name == "StringifyCauseOfDeath");
                string text = cause == null ? "(none)" : (string)str.Invoke(null, new[] { cause, null });
                log.LogInfo($"PROBE dead: {__instance.isPlayerDead}; Coroner cause: {key}; report text: {text}");
            }
            catch (Exception e) { log.LogWarning("PROBE couldn't read Coroner's cause: " + e); }
        }
    }
}
