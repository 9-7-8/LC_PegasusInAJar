using System;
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
            if (!p.Air && !AtCompany && !p.InShipNow) return c.Grazing.Value / 100f / TripSeconds; // what's left after its normal hunger (no grass in the ship)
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
}
