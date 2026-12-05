using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>The rest of the features test: saddlebags, food, the haynet, wild pegasi, health, death and lightning.</summary>
    internal static partial class SelfTest
    {
        // ---------------- helpers ----------------
        /// <summary>Looks at an item and picks it up with the game's own grab. Other items are moved out of the way of the
        /// game's check for a moment, so one lying in front isn't picked up instead.</summary>
        static IEnumerator Grab(GrabbableObject g)
        {
            var me = StartOfRound.Instance.localPlayerController;
            if (me.currentlyHeldObjectServer != null && me.currentlyHeldObjectServer != g) { me.DiscardHeldObject(); yield return Wait(1.2f); }
            me.TeleportPlayer(g.transform.position + Vector3.right * 0.8f + Vector3.up * 0.1f);
            yield return Wait(0.4f);
            var off = Object.FindObjectsOfType<GrabbableObject>().Where(o => o != g).SelectMany(o => o.GetComponentsInChildren<Collider>()).Where(c => c.enabled).ToList();
            foreach (var c in off) c.enabled = false;
            var cam = me.gameplayCamera.transform; var was = cam.rotation;
            cam.rotation = Quaternion.LookRotation(g.transform.TransformPoint(g.GetComponent<BoxCollider>().center) - cam.position);
            me.BeginGrabObject();
            cam.rotation = was;
            foreach (var c in off) if (c != null) c.enabled = true;
            yield return Until(() => me.currentlyHeldObjectServer == g && !me.isGrabbingObjectAnimation, 5f);
            yield return Wait(0.3f);
        }

        /// <summary>What the terminal answers when this is typed.</summary>
        static string Typed(string what)
        {
            var t = Object.FindObjectOfType<Terminal>();
            var was = (t.screenText.text, t.textAdded, t.currentNode, t.modifyingText);
            try
            {
                t.modifyingText = true; t.currentNode = null;
                t.screenText.text = "\n" + what; t.textAdded = what.Length;
                return t.ParsePlayerSentence()?.displayText ?? "";
            }
            finally { t.modifyingText = true; t.screenText.text = was.Item1; (_, t.textAdded, t.currentNode, t.modifyingText) = was; }
        }

        static T Spawn<T>(Item item, Vector3 at, int value = 0) where T : GrabbableObject
        {
            var go = Object.Instantiate(item.spawnPrefab, at + Vector3.up * 0.5f, Quaternion.identity, StartOfRound.Instance.propsContainer);
            var g = go.GetComponent<GrabbableObject>();
            g.fallTime = 0f;
            go.GetComponent<NetworkObject>().Spawn();
            if (value > 0) g.SetScrapValue(value);
            return (T)g;
        }

        static Item Any(Func<Item, bool> ok) => StartOfRound.Instance.allItemsList.itemsList.Where(i => i != null && i.spawnPrefab != null && i.spawnPrefab.GetComponent<GrabbableObject>() != null
            && i.spawnPrefab.GetComponent<GrabbableObject>().GetType().Name is string type && (type == "PhysicsProp" || type == "Shovel") && i.spawnPrefab.GetComponent<BoxCollider>() != null).Where(ok).OrderBy(i => i.itemName).FirstOrDefault();

        static Vector3 Beside(Pegasus p, float far) => Pegasus.Ground(p.transform.position + p.transform.right * far, 3f, 6f, out var h) ? h.point : p.transform.position + p.transform.right * far;

        /// <summary>Puts it on the ground here, standing still, without anyone on it.</summary>
        static void Stand(Pegasus p, Vector3 at)
        {
            if (Pegasus.Ground(at, 3f, 8f, out var h)) at = h.point;
            p.Place(at); p.Vel = Vector3.zero; p.Air = false;
            p.Mind.Reset(p); p.Mind.ReturnAt = Time.time + 5000f;
        }

        static string Bags(Pegasus p) => $"{p.Data.Bags} bags, {p.Bagged.Count} on the list, {p.Packed.Count} packed";

        // ---------------- saddlebags ----------------
        static IEnumerator BagPart(Pegasus p, PlayerControllerB me, Jar jar, Vector3 spot, Vector3 light)
        {
            var sor = StartOfRound.Instance; var rm = RoundManager.Instance;
            Check("bags: the store sells saddlebags and carrots, at their prices", () =>
            {
                var list = Object.FindObjectOfType<Terminal>().buyableItemsList;
                return !list.Contains(Saddlebag.Item) || Saddlebag.Item.creditsWorth != 60 ? "no saddlebag for 60" : !list.Contains(Carrot.Item) || Carrot.Item.creditsWorth != 30 ? "no carrot for 30" : null;
            });
            // the jar stays with it, so it can be used here
            GoOutdoors(me, spot); yield return Wait(0.5f);
            Physics.Raycast(spot + Vector3.right * 1.5f + Vector3.up * 2f, Vector3.down, out var jarFloor, 6f, Cargo.ItemMask, QueryTriggerInteraction.Ignore);
            MoveJar(jar, sor.propsContainer, jarFloor.point);
            Stand(p, spot);
            Check("bags: a tame pegasus starts with none", () => p.Data.Bags == 0 && p.Anim.Bags.Count == 0 ? null : Bags(p));

            // one bag is picked up and used the normal way, and the rest are put on by the host
            var bag = Spawn<Saddlebag>(Saddlebag.Item, Beside(p, 2.5f));
            yield return Wait(1.5f);
            yield return Picture("23-saddlebag", () => bag.transform.position + Vector3.up * 0.15f, 30f, 1.1f, 0.5f, true, 0.25f);
            yield return Grab(bag);
            Check("bags: a saddlebag can be picked up", () => me.currentlyHeldObjectServer == bag ? null : "it can't");
            Stand(p, spot);
            if (me.currentlyHeldObjectServer == bag) bag.ItemActivate(true);
            yield return Wait(1.2f);
            Check("bags: using it puts it on, and uses it up", () => p.Data.Bags != 1 ? Bags(p) : bag != null ? "it's still here" : me.currentlyHeldObjectServer != null ? "still holding something" : p.Anim.Bags.Count != 1 ? $"{p.Anim.Bags.Count} showing" : null);
            for (int i = 0; i < 8; i++)
            {
                Stand(p, spot); me.TeleportPlayer(Beside(p, 2f) + Vector3.up * 0.1f);
                var more = Spawn<Saddlebag>(Saddlebag.Item, Beside(p, 2f));
                yield return Wait(0.5f);
                Net.Act("fit", p.Id, more.NetworkObjectId);
                yield return Wait(0.5f);
                if (more != null) { Check("bags: only 8 fit", () => p.Data.Bags == 8 && i == 7 ? null : Bags(p)); more.NetworkObject.Despawn(true); break; }
            }
            Check("bags: all 8 are showing, at the right size, and either side of it", () =>
            {
                if (p.Anim.Bags.Count != 8) return $"{p.Anim.Bags.Count} showing";
                var local = p.Anim.Bags.Select(b => p.transform.InverseTransformPoint(b.transform.position)).ToList();
                if (local.Count(l => l.x > 0.1f) != 4 || local.Count(l => l.x < -0.1f) != 4) return string.Join(" ", local);
                if (local.Any(l => l.y < 0.8f || l.y > 2.2f || Mathf.Abs(l.z) > 1.6f)) return string.Join(" ", local);
                var r = p.Anim.Bags[0].GetComponentsInChildren<MeshRenderer>(); var b0 = r[0].bounds; foreach (var x in r) b0.Encapsulate(x.bounds);
                return b0.size.magnitude < 0.3f || b0.size.magnitude > 0.75f ? $"the first one is {b0.size}" : null;
            });
            Stand(p, light);
            yield return Mount(p, me);
            ShowBody(me, true);
            me.transform.rotation = Quaternion.Euler(0f, p.Yaw, 0f);
            yield return Wait(0.5f);
            foreach (var t in new[] { 35f, 90f, 145f, 215f, 270f }) yield return Picture($"24-saddlebags-{t:0}", () => p.transform.position + Vector3.up * 1.6f, p.Yaw + t, 4.2f, 0.7f, true, 0.25f);
            ShowBody(me, false);
            yield return Dismount(p, me);
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            yield return Wait(0.5f);

            // loading: the first item is picked up and put in with the bag key's code, from the ground beside it
            var scrapItem = Any(i => i.isScrap && i.weight > 1.02f && !i.twoHanded);
            var bigItem = Any(i => i.isScrap && i.twoHanded && i.weight > 1.05f) ?? scrapItem;
            Note($"bags: testing with {scrapItem?.itemName} ({(scrapItem.weight - 1f) * 105f:0} lb) and {bigItem?.itemName} ({(bigItem.weight - 1f) * 105f:0} lb, two-handed {bigItem.twoHanded})");
            Stand(p, spot);
            var one = Spawn<GrabbableObject>(scrapItem, Beside(p, 2.5f), 30);
            yield return Wait(1.5f);
            yield return Grab(one);
            Stand(p, spot);
            string tip = Cargo.Tips(me, p);
            Check("bags: the prompt says what the key does", () => tip.Contains(Cargo.StoreTip) && tip.Contains("[B]") ? null : tip);
            float held = me.carryWeight, wasSpeed = Riding.TopSpeed(me, 0f);
            Cargo.Use(me, p, false);
            yield return Wait(1f);
            Check("bags: an item goes from your hands into a bag", () => p.Packed.Contains(one) && p.Bagged.Count == 1 && me.currentlyHeldObjectServer == null ? null : Bags(p));
            Check("bags: it's hidden, and nobody can pick it up", () => one.grabbable ? "it can be picked up" : one.mainObjectRenderer != null && one.mainObjectRenderer.enabled ? "it's showing" : one.GetComponentsInChildren<Collider>().Any(c => c.enabled && c.gameObject == one.gameObject) ? "its collider is on" : null);
            Check("bags: its weight counts once", () => Near(held - me.carryWeight, scrapItem.weight - 1f, 0.002f, "taken off the player") ?? Near(Cargo.Extra(p), scrapItem.weight - 1f, 0.001f, "added to the pegasus")
                ?? (me.carryWeight > 1.001f ? null : Near(Riding.TopSpeed(me, Cargo.Extra(p)), wasSpeed, 0.01f, "the speed")));
            var rest = new List<GrabbableObject>();
            for (int i = 0; i < 8; i++)
            {
                Stand(p, spot);
                var g = Spawn<GrabbableObject>(i == 0 ? bigItem : scrapItem, Beside(p, 2f), 10 + i);
                yield return Wait(0.6f);
                Net.Act("load", p.Id, g.NetworkObjectId);
                yield return Wait(0.4f);
                if (i < 7) rest.Add(g); else { Check("bags: a 9th item doesn't fit", () => p.Bagged.Count == 8 && !p.Packed.Contains(g) && g.grabbable ? null : Bags(p)); g.NetworkObject.Despawn(true); }
            }
            Check("bags: 8 items fit, and one of them is two-handed", () => p.Packed.Count == 8 && rest.All(p.Packed.Contains) && (!bigItem.twoHanded || rest[0].itemProperties.twoHanded) ? null : Bags(p));
            float pounds = p.Packed.Sum(g => (g.itemProperties.weight - 1f) * 105f);
            Check("bags: all their weight counts", () => Near(Cargo.Pounds(p), pounds, 0.1f, "pounds") ?? (Riding.TopSpeed(me, Cargo.Extra(p)) < Riding.TopSpeed(me, 0f) ? null : "it isn't slower"));
            yield return Mount(p, me);
            keys.Up = true; yield return Wait(1.5f); keys.Up = false; keys.Move = Vector2.up; keys.Look = p.Yaw;
            float apart = 0f;
            for (float end = Time.time + 1.5f; Time.time < end;) { yield return new WaitForEndOfFrame(); apart = Mathf.Max(apart, p.Packed.Max(g => Vector3.Distance(g.transform.position, p.Pack.position))); }
            keys.Move = Vector2.zero;
            Check("bags: the items go along with it while it flies", () => apart < 1.5f ? null : $"one was {apart:0.0} m away");
            p.Stamina = 0f; yield return Until(() => !p.Air, 20f); yield return Wait(1f); p.Stamina = 1f;
            yield return Dismount(p, me);

            // taking one out, the jar, then unloading at the ship
            Stand(p, spot); me.TeleportPlayer(Beside(p, 2f) + Vector3.up * 0.1f);
            yield return Wait(0.5f);
            var last = Net.Find<GrabbableObject>(p.Bagged[7]);
            Cargo.Use(me, p, false);
            yield return Wait(1.5f);
            Check("bags: with empty hands, the last item comes out, on the ground nearby", () => p.Bagged.Count != 7 || p.Packed.Contains(last) ? Bags(p) : !last.grabbable || last.mainObjectRenderer != null && !last.mainObjectRenderer.enabled ? "it can't be picked up or seen"
                : Vector3.Distance(last.transform.position, p.transform.position) > 3f ? $"{Vector3.Distance(last.transform.position, p.transform.position):0.0} m away" : !last.reachedFloorTarget ? "it's still falling" : null);
            Net.Act("load", p.Id, last.NetworkObjectId);
            yield return Wait(0.6f);
            Net.Act("close", jar.NetworkObjectId, p.Id);
            yield return Wait(0.6f);
            Check("bags: it can't go in its jar until they're empty", () => jar.Peg == -1 && p != null && p.Net_.IsSpawned && p.Bagged.Count == 8 ? null : $"the jar holds {jar.Peg}");
            Check("bags: they can't be unloaded far from the ship", () => { if (Cargo.ByShip(p)) return null; Net.Act("unload", p.Id); return p.Bagged.Count == 8 ? null : "they were"; });

            var ship = sor.shipBounds.bounds.center;
            var door = Vector3.zero; bool near = false;
            for (float a = 0f; a < 360f && !near; a += 15f)
                for (float r = 8f; r < 24f && !near; r += 2f)
                    if (Pegasus.Ground(ship + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r, 6f, 10f, out var h) && h.normal.y > 0.9f && !sor.shipBounds.bounds.Contains(h.point + Vector3.up)
                        && !Physics.CheckCapsule(h.point + Vector3.up, h.point + Vector3.up * 3f, 0.9f, sor.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) { door = h.point; near = true; }
            Stand(p, door); GoOutdoors(me, Beside(p, 2f));
            yield return Wait(1f);
            me.isInElevator = me.isInHangarShipRoom = false;
            Check("bags: there's somewhere to stand by the ship", () => near && Cargo.ByShip(p) ? null : $"{door}");
            int spots = Cargo.ShipSpots().Count;
            var cargo = p.Packed.ToList(); int worth = cargo.Where(g => !g.scrapPersistedThroughRounds).Sum(g => g.scrapValue);
            int collected = rm.scrapCollectedInLevel, count = sor.currentShipItemCount;
            Note($"bags: {spots} clear places on the ship's floor; unloading {cargo.Count} items worth {worth}");
            Cargo.Use(me, p, true);
            yield return Wait(2.5f);
            var room = sor.shipInnerRoomBounds.bounds; room.Expand(0.3f);
            Check("bags: one key unloads everything into the ship", () => p.Bagged.Count != 0 || p.Packed.Count != 0 ? Bags(p) : cargo.Any(g => !g.isInShipRoom || !g.isInElevator || g.transform.parent != sor.elevatorTransform) ? "some don't count as in the ship"
                : cargo.Any(g => !room.Contains(g.transform.position)) ? "some are outside it: " + string.Join(" ", cargo.Select(g => g.transform.position)) : cargo.Any(g => !g.grabbable || !g.reachedFloorTarget) ? "some can't be picked up, or are still falling" : null);
            Check("bags: scrap is counted once", () => rm.scrapCollectedInLevel - collected != worth ? $"{rm.scrapCollectedInLevel - collected}, expected {worth}" : sor.currentShipItemCount - count != cargo.Count ? $"{sor.currentShipItemCount - count} more items in the ship"
                : cargo.Any(g => rm.scrapDroppedInShip.Count(x => x == g) != 1) ? "the list of collected scrap is wrong" : null);
            Stand(p, door); GoOutdoors(me, Beside(p, 2f)); // it may have wandered off by now
            yield return Wait(0.4f);
            me.isInElevator = me.isInHangarShipRoom = false;
            Net.Act("load", p.Id, cargo[0].NetworkObjectId);
            yield return Wait(1f);
            int afterLoad = rm.scrapCollectedInLevel - collected; bool packedAgain = p.Packed.Contains(cargo[0]);
            Note($"bags: one put back from the ship: packed {packedAgain}, {Vector3.Distance(cargo[0].transform.position, p.transform.position):0.0} m away");
            Check("bags: an item in the ship can be put back in a bag", () => packedAgain ? null : "it can't");
            if (packedAgain)
            {
                Check("bags: putting one back in a bag takes it off the total", () => afterLoad == worth - cargo[0].scrapValue ? null : $"{afterLoad} of {worth}");
                Cargo.Use(me, p, true);
                yield return Wait(2f);
                Check("bags: unloading it again doesn't count it twice", () => rm.scrapCollectedInLevel - collected == worth && sor.currentShipItemCount - count == cargo.Count && rm.scrapDroppedInShip.Count(x => x == cargo[0]) == 1 ? null : $"{rm.scrapCollectedInLevel - collected} of {worth}");
            }
            foreach (var g in cargo) if (g != null && g.IsSpawned) g.NetworkObject.Despawn(true);

            // into its jar with its bags on, and out again
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            yield return Wait(0.8f);
            int id = p.Data.Id;
            p.Data.Food = 0.6f; p.Data.Health = 0.7f;
            Net.Act("close", jar.NetworkObjectId, p.Id);
            yield return Wait(1.5f);
            var tiny = jar.GetComponentInChildren<PegAnim>();
            Check("bags: empty ones stay on in the jar", () => jar.Peg != id ? $"the jar holds {jar.Peg}" : Store.Get(id).Bags != 8 ? $"{Store.Get(id).Bags} saved" : tiny == null || tiny.Bags.Count != 8 ? "the tiny one isn't wearing them" : null);
            yield return Wait(4f);
            Check("food: nothing changes in the jar", () => Near(Store.Get(id).Food, 0.6f, 0.003f, "food") ?? Near(Store.Get(id).Health, 0.7f, 0.003f, "health"));
            Store.Save(); Store.Load();
            Check("food: food, health and bags are saved", () => Store.All.TryGetValue(id, out var d) ? Near(d.Food, 0.6f, 0.003f, "food") ?? Near(d.Health, 0.7f, 0.003f, "health") ?? (d.Bags == 8 && !d.Wild ? null : $"{d.Bags} bags, wild {d.Wild}") : "it's gone");
            me.TeleportPlayer(jar.transform.position + Vector3.right * 1.5f + Vector3.up * 0.1f);
            yield return Wait(0.5f);
            Net.Act("open", jar.NetworkObjectId);
            yield return Wait(1.5f);
            Check("bags: they're still on when it comes out", () => Pegasus.All.Count == 1 && Pegasus.All[0].Data.Id == id && Pegasus.All[0].Data.Bags == 8 && Pegasus.All[0].Anim.Bags.Count == 8 ? null : $"{Pegasus.All.Count} outdoors");
        }

        // ---------------- food, health and the haynet ----------------
        static IEnumerator CarePart(Pegasus p, PlayerControllerB me, Vector3 spot)
        {
            var sor = StartOfRound.Instance;
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            p.Data.Food = 0.5f; p.Data.Health = 1f;
            yield return Wait(0.5f);
            float carry = me.carryWeight;
            Check("food: grazing for a whole trip gives 50%", () => Near(Care.FoodRate(p) * Care.TripSeconds, 0.5f, 0.001f, "gain"));
            Note($"food: a whole trip is {Care.TripSeconds:0} s");
            p.Air = true; float idle = Care.FoodRate(p); p.Air = false;
            Check("food: it gets hungry when it's flying by itself", () => Near(idle * 60f, -0.02f, 0.0001f, "each minute"));
            yield return Mount(p, me);
            Check("food: riding uses 12% a minute with nothing, and 24% at 200 lb", () =>
            {
                try { me.carryWeight = 1f; float a = Care.FoodRate(p) * 60f; me.carryWeight = 1f + 200f / 105f; float b = Care.FoodRate(p) * 60f; return Near(a, -0.12f, 0.0005f, "nothing") ?? Near(b, -0.24f, 0.0005f, "200 lb"); }
                finally { me.carryWeight = carry; }
            });
            float f0 = p.Data.Food, t0 = Time.time, rate = Care.FoodRate(p);
            yield return Wait(5f);
            Check("food: it really goes down while riding", () => Near(p.Data.Food - f0, rate * (Time.time - t0), 0.002f, "change"));

            // out of food in the air: it glides down, and then its rider has to get off
            keys.Up = true; yield return Wait(3.5f); keys.Up = false;
            float high = p.transform.position.y; float health = me.health;
            bool wasUp = p.Air;
            p.Data.Food = 0f; keys.Up = true;
            yield return Wait(2.5f); // it was still rising, and its momentum takes a moment to turn round
            float y1 = p.transform.position.y, vy = p.Vel.y; yield return Wait(0.5f);
            Check("food: at 0% it glides down, even if you try to go up", () => !wasUp ? "it wasn't flying" : p.transform.position.y < y1 - 1f && vy > -5f && vy < -3f ? null : $"{p.transform.position.y - high:0.0} m, going {p.Vel.y:0.0} m/s");
            yield return Until(() => p.Rider < 0, 30f);
            keys.Up = false;
            yield return Wait(0.5f);
            Check("food: then it won't let you ride, and you aren't hurt", () => p.Rider >= 0 ? "still riding" : p.Air ? "it's still flying" : me.disableMoveInput ? "can't walk" : me.health < health ? $"lost {health - me.health} health" : null);
            Riding.Pretend = null;
            p.Data.Food = 0f;
            Check("food: you can't get on until it's eaten", () => Riding.CanMount(me, p) ? "you can" : null);

            // a carrot
            Stand(p, spot); GoOutdoors(me, Beside(p, 2.5f));
            var carrot = Spawn<Carrot>(Carrot.Item, Beside(p, 2.5f) + Vector3.forward);
            yield return Wait(1.5f);
            yield return Picture("25-carrot", () => carrot.transform.position + Vector3.up * 0.18f, 30f, 0.9f, 0.35f, true, 0.2f);
            yield return Grab(carrot);
            Stand(p, spot);
            p.Data.Food = 0f;
            if (me.currentlyHeldObjectServer == carrot) carrot.ItemActivate(true);
            yield return Wait(1.2f);
            Check("food: a carrot gives 10%, and then you can ride again", () => carrot != null ? "it wasn't eaten" : Near(p.Data.Food, 0.10f, 0.005f, "food") ?? (Riding.CanMount(me, p) ? null : "you can't"));

            // hits on its rider
            p.Data.Health = 1f; p.Data.Food = 0.4f; // too hungry to heal
            sor.allowLocalPlayerDeath = true; me.health = 100;
            me.DamagePlayer(10, false, true, CauseOfDeath.Mauling);
            yield return Wait(0.3f);
            float notRiding = p.Data.Health; int hp1 = me.health;
            yield return Mount(p, me);
            me.health = 100;
            me.DamagePlayer(15, false, true, CauseOfDeath.Mauling);
            yield return Wait(0.3f);
            float riding = p.Data.Health; int hp2 = me.health;
            me.health = 100;
            Check("health: a hit only hurts it if someone is riding it", () => hp1 != 90 || hp2 != 85 ? $"the player had {hp1} and {hp2}, so this doesn't mean anything" : Near(notRiding, 1f, 0.001f, "not riding") ?? Near(riding, 0.85f, 0.001f, "riding"));
            me.DamagePlayerFromOtherClientClientRpc(10, Vector3.up, (int)me.playerClientId, me.health - 10);
            yield return Wait(0.3f);
            Note($"health: after a hit from another player, the rider has {me.health} and it has {p.Data.Health:0.00}");
            Check("health: hits from other players don't hurt it by default", () => Near(p.Data.Health, 0.85f, 0.001f, "health"));
            me.health = 100; sor.allowLocalPlayerDeath = false;
            HUDManager.Instance.UpdateHealthUI(100, false);
            yield return Dismount(p, me);
            p.Data.Food = 0.9f; p.Data.Health = 0.5f; t0 = Time.time;
            yield return Wait(5f);
            Check("health: it heals slowly when it's more than half full", () => Near(p.Data.Health - 0.5f, (Time.time - t0) * 0.05f / 60f, 0.001f, "healed"));

            // the haynet
            p.Data.Health = 1f;
            var term = Object.FindObjectOfType<Terminal>();
            Check("hay: before any hay is bought, the haynet isn't there", () => Haynet.Net_ == null ? "it wasn't made" : Haynet.Up || Haynet.Net_.activeSelf ? "it's showing" : Haynet.Hay > 0f ? $"{Haynet.Hay} in it" : null);
            Check("hay: the store lists it", () =>
            {
                var n = ScriptableObject.CreateInstance<TerminalNode>(); n.displayPlanetInfo = -1;
                string s = term.TextPostProcess("[buyableItemsList]", n);
                return s.Contains("* Hay (fills the haynet)  //  Price: $50") && s.Contains("* Saddlebag") && s.Contains("* Carrot") ? null : s;
            });
            Check("hay: only the right words buy it", () => Haynet.IsHay("hay") && Haynet.IsHay("Buy HAY!") && !Haynet.IsHay("hayfork") && !Haynet.IsHay("buy") && !Haynet.IsHay("sell hay now") ? null : "they don't");
            int had = term.groupCredits;
            term.groupCredits = 49;
            string poor = Typed("hay");
            Check("hay: you can't buy it without enough credits", () => Haynet.Hay == 0f && term.groupCredits == 49 && poor.Contains("enough credits") ? null : poor);
            term.groupCredits = 120;
            string bought = Typed("buy hay");
            Check("hay: buying it costs 50 and fills the net", () => Haynet.Hay == 1f && term.groupCredits == 70 && bought.Contains("now full") ? null : $"{Haynet.Hay}, {term.groupCredits} credits: {bought}");
            string again = Typed("hay");
            Check("hay: you can't buy more when it's full", () => term.groupCredits == 70 && again.Contains("already full") ? null : $"{term.groupCredits} credits: {again}");
            Check("hay: the first hay puts the haynet up", () => Haynet.Up && Haynet.Net_.activeSelf ? null : "it isn't up");
            Check("hay: the hay is showing", () => Haynet.Net_.transform.Find("Hay").gameObject.activeInHierarchy ? null : "it isn't");
            term.groupCredits = had;

            Check("hay: nothing is in the way of the net, or of where a pegasus stands", () =>
            {
                var t = Haynet.Net_.transform; int solid = sor.collidersAndRoomMaskAndDefault;
                foreach (float up in new[] { 0.35f, 0.7f })
                    if (Physics.CheckSphere(t.position + Vector3.up * up, 0.42f, solid, QueryTriggerInteraction.Ignore)) return "something touches the net: " + string.Join(", ", Physics.OverlapSphere(t.position + Vector3.up * up, 0.42f, solid).Select(c => c.name));
                if (!Haynet.Stand(out var s)) return "there's no ground";
                var body = Physics.OverlapCapsule(s + Vector3.up * 1.25f, s + Vector3.up * 1.9f, Pegasus.Radius, solid, QueryTriggerInteraction.Ignore);
                if (body.Length > 0) return "its body touches " + string.Join(", ", body.Select(c => c.name));
                float yaw = Quaternion.LookRotation(-t.forward).eulerAngles.y;
                return Pegasus.Ends.Any(e => Pegasus.Into(s, yaw, e) > 0.05f) ? $"its head or rump touches something ({string.Join(", ", Pegasus.Ends.Select(e => Pegasus.Into(s, yaw, e).ToString("0.00")))} m)" : null;
            });
            if (Haynet.Stand(out var place)) Note($"hay: the bottom of the net is {Haynet.Net_.transform.position.y - place.y:0.0} m above the ground");
            Check("hay: there's ground to stand on by it", () => Haynet.Stand(out var s) ? null : "there isn't");
            if (Haynet.Stand(out var stand))
            {
                var t = Haynet.Net_.transform;
                var from = stand + t.forward * 9f;
                Stand(p, from);
                var home = p.Home; p.Home = p.transform.position; p.JarId = 0;
                p.Data.Food = 0.5f;
                float began = Time.time;
                yield return Until(() => p.Data.Food > 0.9f, 60f);
                float took = Time.time - began;
                Note($"hay: it started {Vector3.Distance(from, stand):0.0} m away and had eaten after {took:0.0} s, {Vector3.Distance(p.transform.position, stand):0.0} m from its place, {p.Mind.Now}");
                Check("hay: a hungry pegasus goes to it and eats as much as it needs", () => Near(p.Data.Food, 1f, 0.01f, "food") ?? Near(Haynet.Hay, 0.5f, 0.01f, "hay left") ?? (Vector3.Distance(p.transform.position, stand) < 4f ? null : "it wasn't by the net"));
                yield return Picture("26-haynet", () => t.position, t.eulerAngles.y - 55f, 5f, 0.6f, true, 0.3f);
                yield return Picture("26-haynet-close", () => t.position + Vector3.up * 0.6f, t.eulerAngles.y - 40f, 2.2f, 0.2f, true, 0.15f);
                p.Home = home;
            }
            Stand(p, spot);
        }

        // ---------------- wild ones ----------------
        static IEnumerator WildPart(PlayerControllerB me, Jar jar, Vector3 spot)
        {
            var sor = StartOfRound.Instance;
            Check("wild: the chances are 3% on D, 15% on S+++, and in between for the rest", () => Near(Wild.Chance("1 Test", "D", "", 3f, 15f), 3f, 0.001f, "D") ?? Near(Wild.Chance("1 Test", "S+++", "", 3f, 15f), 15f, 0.001f, "S+++")
                ?? Near(Wild.Chance("1 Test", "B", "", 3f, 15f), 3f + 12f * 2f / 7f, 0.001f, "B") ?? Near(Wild.Chance("1 Test", "Unknown", "", 3f, 15f), 9f, 0.001f, "an unknown one"));
            Check("wild: MoonChances replaces them", () => Near(Wild.Chance("41 Experimentation", "B", "March: 0, experimentation:10", 3f, 15f), 10f, 0.001f, "Experimentation") ?? Near(Wild.Chance("61 March", "B", "March: 0%, experimentation:10", 3f, 15f), 0f, 0.001f, "March")
                ?? Near(Wild.Chance("8 Titan", "D", "March: 0, nonsense, :5", 3f, 15f), 3f, 0.001f, "one that isn't listed"));
            int before = Pegasus.All.Count;
            Wild.Landed();
            yield return Wait(0.5f);
            Check("wild: none turns up if the chance is 0%", () => Pegasus.All.Count == before ? null : "one did");
            Plugin.C.WildSafest.Value = Plugin.C.WildRiskiest.Value = 100f;
            Wild.Landed();
            yield return Wait(1.5f);
            Wild.Landed(); // a second one can't turn up
            yield return Wait(0.5f);
            Plugin.C.WildSafest.Value = Plugin.C.WildRiskiest.Value = 0f;
            var w = Pegasus.All.FirstOrDefault(x => x.Data.Wild);
            Check("wild: one turns up if the chance is 100%, and only one", () => w == null ? "none did" : Pegasus.All.Count != before + 1 ? $"{Pegasus.All.Count - before} did" : null);
            if (w == null) yield break;
            Note($"wild: it's {Vector3.Distance(w.transform.position, Area.Ship):0} m from the ship");
            Check("wild: it's standing on the ground, with a coat, and at its own home", () => w.Air ? "it's in the air" : w.Data.Coat <= 0 ? "no coat" : Vector3.Distance(w.Home, w.transform.position) > 5f ? "its home is somewhere else" : null);

            // a wild one can't be caught or given bags
            Stand(w, spot); GoOutdoors(me, Beside(w, 2f));
            yield return Wait(0.5f);
            int held = jar.Peg;
            Net.Act("close", jar.NetworkObjectId, w.Id);
            var bag = Spawn<Saddlebag>(Saddlebag.Item, Beside(w, 2f));
            yield return Wait(0.6f);
            Net.Act("fit", w.Id, bag.NetworkObjectId);
            yield return Wait(0.6f);
            Check("wild: it can't go in a jar or wear saddlebags", () => jar.Peg != held || w == null ? "it went in the jar" : w.Data.Bags > 0 || bag == null ? "it took the bag" : null);
            if (bag != null) bag.NetworkObject.Despawn(true);

            // jumping off early, while it's low
            keys = default; Riding.Pretend = () => keys;
            Stand(w, spot);
            Check("wild: the first try has a 25% chance, then 40%", () => Near(Wild.TameChance(0), 0.25f, 0.0001f, "first") ?? Near(Wild.TameChance(1), 0.40f, 0.0001f, "second") ?? Near(Wild.TameChance(9), 1f, 0.0001f, "tenth"));
            Wild.JumpedOn(w, me, 0.9f);
            yield return Wait(1f);
            Check("wild: it bucks first", () => w.Break == Breaking.Throws && w.RiderPlayer == me && w.Anim.Current == "buck" && !w.Air ? null : $"{w.Break}, {w.Anim.Current}, in the air {w.Air}");
            var bucking = RideTips.Showing();
            Note($"tips: while it bucks, the game's tips say: {string.Join(" | ", bucking)}");
            Check("tips: while it bucks, the game's tips say how to jump off, with the player's key", () => bucking.Contains(RideTips.BailTip) && RideTips.BailTip.EndsWith($"{RideTips.Key("Interact", "?")}") && !RideTips.BailTip.Contains("[?]") ? null : string.Join(" | ", bucking));
            yield return Picture("27-bucking", () => w.transform.position + Vector3.up * 1.5f, w.Yaw + 140f, 5f, 0.9f, true, 0.4f);
            yield return Until(() => w.Air && w.transform.position.y - w.BreakFrom > 2.5f, 6f);
            float bailAt = w.transform.position.y - w.BreakFrom; bool could = Wild.CanBail(w);
            Net.Act("bail", w.Id);
            yield return null; yield return null;
            Check("wild: you can jump off while it's low, and it doesn't count as a try", () => !could ? $"you can't, at {bailAt:0.0} m" : w.Rider >= 0 || me.disableMoveInput ? "still on it" : w.Data.Tries != 0 ? $"{w.Data.Tries} tries" : w.Break != Breaking.No ? "it's still bucking" : null);
            Check("wild: it needs to rest before anyone can get on again", () => Riding.CanMount(me, w) ? "they can" : w.RestUntil > Time.time + 10f ? null : "it isn't resting");
            var bailFrom = w.transform.position;
            yield return Until(() => w.Mind.AtJar, 20f);
            Note($"wild: after jumping off, it went back {Vector3.Distance(bailFrom, w.transform.position):0.0} m and is {Vector3.Distance(w.transform.position, spot):0.0} m from where the ride began");
            Check("wild: after a try that failed, it goes back to where the ride began", () => w.Mind.AtJar && Vector3.Distance(w.transform.position, spot) < 2f && !w.Air ? null : $"{Vector3.Distance(w.transform.position, spot):0.0} m away, {w.Mind.Now}, in the air {w.Air}");
            Check("tips: off it, the riding tips are gone", () => RideTips.Showing().Contains(RideTips.RiseTip) ? "they're still showing" : null);

            // being thrown
            Stand(w, spot); GoOutdoors(me, Beside(w, 2f));
            w.RestUntil = 0f;
            yield return Wait(0.5f);
            Check("wild: it climbs 18 to 34 m by default", () => (float)Plugin.C.ThrowMin.DefaultValue == 18f && (float)Plugin.C.ThrowMax.DefaultValue == 34f ? null : "it doesn't");
            Check("throw: ThrowDeathChance is 10% by default, and the host's roll decides", () => (float)Plugin.C.ThrowDeath.DefaultValue != 10f ? $"it's {Plugin.C.ThrowDeath.DefaultValue}"
                : !Wild.Kills(0.05f) || !Wild.Kills(0.0999f) || Wild.Kills(0.1f) || Wild.Kills(0.5f) ? "the roll doesn't match 10%" : null);
            Check("throw: a deadly throw kills; otherwise it always hurts (30 to 80) and leaves them alive", () =>
                Throw.Damage(true, 100, 0) != -1 ? "a deadly one doesn't kill" : Throw.Damage(false, 100, 100) != 80 ? $"from the top it does {Throw.Damage(false, 100, 100)}"
                : Throw.Damage(false, 100, 0) != 30 ? $"a low one does {Throw.Damage(false, 100, 0)}" : Throw.Damage(false, 20, 50) != 19 ? $"at 20 health it does {Throw.Damage(false, 20, 50)}"
                : Throw.Damage(false, 1, 50) != 0 ? "at 1 health it still hurts" : null);
            Plugin.C.ThrowMin.Value = Plugin.C.ThrowMax.Value = 34f; // the highest, which the game's own fall damage would always kill from
            sor.allowLocalPlayerDeath = true; me.health = 100; Throw.LastDamage = int.MinValue; // a real fall, really hurting the player
            Wild.JumpedOn(w, me, 0.9f, 0.99f); // 99%: this throw doesn't kill
            Check("throw: the host's roll is sent with the ride (this one won't kill)", () => w.Break == Breaking.Throws && !w.Deadly ? null : $"{w.Break}, deadly {w.Deadly}");
            float want = w.BreakTop, top = 0f, above = 0f; bool late = true;
            for (float end = Time.time + 20f; Time.time < end && w.Rider >= 0;)
            {
                top = Mathf.Max(top, w.transform.position.y - w.BreakFrom);
                if (w.BuckAgain > 0f) { late &= !Wild.CanBail(w); above = Wild.Above(w); }
                yield return null;
            }
            float offAt = me.transform.position.y; float fastest = 0f, falling = 0f;
            for (float end = Time.time + 5f; Time.time < end && !(falling > 3f && me.thisController.isGrounded);) { fastest = Mathf.Min(fastest, me.fallValueUncapped); falling = offAt - me.transform.position.y; yield return null; }
            Note($"wild: it was going to climb {want:0.0} m, climbed {top:0.0} m ({above:0.0} m above what was below it), and its rider fell {falling:0.0} m (fall value {fastest:0.0})");
            Check("wild: it climbs as high as it should, and it's too high to jump off", () => want != 34f ? $"it wanted {want:0.0} m" : Near(above, want, 4f, "above the ground") ?? (late ? null : "you could still jump off at the top"));
            Check("wild: it throws its rider, who really falls", () => w.Rider >= 0 ? "still on it" : me.disableMoveInput ? "can't move" : falling < want - 4f ? $"only fell {falling:0.0} m" : null);
            Check("wild: from the top, the game's own fall damage kills (below -48.5)", () => fastest < -48.5f ? null : $"the fall was only {fastest:0.0}");
            Check("wild: being thrown counts as a try", () => w.Data.Tries == 1 && w.Data.Wild ? null : $"{w.Data.Tries} tries");
            yield return Wait(0.5f);
            int hurt = 100 - me.health;
            Note($"throw: the landing did {Throw.LastDamage} damage; the player has {me.health} health");
            Check("throw: a throw that the roll spared hurts (30 to 80) but leaves the rider alive", () => me.isPlayerDead ? "they died" : Throw.LastDamage < 30 || Throw.LastDamage > 80 ? $"it did {Throw.LastDamage}" : hurt != Throw.LastDamage ? $"they lost {hurt}" : null);
            me.health = 100; sor.allowLocalPlayerDeath = false; HUDManager.Instance.UpdateHealthUI(100, false); me.MakeCriticallyInjured(false);
            // a deadly one, from a short drop: the test player can't die (allowLocalPlayerDeath is off), so this checks what it tried to do
            Throw.LastDamage = int.MinValue; Throw.Begin(true);
            GoOutdoors(me, spot + Vector3.right * 6f); yield return Wait(0.3f);
            me.TeleportPlayer(me.transform.position + Vector3.up * 6f);
            yield return Until(() => Throw.LastDamage != int.MinValue, 6f);
            Check("throw: a deadly throw kills when they land, even from low down", () => Throw.LastDamage == -1 ? null : $"it did {Throw.LastDamage}");
            me.health = 100;
            float thrownAt = Time.time; var thrownFrom = w.transform.position;
            yield return Until(() => w.Mind.AtJar, 45f);
            Note($"wild: after the throw, it came down {thrownFrom.y - w.transform.position.y:0.0} m and back {Vector3.Distance(thrownFrom, w.transform.position):0.0} m in {Time.time - thrownAt:0.0} s");
            Check("wild: after throwing its rider, it comes back down to where the ride began", () => w.Mind.AtJar && Vector3.Distance(w.transform.position, spot) < 2f && !w.Air ? null : $"{Vector3.Distance(w.transform.position, spot):0.0} m away, {w.transform.position.y - spot.y:0.0} m up, {w.Mind.Now}");

            // taming it by riding
            Stand(w, spot); GoOutdoors(me, Beside(w, 2f));
            w.RestUntil = 0f;
            yield return Wait(0.5f);
            Wild.JumpedOn(w, me, 0.39f); // less than 40%, so it's tamed
            yield return Until(() => !w.Data.Wild, 8f);
            Check("wild: if the try works, it's tame, and they're riding it", () => w.Data.Wild ? "still wild" : w.RiderPlayer != me || w.Break != Breaking.No ? "they aren't riding it" : string.IsNullOrEmpty(w.Data.Name) ? "no name" : w.Data.Tries != 0 ? "its tries weren't cleared" : null);
            keys.Up = true; yield return Wait(1.5f); keys.Up = false;
            Check("wild: then it can be ridden normally", () => w.Air && w.transform.position.y - spot.y > 1f ? null : "it won't take off");
            var riding = RideTips.Showing();
            Note($"tips: riding, the game's tips say: {string.Join(" | ", riding)}");
            Check("tips: riding, the game's tips show rising, sinking and getting off, with the player's keys", () =>
                riding.Length > 2 && riding[0] == RideTips.RiseTip && riding[1] == RideTips.SinkTip && riding[2] == RideTips.OffTip && !string.Join("", riding).Contains("[?]") ? null : string.Join(" | ", riding));
            yield return Wait(15f); // longer than the old hint lasted
            Check("tips: they're still there later in the ride", () => RideTips.Showing().Take(2).SequenceEqual(new[] { RideTips.RiseTip, RideTips.SinkTip }) ? null : string.Join(" | ", RideTips.Showing()));
            w.Stamina = 0f; yield return Until(() => !w.Air, 20f); w.Stamina = 1f;
            yield return Dismount(w, me);
            Check("wild: now it can go in a jar", () => !w.Data.Wild && !w.Dead && w.Bagged.Count == 0 ? null : "it can't");
            w.Net_.Despawn(true);
            yield return Wait(0.5f);

            // taming one with a carrot
            var second = Wild.Appear();
            yield return Wait(1f);
            Stand(second, spot); GoOutdoors(me, Beside(second, 2.5f));
            var carrot = Spawn<Carrot>(Carrot.Item, Beside(second, 2.5f));
            yield return Wait(1f);
            yield return Grab(carrot);
            Stand(second, spot);
            if (me.currentlyHeldObjectServer == carrot) carrot.ItemActivate(true);
            yield return Wait(1.2f);
            Check("wild: a carrot tames one straight away, and is used up", () => second.Data.Wild ? "still wild" : carrot != null ? "the carrot is still here" : null);
            second.Net_.Despawn(true);
            Riding.Pretend = null;
            yield return Wait(0.5f);
        }

        // ---------------- lightning and dying ----------------
        static IEnumerator StormPart(Pegasus p, PlayerControllerB me, Vector3 spot)
        {
            var sor = StartOfRound.Instance;
            var metalScrap = Any(i => i.isScrap && i.isConductiveMetal && !i.twoHanded);
            var tool = Any(i => !i.isScrap && i.isConductiveMetal);
            Check("lightning: there's metal scrap and a metal tool to test with", () => metalScrap != null && tool != null ? null : $"{metalScrap?.itemName}, {tool?.itemName}");
            if (metalScrap == null || tool == null) yield break;
            Note($"lightning: {metalScrap.itemName} is the metal scrap, and {tool.itemName} is the metal tool");
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            p.Data.Health = 1f; p.Data.Food = 0.4f;
            var scrap = Spawn<GrabbableObject>(metalScrap, Beside(p, 2f), 20);
            var shovel = Spawn<GrabbableObject>(tool, Beside(p, 2.4f));
            yield return Wait(1f);
            Net.Act("load", p.Id, scrap.NetworkObjectId); Net.Act("load", p.Id, shovel.NetworkObjectId);
            yield return Wait(1f);
            Check("lightning: both are in its bags", () => p.Packed.Contains(scrap) && p.Packed.Contains(shovel) ? null : Bags(p));

            // the game's own storm, with its targets chosen for it
            var effect = TimeOfDay.Instance.effects[(int)LevelWeatherType.Stormy];
            effect.effectEnabled = true;
            yield return Wait(1f);
            var storm = Object.FindObjectsOfType<StormyWeather>(true).FirstOrDefault();
            // the storm's own script isn't always on the part that the setting turns on
            var turnedOn = new List<GameObject>();
            if (storm != null) for (var t = storm.transform; t != null; t = t.parent) if (!t.gameObject.activeSelf) { t.gameObject.SetActive(true); turnedOn.Add(t.gameObject); }
            yield return Wait(0.5f);
            Check("lightning: the storm is running", () => storm == null ? "there isn't one" : storm.gameObject.activeInHierarchy ? null : "it's off");
            if (storm == null || !storm.gameObject.activeInHierarchy) yield break;
            GoOutdoors(me, spot + Vector3.right * 30f); // out of reach, so nothing happens to the player
            storm.randomThunderTime = TimeOfDay.Instance.globalTime + 5000f; // only the strikes that are being tested
            storm.metalObjects.Clear();
            yield return Wait(1f);
            Stand(p, spot);
            storm.targetingMetalObject = shovel; storm.strikeMetalObjectTimer = 3f; storm.hasShownStrikeWarning = false;
            yield return null; yield return null;
            Check("lightning: a metal tool in its bags is never a target", () => storm.targetingMetalObject == null ? null : "it is");
            yield return Wait(0.5f);
            Check("lightning: so nothing happens", () => Near(p.Data.Health, 1f, 0.001f, "health"));
            storm.targetingMetalObject = scrap; storm.strikeMetalObjectTimer = 3f; storm.hasShownStrikeWarning = false;
            yield return Wait(1f);
            Check("lightning: metal scrap in its bags is a target, with the game's warning", () => storm.targetingMetalObject != scrap ? "it isn't" : !storm.hasShownStrikeWarning ? "no warning" : null);
            float before = p.Data.Health;
            yield return Until(() => storm.targetingMetalObject == null, 5f);
            yield return Wait(0.3f);
            Stand(p, spot);
            // the same again with a roof over it first: the game strikes the roof
            p.Data.Health = 1f;
            var roof = Wall(p.transform.position + Vector3.up * 9f, 0f, 30f, 1f); roof.transform.localScale = new Vector3(60f, 0.5f, 60f); roof.transform.position = p.transform.position + Vector3.up * 12f;
            Physics.SyncTransforms();
            storm.targetingMetalObject = scrap; storm.strikeMetalObjectTimer = 0.2f; storm.hasShownStrikeWarning = true;
            yield return Until(() => storm.targetingMetalObject == null, 5f);
            yield return Wait(0.3f);
            float roofed = Vector3.Distance(storm.targetedStrikeAudio.transform.position, p.Pack.position), kept = p.Data.Health;
            Object.DestroyImmediate(roof); Physics.SyncTransforms();
            Note($"lightning: with a roof, it struck {roofed:0.0} m away, and its health was {kept:0.00}");
            Check("lightning: under a roof, the strike hits the roof and the pegasus is safe", () => roofed < 8f || roofed > 14f ? $"it struck {roofed:0.0} m away instead of on the roof, so this doesn't mean anything" : Near(kept, 1f, 0.001f, "health"));
            Stand(p, spot);
            before = p.Data.Health;
            storm.targetingMetalObject = scrap; storm.strikeMetalObjectTimer = 0.2f; storm.hasShownStrikeWarning = true;
            yield return Until(() => storm.targetingMetalObject == null, 5f);
            yield return Wait(0.3f);
            var struck = storm.targetedStrikeAudio.transform.position; float off = Vector3.Distance(struck, p.transform.position + Vector3.up * 1.6f);
            Note($"lightning: it struck {off:0.0} m from the middle of its back, and its health went from {before:0.00} to {p.Data.Health:0.00}");
            Check("lightning: it strikes the pegasus once, and takes 80% of its health", () => Near(before - p.Data.Health, 0.8f, 0.005f, "taken") ?? (off < 2.5f ? null : $"it struck {off:0.0} m away"));
            Check("lightning: the item and the bags are fine", () => scrap != null && p.Packed.Contains(scrap) && p.Data.Bags == 8 ? null : Bags(p));
            yield return Wait(1f);
            foreach (var o in turnedOn) o.SetActive(false);
            effect.effectEnabled = false; if (effect.effectObject != null) effect.effectObject.SetActive(false);
            yield return Wait(1f);
        }

        static IEnumerator DeathPart(Pegasus p, PlayerControllerB me, Jar jar, Vector3 spot)
        {
            Stand(p, spot); GoOutdoors(me, Beside(p, 2f));
            p.Data.Food = 0.8f; p.Data.Health = 1f;
            yield return Wait(0.5f);
            int id = p.Data.Id; var cargo = p.Packed.ToList(); int bags = p.Data.Bags;
            foreach (var old in Object.FindObjectsOfType<Saddlebag>()) old.NetworkObject.Despawn(true);
            yield return Mount(p, me);
            keys.Up = true; yield return Wait(3f); keys.Up = false;
            float high = p.transform.position.y - spot.y; float health = me.health;
            bool flying = p.Air;
            Care.Hurt(p, 5f);
            bool dying = p.Dying && !p.Dead && p.RiderPlayer == me;
            float fastest = 0f;
            for (float end = Time.time + 30f; Time.time < end && !p.Dead;) { fastest = Mathf.Max(fastest, -p.Vel.y); yield return null; }
            yield return Wait(0.5f);
            Riding.Pretend = null;
            Note($"death: it was {high:0.0} m up with {cargo.Count} items and {bags} bags, and came down at up to {fastest:0.0} m/s");
            Check("death: in the air, it lands its rider safely first", () => !flying || high < 4f ? "it wasn't flying" : !dying ? "it died straight away" : fastest > 5f ? $"{fastest:0.0} m/s" : me.health < health ? "they were hurt" : me.disableMoveInput || p.Rider >= 0 ? "they're still on it" : null);
            Check("death: then it dies, and it's gone for good", () => !p.Dead || p.Dying ? "it isn't dead" : p.Air ? "it's in the air" : Store.All.ContainsKey(id) ? "it's still in the list" : jar.HomeOf == id ? "its jar is still its home" : Riding.CanMount(me, p) ? "it can be ridden" : p.Anim.Current != "die" ? p.Anim.Current : null);
            yield return Wait(2f);
            var dropped = Object.FindObjectsOfType<Saddlebag>();
            Check("death: its cargo and its bags are left there, and can be used again", () => cargo.Count == 0 ? "there wasn't any cargo" : cargo.Any(g => g == null || !g.grabbable || Vector3.Distance(g.transform.position, p.transform.position) > 5f) ? "some cargo is missing"
                : dropped.Length != bags || dropped.Any(b => !b.grabbable || Vector3.Distance(b.transform.position, p.transform.position) > 5f) ? $"{dropped.Length} of {bags} bags" : p.Anim.Bags.Count > 0 ? "it's still wearing some" : null);
            yield return Picture("28-dead", () => p.transform.position + Vector3.up * 0.6f, p.Yaw + 60f, 4f, 3.2f, true, 0.3f);
            Net.Act("close", jar.NetworkObjectId, p.Id);
            yield return Wait(0.5f);
            Check("death: it can't go in a jar", () => jar.Peg == -1 ? null : $"the jar holds {jar.Peg}");
            foreach (var g in cargo) if (g != null && g.IsSpawned) g.NetworkObject.Despawn(true);
            foreach (var b in dropped) if (b != null && b.IsSpawned) b.NetworkObject.Despawn(true);
        }

        static void SoundPart()
        {
            Check("sounds: every one is made, isn't too loud, and doesn't start or end with a click", () =>
            {
                foreach (var n in Sounds.Names)
                {
                    var s = Sounds.Make(n);
                    if (s.Length < 2000 || s.Any(v => float.IsNaN(v) || Mathf.Abs(v) > 0.9f)) return n + " is too short or too loud";
                    if (s.Max(v => Mathf.Abs(v)) < 0.3f || s.Average(v => Mathf.Abs(v)) < 0.004f) return n + " is nearly silent";
                    if (Mathf.Abs(s[0]) > 0.01f || Mathf.Abs(s[s.Length - 1]) > 0.01f) return n + " clicks";
                    if (!s.SequenceEqual(Sounds.Make(n))) return n + " is different each time";
                }
                return null;
            });
            Note($"sounds: {Sounds.Played} played during the test");
            Check("sounds: they played", () => Sounds.Played > 50 ? null : $"only {Sounds.Played}");
        }
    }
}
