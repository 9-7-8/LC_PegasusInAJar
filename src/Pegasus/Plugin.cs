using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>A pegasus you keep in a jar and ride outdoors.
    /// The host decides who rides, what's in each jar and what's saved. Whoever is riding moves the pegasus; otherwise the host does.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.elitemastereric.coroner", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("evaisa.lethallib")]
    [BepInDependency("nine78.companyrnd", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.pegasusinajar", Name = "Pegasus in a Jar", Version = "0.1.3";
        internal static ManualLogSource Log;
        internal static Cfg C;

        void Awake()
        {
            Log = Logger;
            C = new Cfg(Config);
            LethalConfigSupport.TryRegister(Config, "A rideable pegasus kept in a jar. Prices need a restart.", Logger);
            CoronerSupport.Setup();
            Model.Load();
            Pegasus.Register();
            Jar.Register();
            Figurine.Register();
            Saddlebag.Register();
            Carrot.Register();
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            var runner = new GameObject("Pegasus.Runner");
            DontDestroyOnLoad(runner);
            runner.hideFlags = HideFlags.HideAndDontSave;
            var hud = runner.AddComponent<Hud>();
#if DEBUG // the self-test is only in Debug builds (tools/selftest.sh); release builds have no test code
            SelfTest.Start(hud); // only with --pegasus-selftest
#endif
            Log.LogInfo($"{Name} {Version} loaded");
        }
    }
}
