using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>A pegasus by itself stays out of water, quicksand, deadly places and off edges. First with made-up hazards on
    /// Assurance, then with the real ones on March and Adamance. (--pegasus-hazards, from tools/selftest.sh plain hazards.)</summary>
    internal static partial class SelfTest
    {
        static bool Hazards => HasFlag("--pegasus-hazards");

        static IEnumerator HazardRun()
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            foreach (var scene in new[] { "Level2Assurance", "Level4March", "Level10Adamance" })
            {
                int moon = Array.FindIndex(sor.levels, l => l.sceneName == scene);
                Check($"hazards: find {scene}", () => moon >= 0 ? null : "it isn't there");
                if (moon < 0) continue;
                yield return Land(moon);
                Check($"hazards: land on {scene}", () => sor.shipHasLanded && sor.currentLevelID == moon ? null : "didn't land");
                if (!sor.shipHasLanded || sor.currentLevelID != moon) yield break;
                foreach (var e in Object.FindObjectsOfType<EnemyAI>()) if (e.IsSpawned) e.NetworkObject.Despawn(true);
                RoundManager.Instance.currentLevel.maxOutsideEnemyPowerCount = 0; RoundManager.Instance.currentLevel.maxDaytimeEnemyPowerCount = 0;
                Hazard.Forget();
                int water = Object.FindObjectsOfType<QuicksandTrigger>().Count(q => q.isWater && !q.isInsideWater), sand = Object.FindObjectsOfType<QuicksandTrigger>().Count(q => !q.isWater);
                Note($"{scene}: {Hazard.Count} hazard areas ({water} water, {sand} quicksand, {Object.FindObjectsOfType<KillLocalPlayer>().Length} that kill, {Object.FindObjectsOfType<OutOfBoundsTrigger>().Length} out of bounds, counting any that don't apply)");

                var spot = scene == "Level2Assurance" ? OpenSpotAway() : OpenSpot();
                GoOutdoors(me, spot);
                yield return Wait(1f);
                var jar = MakeJar(me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.5f, sor.propsContainer, false);
                yield return Wait(3f);
                Net.Act("open", jar.NetworkObjectId);
                yield return Wait(1.5f);
                var p = Pegasus.All.FirstOrDefault(x => x.JarId == jar.NetworkObjectId);
                Check($"{scene}: a pegasus to test with", () => p != null ? null : "none");
                if (p == null) yield break;
                if (scene == "Level2Assurance") yield return MadeUpHazards(p, me, jar, spot);
                else yield return RealHazards(scene, p, me, jar);
                if (p != null && p.Net_ != null && p.Net_.IsSpawned) p.Net_.Despawn(true);
                if (jar != null && jar.IsSpawned) jar.NetworkObject.Despawn(true);
                yield return Leave();
                Check($"hazards: leave {scene}", () => sor.inShipPhase ? null : "didn't leave");
            }
            Check("no Pegasus errors in the log", () => errors.Count == 0 ? null : string.Join(" || ", errors));
        }

        static GameObject Pool(Vector3 middle, Vector3 size)
        {
            var g = new GameObject("PegasusTestWater") { layer = LayerMask.NameToLayer("Triggers") };
            g.transform.position = middle;
            var box = g.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = size;
            var q = g.AddComponent<QuicksandTrigger>(); q.isWater = true;
            Physics.SyncTransforms(); Hazard.Forget();
            return g;
        }

        /// <summary>Puts a jar here, as if a player had put it down.</summary>
        static IEnumerator PutJar(Pegasus p, Jar jar, Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 8f, Cargo.ItemMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            MoveJar(jar, StartOfRound.Instance.propsContainer, at);
            jar.isInFactory = jar.isInShipRoom = jar.isInElevator = false;
            yield return Wait(0.6f);
        }

        /// <summary>Lets it wander for this long, without long stops, and says how it went. It should never be in a hazard.</summary>
        static IEnumerator Roam(Pegasus p, float seconds, string where)
        {
            float moved = 0f, inside = 0f, nothing = 0f, far = 0f; int trips = 0; var last = p.transform.position; var before = Mind.Doing.Wait; string bad = "";
            float waited = 0f;
            for (float end = Time.time + seconds; Time.time < end;)
            {
                yield return null;
                var pos = p.transform.position;
                moved += Vector3.Distance(pos, last); last = pos;
                far = Mathf.Max(far, Vector3.Distance(pos, p.Home));
                if (p.Mind.Now == Mind.Doing.Go && before != Mind.Doing.Go) trips++;
                waited = p.Mind.Now == Mind.Doing.Wait ? waited + Time.deltaTime : 0f;
                if (waited > 0.7f && p.Vel.magnitude < 0.1f) { p.Mind.Hurry(); waited = 0f; }
                before = p.Mind.Now;
                if (Hazard.Body(pos, 0f)) { inside += Time.deltaTime; if (bad.Length < 200) bad += $" {pos:F1}"; }
                if (!Hazard.GroundBelow(pos, out _)) nothing += Time.deltaTime;
            }
            Note($"{where}: {seconds:0} s of wandering: {trips} trips, {moved:0} m, at most {far:0.0} m from its jar; {inside:0.0} s in a hazard, {nothing:0.0} s with no safe ground below");
            Check($"{where}: it wanders, but never into a hazard or over nothing", () => trips < 3 || moved < 20f ? "it hardly went anywhere, so this doesn't mean anything" : inside > 0f ? $"{inside:0.00} s in one:{bad}" : nothing > 0f ? $"{nothing:0.00} s over nothing" : null);
            Check($"{where}: it stays within 40 m of its jar", () => far <= Plugin.C.Wander.Value + 0.05f ? null : $"{far:0.0} m");
        }

        /// <summary>Picks lots of places. None can be in a hazard. The same random places without the checks have to include
        /// some that are, or this wouldn't prove anything.</summary>
        static void Picks(Vector3 centre, string where, bool needBad)
        {
            int good = 0, wrong = 0, unchecked_ = 0, bad = 0;
            float r = Plugin.C.Wander.Value;
            for (int i = 0; i < 500; i++)
            {
                var at = Mind.Pick(centre, centre, r, out bool hover);
                if (at.HasValue) { good++; if (Hazard.Body(at.Value, 0.5f) || !Hazard.GroundBelow(at.Value + Vector3.up * 0.5f, out _)) wrong++; }
                // what it used to do
                var raw = centre + UnityEngine.Random.insideUnitSphere * (r * 0.85f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(raw, out var hit, 12f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                unchecked_++;
                if (Hazard.Body(hit.position, 0f) || !Hazard.GroundBelow(hit.position + Vector3.up * 0.5f, out _)) bad++;
            }
            Note($"{where}: {good} of 500 tries found somewhere, and {wrong} of those were in a hazard. Without the checks, {bad} of {unchecked_} places on the ground would have been");
            Check($"{where}: it never picks somewhere in a hazard", () => good < 20 ? $"only {good} places, so this doesn't mean anything" : wrong > 0 ? $"{wrong} of {good}" : null);
            if (needBad) Check($"{where}: without the checks, it would have picked some, so this test means something", () => bad > 0 ? null : "none");
        }

        static IEnumerator MadeUpHazards(Pegasus p, PlayerControllerB me, Jar jar, Vector3 spot)
        {
            const string W = "made-up";
            yield return PutJar(p, jar, spot);
            Stand(p, spot);
            Check($"{W}: the test spot is safe to start with", () => Hazard.Safe(spot) ? null : "it isn't");

            // Water on one side, and a deadly place on the other
            var pool = Pool(spot + Vector3.right * 22f, new Vector3(30f, 40f, 80f));
            var pit = new GameObject("PegasusTestPit") { layer = LayerMask.NameToLayer("Triggers") };
            pit.transform.position = spot + Vector3.left * 24f;
            var box = pit.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(30f, 40f, 80f);
            pit.AddComponent<KillLocalPlayer>();
            Physics.SyncTransforms(); Hazard.Forget();
            Check($"{W}: water and deadly places are both found", () => Hazard.Inside(pool.transform.position, 0f) && Hazard.Inside(pit.transform.position, 0f) && !Hazard.Body(spot, 0f) ? null : "they aren't");
            Check($"{W}: past the edge of the map isn't safe", () => Hazard.Safe(new Vector3(Area.Max.x + 20f, spot.y, spot.z)) || Hazard.SafeAir(new Vector3(Area.Max.x + 20f, spot.y + 6f, spot.z)) ? "it is" : null);
            Picks(spot, W, true);
            yield return Roam(p, 60f, W);
            Object.DestroyImmediate(pit); Object.DestroyImmediate(pool); Hazard.Forget();

            // It's left standing in water
            Stand(p, spot);
            pool = Pool(p.transform.position, new Vector3(16f, 3f, 16f));
            bool wet = Hazard.Body(p.transform.position, 0f); float began = Time.time;
            yield return Until(() => !Hazard.Body(p.transform.position, 0f), 15f);
            Note($"{W}: it got out of the water in {Time.time - began:0.0} s");
            Check($"{W}: if it's in water, it gets out", () => !wet ? "it wasn't in it" : Hazard.Body(p.transform.position, 0f) ? "it's still in it" : null);
            yield return Until(() => p.Mind.Now == Mind.Doing.Wait && !p.Air, 20f);
            Check($"{W}: then it's somewhere safe", () => Hazard.Body(p.transform.position, 0.3f) ? "it isn't" : null);

            // Its jar is under water: it goes right above it, and follows the water up
            p.Mind.ReturnAt = Time.time; int returns = p.Mind.Returns;
            yield return Until(() => p.Mind.Returns > returns, 60f);
            float top = pool.transform.position.y + 1.5f;
            Vector3 Off() => p.transform.position - jar.transform.position;
            Note($"{W}: with its jar under water, it's {Flat(Off()):0.000} m to the side, {p.transform.position.y - top:0.00} m above the water, in the air {p.Air}");
            Check($"{W}: if its jar is under water, it hovers right above it instead", () => p.Mind.Returns == returns ? "it didn't get there" : !p.Mind.HoverHome || !p.Air ? "it isn't hovering" : Near(Flat(Off()), 0f, 0.02f, "to the side")
                ?? Near(p.transform.position.y - top, Hazard.Above, 0.1f, "above the water") ?? (Hazard.Body(p.transform.position, 0f) ? "it's in the water" : null));
            pool.transform.position += Vector3.up * 1.5f; Physics.SyncTransforms();
            yield return Wait(2f);
            Check($"{W}: if the water rises, it goes up too", () => Near(p.transform.position.y - (top + 1.5f), Hazard.Above, 0.1f, "above the water"));
            Object.DestroyImmediate(pool); Hazard.Forget();
            p.Mind.ReturnAt = Time.time; returns = p.Mind.Returns;
            yield return Until(() => p.Mind.Returns > returns, 60f);
            yield return Wait(0.3f);
            Check($"{W}: once the water's gone, it goes back exactly to its jar", () => p.Mind.Returns == returns ? "it didn't get there" : p.Air || p.Mind.HoverHome ? "it's still hovering" : Near(Off().magnitude, 0f, 0.01f, "distance"));

            // Its rider gets off while it's moving fast towards water
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            yield return Mount(p, me);
            pool = Pool(p.transform.position + Vector3.forward * 16f, new Vector3(30f, 30f, 20f));
            Riding.Pretend = null;
            p.Yaw = 0f; p.Vel = Vector3.forward * 9f;
            p.SetRider(-1); Net.SendInfo(p);
            bool went = false; float nearest = 99f;
            p.Vel = Vector3.forward * 9f;
            for (float end = Time.time + 1.8f; Time.time < end;) { yield return null; went |= Hazard.Body(p.transform.position, 0f); nearest = Mathf.Min(nearest, pool.transform.position.z - 10f - p.transform.position.z); }
            Note($"{W}: going 9 m/s towards water 6 m away when its rider got off, it came within {nearest:0.0} m of it");
            Check($"{W}: it doesn't slide into water when its rider gets off", () => went ? "it did" : null);
            Object.DestroyImmediate(pool); Hazard.Forget();
            yield return Wait(0.5f);
        }

        /// <summary>Puts its jar as close to real water (or quicksand) as it's safe to, then lets it wander there.</summary>
        static IEnumerator RealHazards(string scene, Pegasus p, PlayerControllerB me, Jar jar)
        {
            var places = new List<(Vector3 at, float far)>();
            foreach (var q in Object.FindObjectsOfType<QuicksandTrigger>().Where(q => !q.isInsideWater))
                foreach (var c in q.GetComponents<Collider>().Where(c => c.isTrigger && c.enabled))
                {
                    var b = c.bounds;
                    for (int i = 0; i < 60; i++)
                    {
                        var at = new Vector3(UnityEngine.Random.Range(b.min.x - 12f, b.max.x + 12f), b.max.y, UnityEngine.Random.Range(b.min.z - 12f, b.max.z + 12f));
                        if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 8f, UnityEngine.AI.NavMesh.AllAreas) || !Hazard.Safe(hit.position)) continue;
                        float far = Mathf.Sqrt(b.SqrDistance(hit.position));
                        if (far < 15f) places.Add((hit.position, far));
                    }
                }
            Check($"{scene}: there's somewhere safe close to water or quicksand to test", () => places.Count > 0 ? null : "there isn't");
            if (places.Count == 0) yield break;
            // the one whose surroundings have the most hazards
            int Wet(Vector3 c) { int n = 0; for (int i = 0; i < 60; i++) { var raw = c + UnityEngine.Random.insideUnitSphere * 30f; if (UnityEngine.AI.NavMesh.SamplePosition(raw, out var h, 12f, UnityEngine.AI.NavMesh.AllAreas) && Hazard.Body(h.position, 0f)) n++; } return n; }
            var best = places.OrderBy(_ => UnityEngine.Random.value).Take(25).OrderByDescending(x => Wet(x.at)).First();
            Note($"{scene}: testing at {best.at:F1}, {best.far:0.0} m from water or quicksand, {Vector3.Distance(best.at, Area.Ship):0} m from the ship");
            GoOutdoors(me, best.at);
            yield return PutJar(p, jar, best.at);
            Stand(p, best.at);
            yield return Wait(0.5f);
            Picks(best.at, scene, true);
            yield return Picture($"31-{scene}", () => best.at + Vector3.up * 1.5f, 30f, 14f, 6f);
            yield return Roam(p, 75f, scene);
            p.Mind.ReturnAt = Time.time; int returns = p.Mind.Returns;
            yield return Until(() => p.Mind.Returns > returns, 60f);
            Check($"{scene}: it still goes back exactly to its jar", () => p.Mind.Returns == returns ? "it didn't get there" : Near(Vector3.Distance(p.transform.position, jar.transform.position), 0f, 0.01f, "distance"));
        }
    }
}
