using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Lightning. It never targets the saddlebags. In stormy weather, it can strike the pegasus if its rider is
    /// carrying metal scrap, or there's some in its bags. Metal things that aren't scrap don't count. This uses the game's own
    /// targets, warning and timing. An item in a bag is at the middle of the pegasus's back, so that's where it strikes.</summary>
    internal static class Storm
    {
        /// <summary>The pegasus that lightning would hit if it struck this item, and whether the item is in its bags.</summary>
        internal static Pegasus Target(GrabbableObject item, out bool packed)
        {
            packed = false;
            if (item == null) return null;
            var p = Cargo.HolderOf(item);
            if (p != null) { packed = true; return p; }
            return item.isHeld && item.playerHeldBy != null ? Pegasus.RiddenBy(item.playerHeldBy) : null;
        }

        /// <summary>Metal that isn't scrap never makes it a target, so if that's in a bag, it's as if it wasn't there.</summary>
        internal static bool Ignored(GrabbableObject item) => Target(item, out bool packed) != null && packed && !item.itemProperties.isScrap;

        static GrabbableObject aimed;     // what the game last aimed at
        internal const float Hits = 3.5f; // how close to the middle of its back a strike has to land

        /// <summary>Host: lightning aimed at this item has really struck here. If there's something above it, like a roof or a
        /// cliff, the game strikes that instead, and the pegasus is safe.</summary>
        internal static void Struck(GrabbableObject item, Vector3 at)
        {
            var p = Target(item, out _);
            if (p == null || !item.itemProperties.isScrap || Vector3.Distance(at, p.Pack.position) > Hits) return;
            Plugin.Log.LogInfo($"Lightning struck {p.Data?.Name ?? "a pegasus"}, because of {item.itemProperties.itemName}");
            Care.Hurt(p, Plugin.C.LightningDamage.Value / 100f);
            CoronerSupport.Struck(at);
        }

        [HarmonyPatch(typeof(StormyWeather))]
        internal static class Patches
        {
            /// <summary>Host: it forgets its target as it strikes, so this remembers it.</summary>
            [HarmonyPrefix, HarmonyPatch("Update")]
            static void Before(StormyWeather __instance) { if (__instance.targetingMetalObject != null) aimed = __instance.targetingMetalObject; }

            [HarmonyPostfix, HarmonyPatch("Update")]
            static void After(StormyWeather __instance)
            {
                if (Net.IsHost && __instance.targetingMetalObject != null && Ignored(__instance.targetingMetalObject)) __instance.targetingMetalObject = null;
            }

            /// <summary>The last step of a strike, so it's only called for real ones, and with the place it really struck.</summary>
            [HarmonyPostfix, HarmonyPatch("PlayThunderEffects")]
            static void Strike(StormyWeather __instance, Vector3 strikePosition, AudioSource audio)
            {
                if (!Net.IsHost || audio != __instance.targetedStrikeAudio || aimed == null) return;
                var item = aimed; aimed = null;
                Struck(item, strikePosition);
            }

            /// <summary>Everyone: the item is hidden in a bag, so this is the only warning its rider or anyone nearby would get.</summary>
            [HarmonyPostfix, HarmonyPatch("SetStaticElectricityWarning")]
            static void Warn(StormyWeather __instance)
            {
                var p = Target(__instance.setStaticGrabbableObject, out bool packed);
                var me = Pegasus.Local;
                if (p == null || me == null || !packed) return;
                if (Pegasus.RiddenBy(me) == p || Vector3.Distance(me.transform.position, p.transform.position) < 30f) Hud.Say("Lightning is about to strike the pegasus! Take the metal scrap out of its bags!");
            }
        }
    }

    /// <summary>The kidnapper fox pulls players towards it, which can't work while something is keeping them on a pegasus.
    /// So it pulls them off, like every other monster that grabs players.</summary>
    internal static class Fox
    {
        static float lookAt;
        static BushWolfEnemy[] foxes = new BushWolfEnemy[0];

        /// <summary>Host: whether a fox is pulling this player.</summary>
        internal static bool Has(PlayerControllerB p)
        {
            if (Time.time > lookAt) { lookAt = Time.time + 2f; foxes = Object.FindObjectsOfType<BushWolfEnemy>(); }
            foreach (var f in foxes) if (f != null && f.draggingPlayer && f.targetPlayer == p) return true;
            return false;
        }
    }
}
