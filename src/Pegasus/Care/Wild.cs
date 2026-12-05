using System;
using System.Globalization;
using System.Linq;
using GameNetcodeStuff;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>What a wild pegasus is doing with someone on its back. The host decides as soon as they jump on.</summary>
    internal enum Breaking { No, Tames, Throws }

    /// <summary>Wild pegasi, and taming them.</summary>
    internal static class Wild
    {
        internal const float BuckSeconds = 2.5f;   // how long it bucks before anything else happens
        internal const float LastBuck = 1.2f;      // and again at the top, before it throws its rider
        internal const float BailHeight = 5f;      // below this, its rider can jump off early
        internal const float Rest = 15f;           // how long until someone can jump on again
        internal const float ClimbSpeed = 5.5f;

        // ---------------- finding them ----------------
        /// <summary>How risky this moon is, from 0 (D, the safest) to 1 (S+++). Moons that use something else are in the middle.</summary>
        internal static float Risk(string level)
        {
            var steps = new[] { "D", "C", "B", "A", "S", "S+", "S++", "S+++" };
            int i = Array.IndexOf(steps, (level ?? "").Trim().ToUpperInvariant());
            return i < 0 ? 0.5f : i / (float)(steps.Length - 1);
        }

        static string Letters(string s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetter).ToArray());

        /// <summary>The chance of a wild one on this moon today, in per cent. "moons" is the MoonChances setting.</summary>
        internal static float Chance(string planet, string risk, string moons, float safest, float riskiest)
        {
            foreach (var part in (moons ?? "").Split(','))
            {
                int colon = part.LastIndexOf(':');
                if (colon < 1) continue;
                string name = Letters(part.Substring(0, colon));
                if (name.Length > 0 && name == Letters(planet) && float.TryParse(part.Substring(colon + 1).Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out float pc))
                    return Mathf.Clamp(pc, 0f, 100f);
            }
            return Mathf.Lerp(safest, riskiest, Risk(risk));
        }

        /// <summary>Host, once the ship has landed: there may be one, and never more than one a day.</summary>
        internal static void Landed()
        {
            if (!Net.IsHost || Care.AtCompany) return;
            var level = StartOfRound.Instance.currentLevel;
            if (level == null || Pegasus.All.Any(p => p != null && p.Data != null && p.Data.Wild)) return;
            float chance = Chance(level.PlanetName, level.riskLevel, Plugin.C.MoonChances.Value, Plugin.C.WildSafest.Value, Plugin.C.WildRiskiest.Value);
            bool one = UnityEngine.Random.value * 100f < chance;
            Plugin.Log.LogInfo($"Wild pegasus on {level.PlanetName} (risk {level.riskLevel}): {chance:0.#}% chance, {(one ? "there's one" : "none today")}");
            if (one) Appear();
        }

        /// <summary>Host: puts a wild one at one of the moon's outdoor monster points, away from the ship and any hazards. Null if it doesn't have any with room.</summary>
        internal static Pegasus Appear()
        {
            int solid = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
            var points = GameObject.FindGameObjectsWithTag("OutsideAINode").Select(g => g.transform.position)
                .OrderBy(p => Vector3.Distance(p, Area.Ship) < 50f ? 1 : 0).ThenBy(_ => UnityEngine.Random.value);
            foreach (var point in points)
            {
                if (!Pegasus.Ground(point, 2f, 4f, out var hit) || hit.normal.y < 0.85f || !Hazard.Safe(hit.point)) continue;
                if (Physics.CheckCapsule(hit.point + Vector3.up * 1.6f, hit.point + Vector3.up * 2.6f, 1.2f, solid, QueryTriggerInteraction.Ignore)) continue;
                var data = Store.New(); data.Wild = true;
                return Net.LetOut(data, hit.point, UnityEngine.Random.Range(0f, 360f), null);
            }
            return null;
        }

        // ---------------- taming ----------------
        /// <summary>The chance that the next try tames it (0 to 1).</summary>
        internal static float TameChance(int tries) => Mathf.Clamp01((Plugin.C.TameChance.Value + Plugin.C.TameBonus.Value * tries) / 100f);

        /// <summary>Whether a throw with this roll (0 to 1) kills: ThrowDeathChance, 10% by default.</summary>
        internal static bool Kills(float deathRoll) => deathRoll * 100f < Plugin.C.ThrowDeath.Value;

        /// <summary>Host: someone has jumped on. "roll" decides taming; "deathRoll" (0 to 1, random if left out) decides whether a
        /// throw kills (her ask, 2026-12-05: ThrowDeathChance, 10% by default). Both are rolled here, once, and sent to everyone.</summary>
        internal static void JumpedOn(Pegasus p, PlayerControllerB who, float roll, float deathRoll = -1f)
        {
            float top = UnityEngine.Random.Range(Mathf.Min(Plugin.C.ThrowMin.Value, Plugin.C.ThrowMax.Value), Mathf.Max(Plugin.C.ThrowMin.Value, Plugin.C.ThrowMax.Value));
            var what = roll < TameChance(p.Data.Tries) ? Breaking.Tames : Breaking.Throws;
            if (deathRoll < 0f) deathRoll = UnityEngine.Random.value;
            p.Deadly = what == Breaking.Throws && Kills(deathRoll);
            if (what == Breaking.Throws) Plugin.Log.LogInfo($"A wild pegasus will throw its rider; the fall {(p.Deadly ? "will kill" : "won't kill")} ({Plugin.C.ThrowDeath.Value:0.#}% chance)");
            p.SetBreak(what, top);
            p.MountedAt = p.transform.position; // nobody is on it yet, so the host is the one moving it, and this is where it really is
            p.SetRider((int)who.playerClientId);
            Net.SendInfo(p);
        }

        /// <summary>Host: it's tame now, so it has a name. If someone is on it, they're riding it normally.</summary>
        internal static void Tame(Pegasus p)
        {
            p.Data.Wild = false; p.Data.Tries = 0; p.SetBreak(Breaking.No, 0f);
            Plugin.Log.LogInfo($"{p.Data.Name} is tame now");
            Net.SendInfo(p);
        }

        /// <summary>Host: its rider comes off wherever they are, and falls. "thrown" counts as a try. Jumping off early doesn't, so
        /// that can't be used to raise the chance safely.</summary>
        internal static void OffInTheAir(Pegasus p, bool thrown)
        {
            if (thrown) p.Data.Tries++;
            p.SetBreak(Breaking.No, 0f); p.RestUntil = Time.time + Rest;
            p.Fall = true; p.Thrown = thrown;
            p.SetRider(-1);
            Net.SendInfo(p);
            p.Fall = p.Thrown = p.Deadly = false;
            GoBack(p);
        }

        /// <summary>Host: after a try that didn't tame it, it flies back to where that ride began and stays around there, so it
        /// can be found and tried again (her ask, 2026-12-04: it had seemed to disappear).</summary>
        internal static void GoBack(Pegasus p)
        {
            if (p.MountedAt == Vector3.zero || p.Data == null || !p.Data.Wild || p.Dead || p.Dying || p.Rider >= 0) return;
            var at = p.MountedAt; p.MountedAt = Vector3.zero;
            if (Pegasus.Ground(at, 1f, 4f, out var hit)) at = hit.point;
            p.Home = at;
            p.Mind.GoHome(p);
            Plugin.Log.LogInfo($"A wild pegasus is going back to where its ride began, {Vector3.Distance(p.transform.position, at):0} m away");
        }

        /// <summary>Host, every frame.</summary>
        internal static void Tick(Pegasus p)
        {
            if (p.Break == Breaking.No) return;
            if (p.Rider < 0) { p.SetBreak(Breaking.No, 0f); p.RestUntil = Time.time + Rest; Net.SendInfo(p); GoBack(p); return; }
            if (p.Break == Breaking.Tames && Time.time > p.BreakSince + BuckSeconds + 1f) Tame(p);
            else if (p.Break == Breaking.Throws && Time.time > p.BreakSince + 25f) OffInTheAir(p, true); // in case its rider's game never says
        }

        /// <summary>How far it is above the ground right below it (m). If there isn't any ground, it's how far it has climbed.</summary>
        internal static float Above(Pegasus p) =>
            Physics.Raycast(p.transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 250f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)
                ? hit.distance - 0.3f : p.transform.position.y - p.BreakFrom;

        /// <summary>On its rider's game, instead of their controls: it bucks, and if it isn't going to be tamed, it climbs, bucks again and throws them.</summary>
        internal static void Steer(Pegasus p, float dt)
        {
            float t = Time.time - p.BreakSince;
            if (!p.BreakStarted) { p.BreakStarted = true; p.BreakFrom = p.transform.position.y; }
            if (p.Break == Breaking.Tames || t < BuckSeconds)
            {
                // it spins one way, then the other
                p.Yaw += Mathf.Sin(t * 3.5f) * 110f * dt;
                p.Drive(Vector3.zero, 8f, 8f, dt);
                return;
            }
            if (p.BuckAgain > 0f)
            {
                p.Yaw += 160f * dt;
                p.Drive(Vector3.zero, 8f, 8f, dt);
                if (Time.time > p.BuckAgain + LastBuck && !p.SaidThrown) { p.SaidThrown = true; Net.Act("thrown", p.Id); }
                return;
            }
            if (!p.Air) p.TakeOff(ClimbSpeed);
            p.Yaw += 50f * dt;
            p.Drive(Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.forward * 5f + Vector3.up * ClimbSpeed, 8f, 8f, dt);
            // high enough above what they'd land on, or it can't get any higher
            if (Above(p) >= p.BreakTop || t > BuckSeconds + 14f) p.BuckAgain = Time.time;
        }

        internal static bool CanBail(Pegasus p) => p.Break != Breaking.No && (!p.Air || Pegasus.Ground(p.transform.position, 0.5f, BailHeight, out _));
    }
}
