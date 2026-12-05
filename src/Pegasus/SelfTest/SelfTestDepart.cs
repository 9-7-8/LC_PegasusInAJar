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
            Check("depart: PutAwayWhenLeaving is on by default (her ask, 2026-12-05)", () => (bool)Plugin.C.PutAway.DefaultValue ? null : "it's off");
            Plugin.C.PutAway.ConfigFile.SaveOnConfigSet = false; // only for this run, not in the profile's settings file
            Plugin.C.PutAway.Value = true;
            Plugin.C.WildSafest.Value = Plugin.C.WildRiskiest.Value = 0f; // no wild ones to get in the way when it lands again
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

            // a fourth one, inside the ship: it must stay put, and become a figurine when the ship takes off
            var box = sor.shipInnerRoomBounds.bounds;
            var inside = Pegasus.Ground(new Vector3(box.center.x, box.min.y + 1f, box.center.z), 1f, 3f, out var floor) ? floor.point : box.center;
            var d4 = Store.New(); d4.Bags = 2;
            var shipPeg = Net.LetOut(d4, inside, sor.elevatorTransform.eulerAngles.y, null);
            int id4 = d4.Id; string name4 = d4.Name; int coat4 = d4.Coat;
            yield return Wait(1f);
            shipPeg.Mind.ReturnAt = Time.time; shipPeg.Mind.Hurry(); // it would go home, then wander off, if it could
            var startAt = shipPeg.transform.position; float moved = 0f;
            for (float end = Time.time + 8f; Time.time < end;) { moved = Mathf.Max(moved, Vector3.Distance(shipPeg.transform.position, startAt)); yield return null; }
            Check("ship: a pegasus in the ship stays put, even when it's time to wander or go home", () => !shipPeg.InShipNow ? "it isn't in the ship" : !shipPeg.Mind.Parked ? $"it's {shipPeg.Mind.Now}" : moved > 0.5f ? $"it moved {moved:0.00} m" : null);
            Check("ship: it doesn't graze in the ship (no grass), it only gets slowly hungry", () => Care.FoodRate(shipPeg) < 0f ? null : $"food rate {Care.FoodRate(shipPeg)}");
            Check("figurine: the game will save figurines with the ship's items", () => sor.allItemsList.itemsList.Contains(Figurine.Item) ? null : "it isn't in the game's item list");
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
            var fig = Object.FindObjectsOfType<Figurine>().FirstOrDefault(f => f.Peg == id4);
            Check("figurine: the one in the ship took off as a figurine, in the ship, with its coat and bags", () => fig == null ? "no figurine" : !Pegasus.InShip(fig.transform.position) || !fig.isInShipRoom ? "it isn't in the ship"
                : fig.Tiny == null || fig.Tiny.Look == null || fig.Tiny.Look.Number != coat4 ? "a different coat" : !fig.grabbable || !fig.CompareTag("PhysicsProp") ? "it can't be picked up" : fig.GetItemDataToSave() != id4 ? $"it saves {fig.GetItemDataToSave()}" : null);
            if (fig != null) yield return Picture("41-figurine", () => fig.transform.position + Vector3.up * 0.2f, sor.elevatorTransform.eulerAngles.y + 150f, 0.9f, 0.35f, true, 0.5f);
            Check("depart: the save has the two in jars and the figurine", () =>
            {
                var saved = Store.OnDisk();
                return saved.Contains($"\"Id\":{ids[0]},") && saved.Contains($"\"Id\":{ids[1]},") && saved.Contains($"\"Id\":{id4},") && !saved.Contains($"\"Id\":{ids[2]},") ? null : saved;
            });
            if (failed > 0) yield break;

            Check("figurine: after take-off it's lying on the ship's floor, so it can wake", () => fig.NotOnTheFloor);
            // it can be carried (her answer, 2026-12-05): pick it up in orbit and hold it while the ship lands
            yield return Grab(fig);
            Check("figurine: it can be picked up and carried", () => me.currentlyHeldObjectServer == fig && fig.isHeld ? null : $"holding {me.currentlyHeldObjectServer?.itemProperties?.itemName ?? "nothing"}");
            Check("figurine: held, it stands upright", () => fig.Tiny != null && Vector3.Dot(fig.Tiny.transform.up, Vector3.up) > 0.95f ? null : $"its up is {fig.Tiny?.transform.up}");
            yield return Picture("42-figurine-held", () => fig.transform.position, me.transform.eulerAngles.y + 150f, 1.4f, 0.2f, true, 0.5f);

            // landing again: it wakes up only once the ship has landed and stopped moving, and only once it's put down
            sor.StartGameServerRpc();
            yield return Until(() => sor.shipHasLanded && Figurine.ShipStill, 150f);
            yield return Wait(3f);
            Check("figurine: held after landing, it stays a figurine in their hands", () => !sor.shipHasLanded ? "the ship didn't land" : Pegasus.All.Any(x => x != null && x.Data?.Id == id4) ? "it woke up anyway"
                : me.currentlyHeldObjectServer != fig ? "it isn't held any more" : null);
            // then put it away in the cupboard: it wakes in front of it (her answer, 2026-12-05: "Wakes by the cupboard")
            var cup = Object.FindObjectsOfType<PlaceableObjectsSurface>().FirstOrDefault(c => c.parentTo != null && Pegasus.InShip(c.transform.position));
            Check("figurine: there's a cupboard in the ship to put it in", () => cup != null ? null : "none");
            if (failed > 0) yield break;
            var shelf = cup.placeableBounds != null ? cup.placeableBounds.bounds.center : cup.transform.position;
            var dropAt = Figurine.InFrontOf(cup, shelf);
            me.DiscardHeldObject(true, cup.parentTo, cup.parentTo.transform.InverseTransformPoint(shelf), false);
            bool landedAtWake = false, stillAtWake = false; Pegasus woke = null; var shipAt = sor.elevatorTransform.position; float movedLast = 0f;
            for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end && woke == null;)
            {
                movedLast = Vector3.Distance(shipAt, sor.elevatorTransform.position); shipAt = sor.elevatorTransform.position;
                woke = Pegasus.All.FirstOrDefault(x => x != null && x.Data?.Id == id4);
                if (woke != null) { landedAtWake = sor.shipHasLanded && !sor.inShipPhase; stillAtWake = Figurine.ShipStill && movedLast < 0.001f; }
                yield return null;
            }
            yield return Wait(2f);
            Note($"figurine: it woke up {(woke != null ? $"{Time.time - Figurine.LastWake:0.0} s ago" : "never")}");
            Check("figurine: once the ship has landed and stopped, it's a live pegasus again, not before", () => woke == null ? "it never woke up" : !landedAtWake ? "it woke before the ship had landed" : !stillAtWake ? "the ship was still moving" : null);
            Check("figurine: put in the cupboard after landing, it wakes in front of the cupboard: the same pegasus (name, coat, bags), in the ship, and the figurine has gone", () => woke == null ? "none" : woke.Data.Name != name4 || woke.Data.Coat != coat4 || woke.Data.Bags != 2 ? "it's changed"
                : !woke.InShipNow ? "it isn't in the ship" : Flat(woke.transform.position - dropAt) > 2f ? $"it woke {Flat(woke.transform.position - dropAt):0.0} m from the front of the cupboard"
                : cup.placeableBounds != null && cup.placeableBounds.bounds.Contains(woke.transform.position + Vector3.up * 0.5f) ? "it's inside the cupboard" : Object.FindObjectsOfType<Figurine>().Any(f => f.Peg == id4 && f.IsSpawned) ? "the figurine is still there" : null);
            if (woke != null)
            {
                var wokeAt = woke.transform.position;
                yield return Wait(6f);
                Check("figurine: awake in the ship, it stays put", () => woke == null ? "it's gone" : Vector3.Distance(woke.transform.position, wokeAt) > 0.5f ? $"it moved {Vector3.Distance(woke.transform.position, wokeAt):0.0} m" : null);
                Check("ship: it can still be ridden from inside the ship", () => woke == null ? "it's gone" : Riding.CanMount(me, woke) ? null : $"no (player in the ship room: {me.isInHangarShipRoom})");
                if (woke != null && Riding.CanMount(me, woke))
                {
                    yield return Mount(woke, me);
                    Check("ship: riding it in the ship works", () => woke.RiderPlayer == me && me.disableMoveInput ? null : "they aren't riding it");
                    yield return Dismount(woke, me);
                }
            }
            sor.EndGameServerRpc((int)me.playerClientId);
            yield return Until(() => sor.inShipPhase, 90f);
            yield return new WaitForSecondsRealtime(6f);
            Check("figurine: taking off again, it's a figurine again", () => Object.FindObjectsOfType<Figurine>().Count(f => f.Peg == id4) == 1 && !Pegasus.All.Any(x => x != null && x.Data?.Id == id4) ? null : "it isn't");
            if (failed > 0) yield break;

            var again = Object.FindObjectsOfType<Figurine>().FirstOrDefault(f => f.Peg == id4);
            Check("figurine: the second one can be picked up too", () => again != null && again.grabbable && again.OnTheFloor ? null : again == null ? "none" : $"grabbable {again.grabbable}; {again.NotOnTheFloor}");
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
            Check("fired: so is the figurine, like everything else on the ship", () => Object.FindObjectsOfType<Figurine>().Length == 0 ? null : $"{Object.FindObjectsOfType<Figurine>().Length} left");
            GameNetworkManager.Instance.SaveGame(); // what quitting in orbit does
            Check("fired: so are their pegasi, after saving", () => Store.All.Count == 0 && Pegasus.All.Count == 0 && !Store.OnDisk().Contains("\"Id\":") ? null : $"{Store.All.Count} known, {Pegasus.All.Count} outdoors; saved: {Store.OnDisk()}");
            Check("fired: the haynet stays up for good once hay was bought (her answer, 2026-12-05), and that's saved", () => Haynet.Up && Haynet.Net_.activeSelf && Haynet.Hay == 0f && ES3.Load(Haynet.SaveKey, GameNetworkManager.Instance.currentSaveFileName, false) ? null : $"up {Haynet.Up}, showing {Haynet.Net_.activeSelf}, hay {Haynet.Hay}");
            var fresh = MakeJar(shipSpot, sor.elevatorTransform, true);
            yield return Wait(3f);
            Check("fired: a new jar gets a new pegasus", () => fresh.Peg > 0 && Store.All.Count == 1 && !string.IsNullOrEmpty(Store.Get(fresh.Peg).Name) ? null : $"it holds {fresh.Peg}, and {Store.All.Count} are known");
            Check("no Pegasus errors in the log", () => errors.Count == 0 ? null : errors[0]);
        }
    }
}
