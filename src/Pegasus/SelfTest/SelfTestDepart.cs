using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>Really leaving a moon with PutAwayWhenLeaving on, while someone is riding, with more pegasi than jars. Then
    /// being fired. (--pegasus-depart, from tools/selftest.sh plain depart, without Company R&D.)</summary>
    internal static partial class SelfTest
    {
        static bool Depart => HasFlag("--pegasus-depart");

        static IEnumerator DepartRun()
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            Check("depart: PutAwayWhenLeaving is off by default", () => (bool)Plugin.C.PutAway.DefaultValue ? "it's on" : null);
            Plugin.C.PutAway.ConfigFile.SaveOnConfigSet = false; // only for this run, not in the profile's settings file
            Plugin.C.PutAway.Value = true;
            int moon = Array.FindIndex(sor.levels, l => l.sceneName == "Level1Experimentation");
            sor.levels[moon].currentWeather = LevelWeatherType.None;
            if (sor.currentLevelID != moon) { sor.ChangeLevelServerRpc(moon, Object.FindObjectOfType<Terminal>().groupCredits); yield return new WaitForSecondsRealtime(12f); }
            sor.StartGameServerRpc();
            yield return Until(() => sor.shipHasLanded, 150f);
            yield return Wait(5f);
            Check("depart: land", () => sor.shipHasLanded ? null : "didn't land");
            if (failed > 0) yield break;
            foreach (var e in Object.FindObjectsOfType<EnemyAI>()) if (e.IsSpawned) e.NetworkObject.Despawn(true);
            RoundManager.Instance.currentLevel.maxOutsideEnemyPowerCount = 0; RoundManager.Instance.currentLevel.maxDaytimeEnemyPowerCount = 0;

            // three pegasi outdoors: one whose own jar goes in the ship, one to ride near the ship, and one further away
            var spot = OpenSpot();
            var jars = new Jar[3]; var ids = new int[3];
            for (int n = 0; n < 3; n++)
            {
                GoOutdoors(me, spot + Vector3.right * n * 1.5f);
                yield return Wait(1f);
                jars[n] = MakeJar(me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.5f, sor.propsContainer, false);
                yield return Wait(3f);
                ids[n] = jars[n].Peg;
                Net.Act("open", jars[n].NetworkObjectId);
                yield return Wait(1f);
            }
            var shipSpot = sor.elevatorTransform.position + sor.elevatorTransform.rotation * new Vector3(-1f, 0.5f, -5f);
            MoveJar(jars[0], sor.elevatorTransform, shipSpot);
            jars[0].isInShipRoom = jars[0].isInElevator = true;
            var spare = Object.Instantiate(Jar.Item.spawnPrefab, shipSpot + Vector3.right * 0.6f, Quaternion.identity, sor.elevatorTransform).GetComponent<Jar>();
            spare.fallTime = 0f; spare.LoadItemSaveData(-1); // empty, as if it came from a save
            spare.isInShipRoom = spare.isInElevator = true; spare.scrapPersistedThroughRounds = true;
            spare.NetworkObject.Spawn();
            yield return Wait(3f);
            Pegasus Peg(int n) => Pegasus.All.FirstOrDefault(p => p != null && p.Data?.Id == ids[n]);
            Check("depart: three different pegasi are outdoors, and there are two empty jars in the ship", () => ids.Distinct().Count() == 3 && ids.All(i => i > 0) && Pegasus.All.Count == 3 && jars[0].HomeOf == ids[0]
                && Object.FindObjectsOfType<Jar>().Count(j => j.isInShipRoom && j.Peg == -1) == 2 ? null : $"ids {string.Join(", ", ids)}; {Pegasus.All.Count} outdoors; {Object.FindObjectsOfType<Jar>().Count(j => j.isInShipRoom && j.Peg == -1)} empty in the ship");
            if (failed > 0) yield break;
            var names = ids.Select(i => Store.Get(i).Name).ToArray(); var coats = ids.Select(i => Store.Get(i).Coat).ToArray();

            // ride the second one. It's the nearest to the ship except for the one that has its own jar
            var ship = sor.elevatorTransform.position;
            var ridden = Peg(1); var far = Peg(2);
            far.Mind.ReturnAt = ridden.Mind.ReturnAt = Time.time + 1000f;
            Riding.Pretend = () => default;
            ridden.SetRider((int)me.playerClientId); Net.SendInfo(ridden);
            yield return Wait(1f);
            Check("depart: the player is riding", () => ridden.RiderPlayer == me ? null : "they aren't");
            sor.EndGameServerRpc((int)me.playerClientId);
            // keep the far one far away until the ship goes. It wanders by itself, so its place can't be left to chance
            var farAt = ship + (far.transform.position - ship).normalized * 80f;
            float nearest = 0f, furthest = 0f;
            for (float end = Time.realtimeSinceStartup + 90f; Time.realtimeSinceStartup < end && !sor.inShipPhase;)
            {
                if (far != null && far.Net_ != null && far.Net_.IsSpawned) { far.Place(farAt); far.Vel = Vector3.zero; furthest = Vector3.Distance(far.transform.position, ship); }
                if (ridden != null && ridden.Net_ != null && ridden.Net_.IsSpawned) nearest = Vector3.Distance(ridden.transform.position, ship);
                yield return null;
            }
            Riding.Pretend = null;
            yield return new WaitForSecondsRealtime(8f);
            Note($"depart: last seen, the ridden one was {nearest:0} m from the ship, and the far one {furthest:0} m");
            Check("depart: the ship left", () => sor.inShipPhase ? null : "it didn't");
            Check("depart: the ridden one really was nearer", () => nearest < furthest ? null : $"{nearest:0} m and {furthest:0} m, so the next checks don't mean anything");
            var own = Object.FindObjectsOfType<Jar>().FirstOrDefault(j => j.Peg == ids[0]);
            var other = Object.FindObjectsOfType<Jar>().FirstOrDefault(j => j.Peg == ids[1]);
            Check("depart: the first one is in its own jar", () => own == null ? "it isn't in a jar" : own == jars[0] ? null : "it's in a different jar");
            Check("depart: the ridden one is in the spare jar", () => other == null ? "it isn't in a jar" : other == spare ? null : "it's in a different jar");
            Check("depart: the furthest one was left behind for good", () => Store.All.ContainsKey(ids[2]) || Object.FindObjectsOfType<Jar>().Any(j => j.Peg == ids[2]) ? "it's still here" : null);
            Check("depart: none are outdoors, and only the ship's two jars are left", () => Pegasus.All.Count == 0 && Object.FindObjectsOfType<Jar>().Length == 2 ? null : $"{Pegasus.All.Count} outdoors, {Object.FindObjectsOfType<Jar>().Length} jars");
            Check("depart: the names and coats haven't changed", () => Enumerable.Range(0, 2).All(n => Store.All.TryGetValue(ids[n], out var d) && d.Name == names[n] && d.Coat == coats[n]) ? null : "they have");
            Check("depart: the rider can move again, and isn't riding", () => me.disableMoveInput ? "can't move" : Pegasus.RiddenBy(me) != null ? "still riding" : null);
            Check("depart: the save has just those two", () =>
            {
                var saved = Store.OnDisk();
                return saved.Contains($"\"Id\":{ids[0]},") && saved.Contains($"\"Id\":{ids[1]},") && !saved.Contains($"\"Id\":{ids[2]},") ? null : saved;
            });
            if (failed > 0) yield break;

            Haynet.Set(0f, true); GameNetworkManager.Instance.SaveGame(); // as if hay had been bought on an earlier day
            Check("depart: once hay has been bought, the haynet stays up, and that's saved", () => Haynet.Net_.activeSelf && ES3.Load(Haynet.SaveKey, GameNetworkManager.Instance.currentSaveFileName, false) ? null : "it isn't");

            // being fired, using the game's own way to eject the crew: the ship's items are lost, so the pegasi go too
            TimeOfDay.Instance.timeUntilDeadline = TimeOfDay.Instance.totalTime * TimeOfDay.Instance.quotaVariables.deadlineDaysAmount;
            TimeOfDay.Instance.UpdateProfitQuotaCurrentTime();
            sor.ManuallyEjectPlayersServerRpc();
            yield return new WaitForSecondsRealtime(3f);
            Check("fired: it has started", () => sor.firingPlayersCutsceneRunning ? null : "it hasn't");
            for (float t = 0; t < 90f && (sor.firingPlayersCutsceneRunning || !sor.inShipPhase); t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
            yield return new WaitForSecondsRealtime(8f);
            Check("fired: it has finished", () => !sor.firingPlayersCutsceneRunning && sor.inShipPhase ? null : "it's still going");
            Check("fired: the jars in the ship are lost", () => Object.FindObjectsOfType<Jar>().Length == 0 ? null : $"{Object.FindObjectsOfType<Jar>().Length} left");
            GameNetworkManager.Instance.SaveGame(); // what quitting in orbit does
            Check("fired: so are their pegasi, after saving", () => Store.All.Count == 0 && Pegasus.All.Count == 0 && !Store.OnDisk().Contains("\"Id\":") ? null : $"{Store.All.Count} known, {Pegasus.All.Count} outdoors; saved: {Store.OnDisk()}");
            Check("fired: the haynet comes down, and that's saved", () => !Haynet.Up && !Haynet.Net_.activeSelf && !ES3.Load(Haynet.SaveKey, GameNetworkManager.Instance.currentSaveFileName, true) ? null : $"up {Haynet.Up}");
            var fresh = MakeJar(shipSpot, sor.elevatorTransform, true);
            yield return Wait(3f);
            Check("fired: a new jar gets a new pegasus", () => fresh.Peg > 0 && Store.All.Count == 1 && !string.IsNullOrEmpty(Store.Get(fresh.Peg).Name) ? null : $"it holds {fresh.Peg}, and {Store.All.Count} are known");
            Check("no Pegasus errors in the log", () => errors.Count == 0 ? null : errors[0]);
        }
    }
}
