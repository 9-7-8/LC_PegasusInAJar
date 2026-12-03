using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>The last part of the self-test, only with --pegasus-rnd: with Company R&D installed too, it lands at the
    /// Company, checks and photographs its research bench, and lets a pegasus out there. Company R&D is only used
    /// through reflection, so the pegasus mod doesn't need it.</summary>
    internal static partial class SelfTest
    {
        static bool WithRnd => Environment.GetCommandLineArgs().Contains("--pegasus-rnd");

        static Type Rnd(string name) => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CompanyRnD")?.GetType("CompanyRnD." + name);

        /// <summary>Asks Company R&D to do something, the way its own menus do.</summary>
        static void Ask(params (string name, object value)[] values)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var type = Rnd("Request") ?? throw new Exception("no Request type");
            var r = Activator.CreateInstance(type, true);
            foreach (var (name, value) in values)
            {
                var f = type.GetField(name, any);
                if (f != null) { f.SetValue(r, value); continue; }
                (type.GetProperty(name, any) ?? throw new Exception("Request has no " + name)).SetValue(r, value);
            }
            var send = Rnd("Net").GetMethods(any).First(m => m.Name == "Send" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == type && m.GetParameters().Skip(1).All(p => p.IsOptional));
            send.Invoke(null, new[] { r }.Concat(send.GetParameters().Skip(1).Select(p => p.DefaultValue)).ToArray());
        }

        static IEnumerator BenchPart()
        {
            var sor = StartOfRound.Instance;
            var me = sor.localPlayerController;
            Check("Company R&D is installed too", () => Rnd("Plugin") != null ? null : "it isn't");
            if (Rnd("Plugin") == null) yield break;
            int company = Array.FindIndex(sor.levels, l => l.sceneName == "CompanyBuilding");
            Check("find the Company", () => company >= 0 ? null : "no CompanyBuilding");
            if (company < 0) yield break;
            yield return new WaitForSecondsRealtime(5f);
            sor.ChangeLevelServerRpc(company, Object.FindObjectOfType<Terminal>().groupCredits);
            yield return new WaitForSecondsRealtime(12f);
            sor.StartGameServerRpc();
            yield return Until(() => sor.shipHasLanded && sor.currentLevelID == company, 150f);
            Check("land at the Company", () => sor.shipHasLanded && sor.currentLevelID == company ? null : "didn't land");
            if (!sor.shipHasLanded) yield break;
            GameObject station = null;
            yield return Until(() => (station = GameObject.Find("CompanyRnD.Station0")) != null, 40f); // only finds it once it's been placed
            Check("the first research station is there", () => station != null ? null : "it never appeared");
            if (station == null) yield break;
            yield return Wait(3f);

            var bench = station.transform.Find("Bench");
            var spot = station.transform.Find("Bench/ScrapSpot");
            Check("bench: it's the new table, with both its materials", () =>
            {
                var mats = bench.GetComponentsInChildren<MeshRenderer>().Where(r => !r.transform.IsChildOf(spot)).SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).ToList();
                return mats.Contains("Bench0") && mats.Contains("Bench1") ? null : "its materials are " + string.Join(", ", mats);
            });
            Check("bench: its materials use the game's shader, and have textures", () =>
                bench.GetComponentsInChildren<MeshRenderer>().Where(r => !r.transform.IsChildOf(spot)).SelectMany(r => r.sharedMaterials)
                    .Select(m => m == null ? "one is missing" : !m.shader.isSupported ? $"{m.name}'s shader doesn't work" : m.GetTexture("_BaseColorMap") == null ? $"{m.name} has no picture" : null).FirstOrDefault(x => x != null));
            var up = bench.up;
            float floor = bench.position.y;
            Check("bench: scrap goes exactly on top, 1 m up", () => Near(spot.position.y - floor, 1f, 0.02f, "height"));
            int solid = sor.collidersAndRoomMaskAndDefault;
            Check("bench: its top is solid, from above", () =>
            {
                foreach (var at in new[] { Vector3.zero, bench.forward * 0.35f, -bench.forward * 0.35f, bench.right * 0.2f })
                {
                    if (!Physics.Raycast(spot.position + at + up * 0.6f, -up, out var h, 2f, solid, QueryTriggerInteraction.Ignore)) return $"nothing at {at}";
                    if (!h.collider.transform.IsChildOf(bench)) return $"at {at} it's {h.collider.name}";
                    if (Mathf.Abs(h.point.y - floor - 1f) > 0.03f) return $"at {at} it's {h.point.y - floor:0.000} m up";
                }
                return null;
            });

            me.isInElevator = false; me.isInHangarShipRoom = false; me.isInsideFactory = false;
            // Stand out of the way, a few metres from the station
            var stand = station.transform.position + station.transform.forward * 5f + station.transform.right * 3f;
            if (Pegasus.Ground(stand, 2f, 6f, out var gh)) me.TeleportPlayer(gh.point);
            yield return Wait(1f);
            Vector3 Middle() => bench.position + Vector3.up * 0.75f;
            float face = station.transform.eulerAngles.y;
            // Through the robot's own front, so nothing is behind the camera but open ground
            // From six sides, because the sun could be behind any of them
            Vector3 Station() => station.transform.position + station.transform.forward * 0.4f + Vector3.up * 1.1f;
            foreach (var turn in new[] { 25f, -25f, 85f, -85f, 140f, -140f })
                yield return Picture($"20-bench-{turn:+0;-0}", Middle, face + turn, 2.4f, 0.8f);
            yield return Picture("21-bench-lit", Middle, face + 35f, 2.2f, 0.8f, true);
            yield return Picture("22-bench-above", Middle, face + 50f, 1.4f, 1.5f);
            yield return Picture("22-bench-above-lit", Middle, face + 50f, 1.4f, 1.5f, true);
            foreach (var turn in new[] { 40f, -40f })
                yield return Picture($"23-station-{turn:+0;-0}", Station, face + turn, 3.8f, 0.7f);
            yield return Picture("23-station-lit", Station, face + 40f, 3.4f, 0.7f, true);

            // A real piece of scrap, let go just above the bench
            var item = sor.allItemsList.itemsList.FirstOrDefault(i => i != null && i.itemName == "Dust pan" && i.spawnPrefab != null);
            Check("find a Dust pan", () => item != null ? null : "there isn't one");
            if (item != null)
            {
                var go = Object.Instantiate(item.spawnPrefab, spot.position + Vector3.up * 0.5f, Quaternion.identity, sor.propsContainer);
                var g = go.GetComponent<GrabbableObject>();
                g.fallTime = 0f;
                go.GetComponent<NetworkObject>().Spawn();
                yield return Wait(3f);
                float rests = g.transform.position.y - floor - g.itemProperties.verticalOffset;
                Note($"the Dust pan rests {rests:0.000} m up");
                Check("bench: dropped scrap lands on top, and doesn't sink in", () => Near(rests, 1f, 0.08f, "height"));
                yield return Picture("24-scrap-on-bench", Middle, face + 50f, 1.6f, 1.1f);
                yield return Picture("24-scrap-on-bench-lit", Middle, face - 50f, 1.6f, 1.1f, true);
                g.NetworkObject.Despawn(true);
                yield return Wait(1f);
            }

            // Then the robot's own work, with the scrap it's researching shown on the bench
            Check("the robot can start research", () => { Ask(("Type", "start"), ("Robot", 0), ("GearId", "v_shovel"), ("Track", "effect"), ("Item", "Dust pan"), ("Value", 10), ("Slot", -1)); return null; });
            yield return Until(() => spot.Find("ScrapVisual") != null, 8f);
            yield return Wait(3f);
            Check("bench: the scrap being researched sits on top", () =>
            {
                var v = spot.Find("ScrapVisual");
                if (v == null) return "nothing is shown";
                var rs = v.GetComponentsInChildren<Renderer>();
                return rs.Length == 0 ? "it's invisible" : Near(rs.Min(r => r.bounds.min.y) - floor, 1f, 0.04f, "its lowest point");
            });
            foreach (var turn in new[] { 55f, -55f, 95f, -95f })
                yield return Picture($"25-robot-working-{turn:+0;-0}", Station, face + turn, 3.1f, 0.6f);
            yield return Picture("26-robot-working-lit", Station, face + 60f, 3f, 0.6f, true);

            // Both mods together: a pegasus at the Company
            var jarGo = Object.Instantiate(Jar.Item.spawnPrefab, me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.5f, Quaternion.identity, sor.propsContainer);
            var jar = jarGo.GetComponent<Jar>();
            jar.fallTime = 0f;
            jarGo.GetComponent<NetworkObject>().Spawn();
            yield return Wait(3f);
            Net.Act("open", jar.NetworkObjectId);
            yield return Wait(2f);
            var p = Pegasus.All.FirstOrDefault();
            Check("with both mods, a pegasus comes out at the Company and can be ridden", () =>
            {
                if (p == null) return "no pegasus";
                Net.Act("ride", p.Id);
                return p.RiderPlayer == me ? null : "couldn't get on";
            });
            if (p != null)
            {
                yield return Wait(1f);
                Net.Act("off", p.Id);
                yield return Wait(1f);
                yield return Picture("27-pegasus-at-the-company", () => p.transform.position + Vector3.up * 1.3f, p.Yaw + 60f, 5.5f, 0.8f);
                var saved = Store.OnDisk();
                GameNetworkManager.Instance.SaveGame(); // what quitting does
                Check("saving during a visit doesn't change the saved pegasi", () => Store.OnDisk() == saved ? null : "it changed");
                yield return StayPart(p, jar, company);
            }
        }

        static IEnumerator Leave()
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            me.TeleportPlayer(sor.playerSpawnPositions[0].position);
            me.isInElevator = true; me.isInHangarShipRoom = true;
            yield return Wait(1f);
            sor.EndGameServerRpc((int)me.playerClientId);
            yield return Until(() => sor.inShipPhase, 90f);
            yield return new WaitForSecondsRealtime(6f);
        }

        static IEnumerator Land(int level)
        {
            var sor = StartOfRound.Instance;
            sor.ChangeLevelServerRpc(level, Object.FindObjectOfType<Terminal>().groupCredits);
            yield return new WaitForSecondsRealtime(12f);
            sor.currentLevel.currentWeather = LevelWeatherType.None;
            sor.StartGameServerRpc();
            yield return Until(() => sor.shipHasLanded && sor.currentLevelID == level, 150f);
            yield return Wait(6f);
        }

        /// <summary>Leaves one pegasus outdoors at the Company and another there in its jar, goes to another moon, then comes back.</summary>
        static IEnumerator StayPart(Pegasus p, Jar jar, int company)
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            int id = p.Data.Id, coat = p.Data.Coat; string name = p.Data.Name;
            yield return Wait(1f); // its home catches up with where its jar is
            var home = jar.transform.position;
            Check("at the Company: its home is exactly where its jar is", () => Near(Vector3.Distance(p.Home, home), 0f, 0.01f, "distance"));
            Check("its empty jar remembers whose home it is", () => jar.GetItemDataToSave() == -(id + 1) ? null : $"it saves {jar.GetItemDataToSave()}, and the pegasus is {id}");

            var go2 = Object.Instantiate(Jar.Item.spawnPrefab, home + Vector3.right * 1.5f + Vector3.up * 0.5f, Quaternion.identity, sor.propsContainer);
            var full = go2.GetComponent<Jar>();
            full.fallTime = 0f;
            go2.GetComponent<NetworkObject>().Spawn();
            yield return Wait(3f);
            int id2 = full.Peg, coat2 = Store.Get(id2).Coat; string name2 = Store.Get(id2).Name;
            Check("a second jar has a different pegasus", () => id2 > 0 && id2 != id ? null : $"{id2} and {id}");

            // saddlebags with something in one, some hunger, and hay left over
            p.Data.Bags = 3; p.Data.Food = 0.6f; p.Data.Health = 0.8f;
            Check("at the Company, it can't graze, so it gets hungry", () => Near(Care.FoodRate(p) * 60f, -0.02f, 0.0001f, "each minute"));
            Haynet.Set(0.7f);
            Stand(p, home + Vector3.forward * 2.5f); // it may have wandered off
            GoOutdoors(me, Beside(p, 2f));
            var packed = Spawn<GrabbableObject>(Any(i => i.isScrap && !i.twoHanded), Beside(p, 2f), 47);
            string packedName = packed.itemProperties.itemName;
            yield return Wait(0.7f);
            Net.Act("load", p.Id, packed.NetworkObjectId);
            yield return Wait(0.8f);
            Check("at the Company: an item goes in its bags", () => p.Packed.Contains(packed) ? null : Bags(p));

            yield return Leave();
            float foodLeft = Store.Get(id).Food, healthLeft = Store.Get(id).Health;
            Check("hay left in the haynet disappears when the ship leaves", () => Near(Haynet.Hay, 0f, 0.0001f, "hay"));
            Check("after leaving the Company, no pegasus is outdoors, but it's remembered", () =>
                !sor.inShipPhase ? "the ship didn't leave" : Pegasus.All.Count > 0 ? "one is still outdoors"
                : !Store.All.TryGetValue(id, out var d) ? "it's been forgotten" : !d.Stays ? "it isn't marked as staying" : null);
            GameNetworkManager.Instance.SaveGame();
            Check("saving in orbit keeps both of them, the one outdoors and the one in a jar", () => !Store.All.ContainsKey(id) ? "lost the one outdoors" : !Store.All.ContainsKey(id2) ? "lost the one in the jar" : null);
            Store.Load();
            Check("both are still there, unchanged, after loading the save again", () =>
                Store.All.TryGetValue(id, out var a) && a.Stays && a.Coat == coat && a.Name == name && Store.All.TryGetValue(id2, out var b) && b.Coat == coat2 && b.Name == name2 ? null : "something changed");

            yield return Land(Array.FindIndex(sor.levels, l => l.sceneName == "Level1Experimentation"));
            Check("it doesn't follow you to another moon", () => !sor.shipHasLanded ? "didn't land" : Pegasus.All.Count > 0 ? "it's here" : Store.All.ContainsKey(id) ? null : "it's been forgotten");
            yield return Leave();

            yield return Land(company);
            yield return Until(() => Pegasus.All.Count > 0, 10f);
            Check("back at the Company: it's still there, and it's the same one", () =>
            {
                if (!sor.shipHasLanded || sor.currentLevelID != company) return "didn't land";
                if (Pegasus.All.Count != 1) return $"{Pegasus.All.Count} are outdoors";
                var d = Pegasus.All[0].Data;
                return d.Id == id && d.Coat == coat && d.Name == name ? null : $"it's {d.Name}, number {d.Id}";
            });
            var again = Pegasus.All.FirstOrDefault();
            Note($"stay: food {foodLeft:0.000} and health {healthLeft:0.000} when the ship left, and {again?.Data.Food:0.000} and {again?.Data.Health:0.000} soon after landing again");
            Check("its saddlebags are still on, and it didn't get hungry while you were away", () => again == null ? "no pegasus" : again.Data.Bags != 3 || again.Anim.Bags.Count != 3 ? Bags(again)
                : Near(again.Data.Food, foodLeft, 0.02f, "food") ?? Near(again.Data.Health, healthLeft, 0.02f, "health"));
            var kept = Object.FindObjectsOfType<GrabbableObject>().Where(g => g.itemProperties.itemName == packedName && g.scrapValue == 47).ToList();
            Check("Company R&D kept what was in its bags, on the ground by it, and only once", () => kept.Count != 1 ? $"{kept.Count} of them" : !kept[0].grabbable || kept[0].isInShipRoom ? "it can't be picked up there"
                : Vector3.Distance(kept[0].transform.position, home) > 60f ? $"{Vector3.Distance(kept[0].transform.position, home):0} m away" : null);
            var jars = Object.FindObjectsOfType<Jar>();
            Check("both jars are back, one empty and one full", () => jars.Length == 2 && jars.Count(j => j.Peg == -1) == 1 && jars.Count(j => j.Peg == id2) == 1 ? null : string.Join(", ", jars.Select(j => j.Peg)));
            Check("the one in the jar is the same one too", () => Store.All.TryGetValue(id2, out var d) && d.Coat == coat2 && d.Name == name2 ? null : "it changed");
            var own = jars.FirstOrDefault(j => j.HomeOf == id);
            Check("it has its own jar again", () => own == null ? "no jar is its home" : again == null ? "no pegasus" : again.JarId != own.NetworkObjectId ? "it's linked to a different jar" : null);
            if (again == null || own == null) yield break;
            Check("its jar is where it was left", () => Near(Vector3.Distance(own.transform.position, home), 0f, 0.3f, "distance"));
            Check("its home is still exactly where its jar is", () => Near(Vector3.Distance(again.Home, own.transform.position), 0f, 0.01f, "distance"));
            me.isInElevator = false; me.isInHangarShipRoom = false; me.isInsideFactory = false;
            if (Pegasus.Ground(home + Vector3.forward * 2.5f, 2f, 6f, out var h)) me.TeleportPlayer(h.point);
            again.Mind.ReturnAt = Time.time; int returns = again.Mind.Returns;
            yield return Until(() => again.Mind.Returns > returns, 60f);
            Check("it goes back exactly to its jar, as before", () => again.Mind.Returns > returns ? Near(Vector3.Distance(again.transform.position, own.transform.position), 0f, 0.01f, "distance") : "it didn't get there");
            yield return Picture("28-still-there", () => again.transform.position + Vector3.up * 1.3f, again.Yaw + 60f, 5.5f, 0.8f);
            me.TeleportPlayer(again.transform.position + again.transform.right * 2f);
            yield return Wait(0.5f);
            Check("it can still be ridden", () => { Net.Act("ride", again.Id); return again.RiderPlayer == me ? null : "couldn't get on"; });
            yield return Wait(1f);
            Net.Act("off", again.Id);
            yield return Wait(1f);
            me.TeleportPlayer(again.transform.position + again.transform.right * 2f);
            yield return Wait(0.5f);
            Net.Act("close", own.NetworkObjectId, again.Id);
            yield return Wait(1f);
            Check("it goes back in its jar, which then isn't waiting for it", () => Pegasus.All.Count > 0 ? "still outdoors" : own.Peg != id ? $"the jar holds {own.Peg}" : own.HomeOf != 0 || Store.Get(id).Stays ? "it's still marked as staying" : null);

            // A copy can't be made, even if an old save has the same pegasus in another jar
            var go3 = Object.Instantiate(Jar.Item.spawnPrefab, home + Vector3.right * 3f + Vector3.up * 0.5f, Quaternion.identity, sor.propsContainer);
            var copy = go3.GetComponent<Jar>();
            copy.fallTime = 0f; copy.LoadItemSaveData(id);
            go3.GetComponent<NetworkObject>().Spawn();
            yield return Wait(2.5f);
            Check("the same pegasus can't be in two jars", () => Object.FindObjectsOfType<Jar>().Count(j => j.Peg == id) == 1 ? null : $"it's in {Object.FindObjectsOfType<Jar>().Count(j => j.Peg == id)}");
        }
    }
}
