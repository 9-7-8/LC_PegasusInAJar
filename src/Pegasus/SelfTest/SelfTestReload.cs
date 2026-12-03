using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameNetcodeStuff;
using Newtonsoft.Json;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>Pegasi after a real crash, or really quitting, during a visit to the Company (with Company R&D). It takes two
    /// launches (tools/reload_test.sh): --pegasus-reload-crash or --pegasus-reload-quit sets things up, then ends the game and
    /// keeps the throwaway save. --pegasus-reload-check loads it and counts. The game keeps pegasi's details in its save, but
    /// Company R&D keeps the jars left at the Company in its own file, so the two have to match.</summary>
    internal static partial class SelfTest
    {
        static bool HasFlag(string f) => Environment.GetCommandLineArgs().Any(a => a.Equals(f, StringComparison.OrdinalIgnoreCase));
        static bool ReloadCrash => HasFlag("--pegasus-reload-crash");
        static bool ReloadQuit => HasFlag("--pegasus-reload-quit");
        static bool ReloadCheck => HasFlag("--pegasus-reload-check");
        static bool Reload => ReloadCrash || ReloadQuit || ReloadCheck;
        static bool keepSave; // the next launch needs it

        /// <summary>What the check should find. The setup saves it in a file, because the two launches don't share anything else.</summary>
        class Expected { public int ShipId, ShipCoat, OutId, OutCoat; public string ShipName, OutName; public float X, Y, Z; }
        static string ExpectedPath => Path.Combine(BepInEx.Paths.BepInExRootPath, "Pegasus-reload.json");

        /// <summary>Every copy of this pegasus: in jars and outdoors.</summary>
        static string Copies(int id) =>
            $"{Object.FindObjectsOfType<Jar>().Count(j => j.Peg == id && j.isInShipRoom)} in a jar in the ship, {Object.FindObjectsOfType<Jar>().Count(j => j.Peg == id && !j.isInShipRoom)} in a jar outside, {Pegasus.All.Count(p => p != null && p.Data?.Id == id)} outdoors";

        static Jar MakeJar(Vector3 at, Transform parent, bool ship)
        {
            var go = Object.Instantiate(Jar.Item.spawnPrefab, at, Quaternion.identity, parent);
            var jar = go.GetComponent<Jar>();
            jar.fallTime = 0f;
            if (ship) { jar.isInShipRoom = jar.isInElevator = true; jar.scrapPersistedThroughRounds = true; }
            go.GetComponent<NetworkObject>().Spawn();
            return jar;
        }

        /// <summary>Moves a jar, and where it's resting too. Otherwise the game moves it back to its old resting place.</summary>
        static void MoveJar(Jar jar, Transform parent, Vector3 at)
        {
            jar.transform.SetParent(parent, true);
            jar.transform.position = at;
            jar.startFallingPosition = jar.targetFloorPosition = jar.transform.localPosition;
            jar.fallTime = 1f; jar.hasHitGround = true; jar.reachedFloorTarget = true;
        }

        static IEnumerator ReloadRun()
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            Check("Company R&D is installed too", () => Rnd("Plugin") != null ? null : "it isn't");
            int company = Array.FindIndex(sor.levels, l => l.sceneName == "CompanyBuilding");
            Check("find the Company", () => company >= 0 ? null : "no CompanyBuilding");
            if (failed > 0) yield break;
            if (ReloadCheck) { yield return ReloadChecks(company); yield break; }

            // in orbit: the first pegasus, in its jar in the ship
            Check("reload: it's a new save", () => Store.All.Count == 0 && Object.FindObjectsOfType<Jar>().Length == 0 ? null : $"{Store.All.Count} pegasi, {Object.FindObjectsOfType<Jar>().Length} jars");
            if (failed > 0) yield break;
            var shipSpot = sor.elevatorTransform.position + sor.elevatorTransform.rotation * new Vector3(-1f, 0.5f, -5f);
            var shipJar = MakeJar(shipSpot, sor.elevatorTransform, true);
            yield return Wait(3f);
            int shipId = shipJar.Peg;

            // first visit: the second pegasus, outdoors at the Company by its jar
            yield return Land(company);
            var spot = OpenSpot();
            GoOutdoors(me, spot);
            yield return Wait(2f);
            var outJar = MakeJar(me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.5f, sor.propsContainer, false);
            yield return Wait(3f);
            int outId = outJar.Peg;
            Net.Act("open", outJar.NetworkObjectId);
            yield return Wait(2f);
            Check("reload: one in the ship, and a different one outdoors", () => shipId > 0 && outId > 0 && shipId != outId && Copies(shipId) == "1 in a jar in the ship, 0 in a jar outside, 0 outdoors"
                && Copies(outId) == "0 in a jar in the ship, 0 in a jar outside, 1 outdoors" ? null : $"{shipId}: {Copies(shipId)}; {outId}: {Copies(outId)}");
            if (failed > 0) yield break;
            var home = outJar.transform.position;
            var s = Store.Get(shipId); var o = Store.Get(outId);
            File.WriteAllText(ExpectedPath, JsonConvert.SerializeObject(new Expected
            {
                ShipId = shipId, ShipCoat = s.Coat, ShipName = s.Name, OutId = outId, OutCoat = o.Coat, OutName = o.Name, X = home.x, Y = home.y, Z = home.z,
            }));
            yield return Leave();
            yield return Wait(4f); // the game has saved
            Check("reload: both are in the save", () => Store.OnDisk().Contains($"\"Id\":{shipId},") && Store.OnDisk().Contains($"\"Id\":{outId},") ? null : Store.OnDisk());
            var before = Store.OnDisk();

            // second visit: swap them over, which isn't saved
            yield return Land(company);
            yield return Until(() => Pegasus.All.Any(p => p.Data?.Id == outId), 12f);
            var back = Pegasus.All.FirstOrDefault(p => p.Data?.Id == outId);
            outJar = Object.FindObjectsOfType<Jar>().FirstOrDefault(j => j.HomeOf == outId);
            shipJar = Object.FindObjectsOfType<Jar>().FirstOrDefault(j => j.Peg == shipId);
            Check("reload: it's back outdoors with its jar, and the other is in the ship", () => back != null && outJar != null && shipJar != null && shipJar.isInShipRoom ? null
                : $"outdoors {back != null}, its jar {outJar != null}, the ship's jar {shipJar != null}");
            if (failed > 0) yield break;
            // it wanders by itself, so go to where it is each time, as a player would
            string tried = "";
            for (int n = 0; n < 8 && outJar.Peg != outId; n++)
            {
                var beside = back.transform.position + back.transform.right * 1.5f;
                GoOutdoors(me, beside);
                yield return Wait(0.1f);
                float away = Vector3.Distance(me.transform.position, back.transform.position);
                tried += $"{away:0.0} m ({(back.Air ? "in the air" : "on the ground")}); ";
                Net.Act("close", outJar.NetworkObjectId, back.Id);
                yield return Until(() => outJar.Peg == outId, 1f);
                if (outJar.Peg != outId) yield return Wait(1f);
            }
            Note("reload: putting it back in its jar, how far away it was each time: " + tried);
            Check("reload: the one outdoors goes back in its jar", () => outJar.Peg == outId ? null : "it didn't: " + tried);
            if (failed > 0) yield break;
            yield return Wait(1f);
            MoveJar(outJar, sor.elevatorTransform, shipSpot + Vector3.right * 0.5f);
            outJar.isInShipRoom = outJar.isInElevator = true;
            GoOutdoors(me, home + Vector3.back * 2f);
            yield return Wait(1f);
            MoveJar(shipJar, sor.propsContainer, me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.1f);
            shipJar.isInShipRoom = shipJar.isInElevator = false;
            shipJar.isInFactory = false;
            yield return Wait(0.5f);
            Net.Act("open", shipJar.NetworkObjectId);
            yield return Wait(2f);
            Check("reload: swapped over, with one of each", () => Copies(outId) == "1 in a jar in the ship, 0 in a jar outside, 0 outdoors" && Copies(shipId) == "0 in a jar in the ship, 0 in a jar outside, 1 outdoors"
                ? null : $"{outId}: {Copies(outId)}; {shipId}: {Copies(shipId)}; that jar is {Vector3.Distance(shipJar.transform.position, me.transform.position):0.0} m away");
            Check("reload: nothing has been saved since orbit", () => Store.OnDisk() == before ? null : "it has");
            if (failed > 0) yield break;

            keepSave = true;
            if (ReloadCrash)
            {
                WriteResults(); // this ends the test too, so nothing after a wait would happen: crash straight away
                System.Diagnostics.Process.GetCurrentProcess().Kill(); // a real crash: nothing gets to save or tidy up, and only this game is ended
                yield break;
            }
            GameNetworkManager.Instance.Disconnect(); // the same as choosing to leave in the menu
            yield return Until(() => Object.FindObjectOfType<MenuManager>() != null, 30f);
            Check("reload: back at the main menu", () => Object.FindObjectOfType<MenuManager>() != null ? null : "it never came up");
        }

        static IEnumerator ReloadChecks(int company)
        {
            Expected x = null;
            Check("reload: the setup's details are there", () => { x = JsonConvert.DeserializeObject<Expected>(File.ReadAllText(ExpectedPath)); return x != null && x.ShipId > 0 && x.OutId > 0 ? null : "they aren't"; });
            if (x == null) yield break;
            File.Delete(ExpectedPath); // so an old one can't be used by mistake
            bool Same(int id, int coat, string name) => Store.All.TryGetValue(id, out var d) && d.Coat == coat && d.Name == name;
            string Both() => $"the ship's: {Copies(x.ShipId)}; the other: {Copies(x.OutId)}";

            Check("after loading: both have the same names and coats", () => Same(x.ShipId, x.ShipCoat, x.ShipName) && Same(x.OutId, x.OutCoat, x.OutName) ? null : string.Join(", ", Store.All.Values.Select(d => $"{d.Id} {d.Name} {d.Coat}")));
            Check("after loading, in orbit: one is in its jar in the ship, and the other isn't here", () =>
                Copies(x.ShipId) == "1 in a jar in the ship, 0 in a jar outside, 0 outdoors" && Copies(x.OutId) == "0 in a jar in the ship, 0 in a jar outside, 0 outdoors" && Object.FindObjectsOfType<Jar>().Length == 1
                    ? null : $"{Both()}; {Object.FindObjectsOfType<Jar>().Length} jars");
            yield return Land(company);
            yield return Until(() => Pegasus.All.Count > 0, 12f);
            yield return Wait(3f);
            Check("after loading, at the Company: each is back where it was, with one of each", () =>
                Copies(x.ShipId) == "1 in a jar in the ship, 0 in a jar outside, 0 outdoors" && Copies(x.OutId) == "0 in a jar in the ship, 0 in a jar outside, 1 outdoors" ? null : Both());
            var jars = Object.FindObjectsOfType<Jar>();
            var own = jars.FirstOrDefault(j => j.HomeOf == x.OutId);
            Check("after loading: there are two jars, and the empty one is home to the one outdoors", () => jars.Length == 2 && own != null && own.Peg == -1 ? null : string.Join(", ", jars.Select(j => $"holds {j.Peg}, home to {j.HomeOf}")));
            Check("after loading: that jar is where it was left", () => own == null ? "no jar" : Near(Vector3.Distance(own.transform.position, new Vector3(x.X, x.Y, x.Z)), 0f, 0.3f, "distance"));
            yield return Leave();
            yield return Wait(4f);
            Check("after loading, back in orbit: both are still saved, unchanged", () =>
            {
                Store.Load();
                return Same(x.ShipId, x.ShipCoat, x.ShipName) && Same(x.OutId, x.OutCoat, x.OutName) && Store.All.Count == 2 && Store.All[x.OutId].Stays ? null : string.Join(", ", Store.All.Values.Select(d => $"{d.Id} {d.Name} stays {d.Stays}"));
            });
        }

        static void GoOutdoors(PlayerControllerB me, Vector3 at)
        {
            me.isInElevator = false; me.isInHangarShipRoom = false; me.isInsideFactory = false;
            me.TeleportPlayer((Pegasus.Ground(at, 3f, 8f, out var hit) ? hit.point : at) + Vector3.up * 0.1f);
        }

        /// <summary>Open, level ground at the Company, away from the ship and with room for a pegasus.</summary>
        static Vector3 OpenSpot()
        {
            var ship = StartOfRound.Instance.elevatorTransform.position;
            int solid = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
            for (float r = 14f; r < 45f; r += 2f)
                for (float a = 0f; a < 360f; a += 15f)
                {
                    var at = ship + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!Physics.Raycast(at + Vector3.up * 6f, Vector3.down, out var hit, 14f, solid, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.99f) continue;
                    if (Physics.CheckSphere(hit.point + Vector3.up * 3.7f, 3.5f, solid, QueryTriggerInteraction.Ignore)) continue;
                    return hit.point;
                }
            return ship + Vector3.forward * 20f;
        }
    }
}
