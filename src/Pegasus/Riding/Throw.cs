using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Landing after a wild pegasus throws you, on your own game. Her rule (2026-12-05): the throw always goes high
    /// enough to hurt, but only ThrowDeathChance (10% by default) kills. The host rolls that once for the ride (Wild.JumpedOn)
    /// and sends it with the throw, so this only carries out what it decided. When the player next hits the ground, the
    /// game's own fall damage is replaced by: a kill if the roll said so, otherwise the game's damage for that fall, at least 30
    /// and at most 80 (the game's worst fall that doesn't kill), and never enough to kill.</summary>
    internal static class Throw
    {
        internal const int Least = 30, Most = 80;
        const float Window = 15f;            // the throw counts for this long, in case they never land (water, a monster)
        static bool pending, deadly;
        static float since;
#if DEBUG
        internal static int LastDamage = int.MinValue; // for the test: what the last landing did (-1 = killed)
#endif

        /// <summary>This game's player has just been thrown off.</summary>
        internal static void Begin(bool kills) { pending = true; deadly = kills; since = Time.time; }

        internal static bool Pending => pending && Time.time - since < Window;

        /// <summary>The damage for a landing: -1 = it kills. "game" is the damage the game itself would have done (0 if none).</summary>
        internal static int Damage(bool kills, int health, int game)
        {
            if (kills) return -1;
            int d = Mathf.Clamp(game, Least, Most);
            return Mathf.Max(0, Mathf.Min(d, health - 1));
        }

        /// <summary>The game's own fall damage for this landing (PlayerControllerB.PlayerHitGroundEffects, v81).</summary>
        internal static int GameDamage(PlayerControllerB p)
        {
            if (!p.takingFallDamage) return 0;
            if (p.fallValueUncapped < -48.5f) return 100;
            if (p.fallValueUncapped < -45f) return 80;
            if (p.fallValueUncapped < -40f) return 50;
            if (p.fallValue < -38f) return 30;
            return 0;
        }

        [HarmonyPatch(typeof(PlayerControllerB), "PlayerHitGroundEffects")]
        internal static class LandPatch
        {
            /// <summary>Before the game hurts the player for landing: if a pegasus threw them, this decides instead.</summary>
            static void Prefix(PlayerControllerB __instance)
            {
                if (!pending || __instance != Pegasus.Local) return;
                if (!Pending || __instance.isPlayerDead) { pending = false; return; }
                pending = false;
                int dmg = Damage(deadly, __instance.health, GameDamage(__instance));
                __instance.takingFallDamage = false; // so the game doesn't add its own
#if DEBUG
                LastDamage = dmg;
#endif
                Plugin.Log.LogInfo(dmg < 0 ? "Thrown by a pegasus: the fall kills" : $"Thrown by a pegasus: the fall does {dmg} damage");
                // the game's own way to hurt a player for a fall, so its sounds, Coroner and other mods see a normal fall
                if (dmg < 0) __instance.DamagePlayer(Mathf.Max(100, __instance.health), true, true, CauseOfDeath.Gravity);
                else if (dmg > 0) __instance.DamagePlayer(dmg, true, true, CauseOfDeath.Gravity, 0, true);
            }
        }
    }
}
