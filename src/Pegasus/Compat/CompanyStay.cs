using System.Linq;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>With Company R&D, things left at the Company stay there, and so do pegasi. One left outdoors is there, by
    /// its jar, the next time you land. Company R&D keeps the jars itself, including what's in them; this keeps the
    /// pegasi's details. Without Company R&D, or on any other moon, they're left behind for good.</summary>
    internal static class CompanyStay
    {
        const string Guid = "nine78.companyrnd", Scene = "CompanyBuilding";
        static bool back;            // they've been put back this visit
        static float since = -1f;

        static bool Installed => Chainloader.PluginInfos.ContainsKey(Guid);

        /// <summary>Things left here will be kept (the same rule as Company R&D's own).</summary>
        internal static bool Here => Installed && StartOfRound.Instance?.currentLevel != null && StartOfRound.Instance.currentLevel.sceneName == Scene;

        /// <summary>Company R&D's own setting for what's stored there when you're fired.</summary>
        static bool KeptWhenFired
        {
            get
            {
                if (!Installed) return false;
                var c = Chainloader.PluginInfos[Guid].Instance?.Config;
                return c == null || !c.TryGetEntry<bool>("Getting fired", "KeepScrap", out var e) || e.Value;
            }
        }

        /// <summary>Host: remember these. Pegasi outdoors will be put back; jars are put back by Company R&D.</summary>
        internal static void Remember()
        {
            foreach (var p in Pegasus.All.Where(p => p != null && p.Data != null && !p.Dead && !p.Dying && p.Net_ != null && p.Net_.IsSpawned))
            {
                var at = p.Home != Vector3.zero ? p.Home : p.transform.position;
                p.Data.Stays = true; p.Data.X = at.x; p.Data.Y = at.y; p.Data.Z = at.z; p.Data.Yaw = p.Yaw; p.Data.Stamina = p.Stamina;
            }
            // the same jars Company R&D keeps
            foreach (var j in Object.FindObjectsOfType<Jar>())
                if (j.Peg > 0 && !j.isHeld && !j.isPocketed && !j.isInShipRoom && !j.isInElevator && !j.deactivated) Store.Get(j.Peg).Kept = true;
        }

        /// <summary>Host, every frame: puts them back soon after the Company has loaded (Company R&D's items go first).</summary>
        internal static void Tick()
        {
            var sor = StartOfRound.Instance;
            if (!Net.IsHost || sor == null || sor.inShipPhase || !Here || !SceneManager.GetSceneByName(Scene).isLoaded) { back = false; since = -1f; return; }
            if (back) return;
            if (since < 0f) since = Time.time;
            if (Time.time - since < 3.5f) return;
            back = true;
            var jars = Object.FindObjectsOfType<Jar>();
            foreach (var d in Store.All.Values.Where(d => d.Stays).ToList())
            {
                d.Stays = false;
                // There's only ever one of each. If it's somehow in a jar or outdoors already, that's the one.
                if (jars.Any(j => j.Peg == d.Id) || Pegasus.All.Any(p => p.Data?.Id == d.Id) || Object.FindObjectsOfType<Figurine>().Any(f => f.Peg == d.Id)) continue;
                var at = new Vector3(d.X, d.Y, d.Z);
                if (Pegasus.Ground(at, 2f, 4f, out var hit)) at.y = hit.point.y;
                var jar = jars.FirstOrDefault(j => j.HomeOf == d.Id);
                if (jar != null) jar.isInFactory = false; // items that have just been put back count as indoors
                Net.LetOut(d, at, d.Yaw, jar);
                Plugin.Log.LogInfo($"{d.Name} is still at the Company{(jar != null ? ", with its jar" : "")}");
            }
        }

        [HarmonyPatch(typeof(StartOfRound), "playersFiredGameOver")]
        internal static class FiredPatch
        {
            static void Prefix()
            {
                if (!Net.IsHost || KeptWhenFired) return;
                foreach (var id in Store.All.Values.Where(d => d.Stays || d.Kept).Select(d => d.Id).ToList()) Store.All.Remove(id);
                Store.Save();
            }
        }
    }
}
