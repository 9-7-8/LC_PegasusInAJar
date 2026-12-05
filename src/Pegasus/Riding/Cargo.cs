using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PegasusMod
{
    /// <summary>Where a saddlebag hangs: how far out to its side, up and forwards from its feet (m, at its real size), how far it's
    /// turned (90 = flat against its side), and how far its top tips inwards (degrees). tools/bag_view.py shows them.</summary>
    internal readonly struct BagPlace
    {
        internal readonly float Out, Up, Forward, Turn, Tip;
        internal BagPlace(float o, float u, float f, float turn, float tip) { Out = o; Up = u; Forward = f; Turn = turn; Tip = tip; }
    }

    /// <summary>Saddlebags and what's in them. Each bag holds one item. The host decides what's in them. On every game, an item
    /// in a bag is hidden, can't be picked up, and goes along with the pegasus.</summary>
    internal static class Cargo
    {
        internal const int MostBags = 8;
        internal const float Near = 6f;      // how close you have to be to use the bags
        internal const float ShipNear = 12f; // how close the pegasus has to be to the ship to unload everything into it
        internal const float BagTall = 0.25f;

        /// <summary>The first bag of each pair goes on its right, and the second on its left.</summary>
        internal static readonly BagPlace[] BagPlaces =
        {
            new BagPlace(0.31f, 1.77f, -0.84f, 90f, 38f),
            new BagPlace(0.28f, 1.72f, -1.17f, 90f, 42f),
            new BagPlace(0.39f, 1.45f, 0.43f, 78f, 4f),
            new BagPlace(0.37f, 1.18f, 0.42f, 78f, -4f),
        };

        /// <summary>Something taken out of a bag, and where it goes. These are plain numbers so they can be sent.</summary>
        internal class Drop { public ulong Id; public float X, Y, Z; public int Turn; public bool Ship; }

        internal static Pegasus HolderOf(GrabbableObject item)
        {
            if (item != null) foreach (var p in Pegasus.All) if (p != null && p.Packed.Contains(item)) return p;
            return null;
        }

        /// <summary>How many pounds its bags are holding, worked out the way the game does.</summary>
        internal static float Pounds(Pegasus p) => Extra(p) * 105f;
        /// <summary>The same, as it would be added to a player's carryWeight.</summary>
        internal static float Extra(Pegasus p)
        {
            float sum = 0f;
            foreach (var g in p.Packed) if (g != null && g.itemProperties != null) sum += Mathf.Max(0f, g.itemProperties.weight - 1f);
            return sum;
        }

        internal static bool Fits(GrabbableObject item) => item != null && item.itemProperties != null && !(item is RagdollGrabbableObject) && !item.deactivated && !item.itemUsedUp;

        static bool Space(Pegasus p) => p.Data != null && p.Bagged.Count < p.Data.Bags;
        static bool Usable(Pegasus p) => p != null && p.Known && p.Data != null && !p.Data.Wild && !p.Dead;

        internal static bool ByShip(Pegasus p)
        {
            var sor = StartOfRound.Instance;
            return sor.shipHasLanded && !sor.shipIsLeaving && Vector3.Distance(sor.shipBounds.bounds.ClosestPoint(p.transform.position), p.transform.position) < ShipNear;
        }

        // ---------------- keys ----------------
        internal const string StoreTip = "Put in saddlebag : ", TakeTip = "Take item out : ", UnloadTip = "Unload into ship : ";

        /// <summary>What the bag keys would do here, for the prompt.</summary>
        internal static string Tips(PlayerControllerB me, Pegasus p)
        {
            if (!Usable(p) || p.Data.Bags == 0) return "";
            string s = "";
            if (me.currentlyHeldObjectServer != null) { if (Space(p) && Fits(me.currentlyHeldObjectServer)) s += $"\n{StoreTip}[{Plugin.C.BagKey.Value}]"; }
            else if (p.Bagged.Count > 0) s += $"\n{TakeTip}[{Plugin.C.BagKey.Value}]";
            if (p.Bagged.Count > 0 && ByShip(p)) s += $"\n{UnloadTip}[{Plugin.C.UnloadKey.Value}]";
            return s;
        }

        static bool Pressed(Key k) => k != Key.None && Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;

        internal static void Keys()
        {
            var me = Pegasus.Local;
            if (me == null || Pegasus.All.Count == 0 || me.isPlayerDead || Riding.Busy(me) || me.isGrabbingObjectAnimation || me.inAnimationWithEnemy != null) return;
            bool bag = Pressed(Plugin.C.BagKey.Value), unload = Pressed(Plugin.C.UnloadKey.Value);
            if (!bag && !unload) return;
            var p = Pegasus.RiddenBy(me) ?? Riding.LookedAt(me);
            if (Usable(p)) Use(me, p, unload);
        }

        /// <summary>This player uses one of the bag keys on this pegasus.</summary>
        internal static void Use(PlayerControllerB me, Pegasus p, bool unload)
        {
            if (p.Data.Bags == 0) { Hud.Say("It doesn't have any saddlebags"); return; }
            if (unload)
            {
                if (p.Bagged.Count == 0) Hud.Say("Its saddlebags are empty");
                else if (!ByShip(p)) Hud.Say("Bring it closer to the ship");
                else Net.Act("unload", p.Id);
                return;
            }
            var held = me.currentlyHeldObjectServer;
            if (held == null)
            {
                if (p.Bagged.Count == 0) Hud.Say("Its saddlebags are empty"); else Net.Act("takeout", p.Id);
                return;
            }
            if (!Fits(held)) { Hud.Say("That won't fit in a saddlebag"); return; }
            if (!Space(p)) { Hud.Say("Its saddlebags are full"); return; }
            me.DiscardHeldObject();
            Net.Act("load", p.Id, held.NetworkObjectId);
        }

        // ---------------- what the host does ----------------
        /// <summary>Host: does this once nobody is holding the item. The player lets go of it first, but the host may not have heard yet.</summary>
        internal static IEnumerator OnceLetGo(GrabbableObject item, System.Action then)
        {
            for (float end = Time.time + 2f; Time.time < end && item != null && (item.isHeld || item.heldByPlayerOnServer);) yield return null;
            if (item != null && item.IsSpawned && !item.isHeld && !item.heldByPlayerOnServer && !item.isHeldByEnemy && HolderOf(item) == null) then();
        }

        static bool CanReach(Pegasus p, PlayerControllerB who) => who != null && !who.isPlayerDead && (p.RiderPlayer == who || Vector3.Distance(who.transform.position, p.transform.position) <= Near + 2f);

        internal static void Load(Pegasus p, GrabbableObject item, PlayerControllerB who)
        {
            if (!Usable(p) || !CanReach(p, who) || !Fits(item)) return;
            p.StartCoroutine(OnceLetGo(item, () =>
            {
                if (!Usable(p) || !Space(p) || !Fits(item) || !item.grabbable || Vector3.Distance(item.transform.position, p.transform.position) > 15f) return;
                p.Bagged.Add(item.NetworkObjectId);
                Apply(p, null, who);
                Net.SendInfo(p);
            }));
        }

        internal static void TakeOut(Pegasus p, PlayerControllerB who)
        {
            if (!Usable(p) || !CanReach(p, who) || p.Bagged.Count == 0) return;
            Give(p, new List<Drop> { OnGround(p, p.Bagged[p.Bagged.Count - 1], 0) }, who);
        }

        internal static void Unload(Pegasus p, PlayerControllerB who)
        {
            if (!Usable(p) || !CanReach(p, who) || p.Bagged.Count == 0 || !ByShip(p)) return;
            var spots = ShipSpots();
            if (spots.Count == 0) { Plugin.Log.LogWarning("There's nowhere in the ship to unload the saddlebags"); return; }
            Give(p, p.Bagged.Select((id, n) =>
            {
                var at = spots[n % spots.Count];
                return new Drop { Id = id, X = at.x, Y = at.y, Z = at.z, Turn = Random.Range(0, 360), Ship = true };
            }).ToList(), who);
        }

        /// <summary>Host: everything in its bags goes on the ground around it.</summary>
        internal static void DropAll(Pegasus p)
        {
            if (p == null || p.Bagged.Count == 0) return;
            Give(p, p.Bagged.Select((id, n) => OnGround(p, id, n)).ToList(), p.RiderPlayer ?? Pegasus.Local);
        }

        /// <summary>Host: everything in its bags goes onto the ship's floor, as if U had been pressed (it's in the ship).</summary>
        internal static void IntoShip(Pegasus p)
        {
            if (p == null || p.Bagged.Count == 0) return;
            var spots = ShipSpots();
            if (spots.Count == 0) { DropAll(p); return; }
            Give(p, p.Bagged.Select((id, n) =>
            {
                var at = spots[n % spots.Count];
                return new Drop { Id = id, X = at.x, Y = at.y, Z = at.z, Turn = Random.Range(0, 360), Ship = true };
            }).ToList(), p.RiderPlayer ?? Pegasus.Local);
        }

        internal const int ItemMask = 268437760; // what the game lets items land on

        /// <summary>Somewhere on the ground around it. Each n tries a different side first.</summary>
        internal static Vector3 GroundNear(Pegasus p, int n)
        {
            var pos = p.transform.position;
            for (int i = 0; i < 8; i++)
            {
                var at = pos + Quaternion.Euler(0f, p.Yaw + 90f + (n + i) * 45f, 0f) * Vector3.forward * 1.3f;
                if (Physics.Linecast(pos + Vector3.up * 1.2f, at + Vector3.up * 1.2f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 120f, ItemMask, QueryTriggerInteraction.Ignore)) return hit.point;
            }
            return Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out var under, 120f, ItemMask, QueryTriggerInteraction.Ignore) ? under.point : pos;
        }

        static Drop OnGround(Pegasus p, ulong id, int n)
        {
            var at = GroundNear(p, n);
            return new Drop { Id = id, X = at.x, Y = at.y, Z = at.z, Turn = Random.Range(0, 360) };
        }

        static void Give(Pegasus p, List<Drop> drops, PlayerControllerB who)
        {
            foreach (var d in drops) p.Bagged.Remove(d.Id);
            Apply(p, drops, who);
            Net.SendInfo(p, drops, who);
        }

        /// <summary>Clear places on the ship's floor, in a random order.</summary>
        internal static List<Vector3> ShipSpots()
        {
            var sor = StartOfRound.Instance;
            var found = new List<Vector3>();
            var box = sor.shipInnerRoomBounds.bounds;
            var start = sor.playerSpawnPositions[0].position;
            if (!Physics.Raycast(start + Vector3.up * 0.8f, Vector3.down, out var floor, 4f, ItemMask, QueryTriggerInteraction.Ignore)) return found;
            for (float x = box.min.x + 0.6f; x <= box.max.x - 0.6f; x += 0.55f)
                for (float z = box.min.z + 0.6f; z <= box.max.z - 0.6f; z += 0.55f)
                {
                    // just above the floor, so it doesn't land on top of something
                    var from = new Vector3(x, floor.point.y + 0.9f, z);
                    if (Physics.CheckSphere(from, 0.2f, sor.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(from, Vector3.down, out var hit, 1.3f, ItemMask, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(hit.point.y - floor.point.y) < 0.15f) found.Add(hit.point);
                }
            return found.OrderBy(_ => Random.value).ToList();
        }

        // ---------------- what every game does ----------------
        /// <summary>Puts items in the bags or takes them out, until they match its list. "who" gets the credit for scrap brought to the ship.</summary>
        internal static void Apply(Pegasus p, List<Drop> drops, PlayerControllerB who)
        {
            if (drops != null)
                foreach (var d in drops)
                {
                    var item = Net.Find<GrabbableObject>(d.Id);
                    if (item == null) continue;
                    p.Packed.Remove(item);
                    Unpack(item, new Vector3(d.X, d.Y, d.Z), d.Turn, d.Ship, who);
                }
            foreach (var item in p.Packed.Where(g => g == null || !p.Bagged.Contains(g.NetworkObjectId)).ToList())
            {
                p.Packed.Remove(item);
                if (item != null && item.IsSpawned) Unpack(item, GroundNear(p, 0), 0, false, who);
            }
            foreach (var id in p.Bagged)
            {
                var item = Net.Find<GrabbableObject>(id);
                if (item != null && !p.Packed.Contains(item) && !item.isHeld) { Pack(p, item); p.Packed.Add(item); }
            }
            p.ToPack = p.Packed.Count < p.Bagged.Count; // some haven't reached this game yet, so it tries again soon
        }

        static void Pack(Pegasus p, GrabbableObject item)
        {
            if (item.isInShipRoom || item.isInElevator) Pegasus.Local.SetItemInElevator(false, false, item); // so it isn't still counted as collected
            item.transform.SetParent(StartOfRound.Instance.propsContainer, true);
            item.parentObject = p.Pack;
            item.grabbable = false; item.isInFactory = false; item.isPocketed = false;
            item.EnablePhysics(false); item.EnableItemMeshes(false);
        }

        static void Unpack(GrabbableObject item, Vector3 floor, int turn, bool ship, PlayerControllerB who)
        {
            var sor = StartOfRound.Instance;
            var parent = ship ? sor.elevatorTransform : sor.propsContainer;
            var rest = floor + Vector3.up * (item.itemProperties.verticalOffset + 0.04f); // where the game puts dropped items
            item.parentObject = null;
            item.transform.SetParent(parent, true);
            item.transform.localScale = item.originalScale;
            item.transform.position = rest + Vector3.up * 0.5f;
            item.grabbable = true; item.isInFactory = false; item.isHeld = item.isPocketed = item.heldByPlayerOnServer = false;
            item.EnablePhysics(true); item.EnableItemMeshes(true);
            item.startFallingPosition = parent.InverseTransformPoint(item.transform.position);
            item.targetFloorPosition = parent.InverseTransformPoint(rest);
            item.floorYRot = turn; item.fallTime = 0f; item.hasHitGround = false; item.reachedFloorTarget = false;
            (who != null ? who : Pegasus.Local).SetItemInElevator(ship, ship, item); // the game's own counting, so scrap is only counted once
            if (ship) RoundManager.Instance.CollectNewScrapForThisRound(item);
        }

        /// <summary>Its pegasus is going, so nothing can stay packed. The host normally empties it first.</summary>
        internal static void LetGo(Pegasus p)
        {
            foreach (var item in p.Packed)
                if (item != null && item.IsSpawned) Unpack(item, GroundNear(p, 0), 0, false, null);
            p.Packed.Clear(); p.Bagged.Clear();
        }
    }
}
