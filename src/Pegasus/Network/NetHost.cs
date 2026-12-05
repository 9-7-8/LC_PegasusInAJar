using System;
using System.Linq;
using GameNetcodeStuff;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>What the host does when asked, and what happens to pegasi as the ship leaves.</summary>
    internal static partial class Net
    {
        static void Do(Msg m, ulong who)
        {
            // a hit can kill its rider before we hear about it, so dead players count too
            var player = StartOfRound.Instance.allPlayerScripts.FirstOrDefault(x => (x.isPlayerControlled || x.isPlayerDead) && x.actualClientId == who);
            var p = Find<Pegasus>(m.Id);
            var jar = Find<Jar>(m.Id);
            var fig = jar == null ? Find<Figurine>(m.Id) : null;
            switch (m.What)
            {
                case "ask": if (p != null && p.Known) { SendInfoTo(p, who); SendHay(who); } break;
                case "askjar":
                    if (jar != null && jar.Peg != 0) { SendJar(jar, who); SendHay(who); }
                    else if (fig != null && fig.Peg > 0) SendFigurine(fig, who);
                    break;
                case "askhay": SendHay(who); break; // a player who has just joined: is the haynet up?
                case "ride":
                    if (p == null || player == null || !Riding.CanMount(player, p) || Vector3.Distance(player.transform.position, p.transform.position) > 8f) break;
                    if (p.Data.Wild) { Wild.JumpedOn(p, player, UnityEngine.Random.value); break; }
                    p.SetRider((int)player.playerClientId); SendInfo(p);
                    break;
                case "bail": if (p != null && player != null && p.RiderPlayer == player && Wild.CanBail(p)) Wild.OffInTheAir(p, false); break;
                case "thrown": if (p != null && player != null && p.RiderPlayer == player && p.Break == Breaking.Throws) Wild.OffInTheAir(p, true); break;
                case "hurt":
                    // the hit may have killed them, so they may not be riding it any more
                    if (p == null || player == null) break;
                    int n = (int)player.playerClientId;
                    if (p.Rider == n || p.LastRider == n && Time.time < p.LastRiderAt + 3f) Care.Hurt(p, Math.Min(m.Other, 100UL) / 100f);
                    break;
                case "load": if (p != null) Cargo.Load(p, Find<GrabbableObject>(m.Other), player); break;
                case "takeout": if (p != null) Cargo.TakeOut(p, player); break;
                case "unload": if (p != null) Cargo.Unload(p, player); break;
                case "fit":
                    Goods.Spend(Find<Saddlebag>(m.Other), p, player, () =>
                    {
                        if (p.Data.Wild || p.Dying || p.Data.Bags >= Cargo.MostBags) return false;
                        p.Data.Bags++; return true;
                    });
                    break;
                case "feed":
                    Goods.Spend(Find<Carrot>(m.Other), p, player, () =>
                    {
                        if (p.Data.Wild) { Wild.Tame(p); return true; }
                        if (p.Data.Food >= 0.995f) return false;
                        p.Data.Food = Mathf.Clamp01(p.Data.Food + Plugin.C.CarrotFood.Value / 100f); return true;
                    });
                    break;
                case "hay": if (player != null) Haynet.Buy(); break;
                case "off":
                    if (p != null && p.Rider >= 0 && player != null && p.RiderPlayer == player) { p.SetRider(-1); }
                    if (p != null) SendInfo(p);
                    break;
                case "open": if (jar != null && player != null) Open(jar, player); break;
                case "close": if (jar != null && player != null) Close(jar, Find<Pegasus>(m.Other), player); break;
            }
        }

        static void Open(Jar jar, PlayerControllerB player)
        {
            if (jar.Peg <= 0 || !Jar.CanOpen(player) || Vector3.Distance(jar.transform.position, player.transform.position) > 8f) return;
            var ahead = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f) * Vector3.forward;
            var at = player.transform.position + ahead * 2.5f;
            if (Physics.Linecast(player.transform.position + Vector3.up * 1.4f, at + Vector3.up * 1.4f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)
                || !Pegasus.Ground(at, 1.5f, 3f, out var hit)) { at = player.transform.position; Pegasus.Ground(at, 1f, 3f, out hit); }
            if (hit.collider != null) at.y = hit.point.y;
            LetOut(Store.Get(jar.Peg), at, player.transform.eulerAngles.y, jar);
            jar.isInFactory = false; // the game marks new items as indoors until they're picked up, and this one is being opened outdoors
            jar.Set(-1, null); SendJar(jar);
        }

        /// <summary>Host: puts this pegasus outdoors here. This is its jar, if it has one.</summary>
        internal static Pegasus LetOut(PegData data, Vector3 at, float yaw, Jar jar)
        {
            var go = Object.Instantiate(Pegasus.Prefab, at, Quaternion.Euler(0f, yaw, 0f));
            var p = go.GetComponent<Pegasus>();
            p.Data = data; p.Stamina = data.Stamina; p.Yaw = yaw; p.Home = at;
            data.Stays = data.Kept = false;
            if (jar != null) { p.JarId = jar.NetworkObjectId; jar.HomeOf = data.Id; }
            p.Mind.Start(at);
            go.GetComponent<NetworkObject>().Spawn(true);
            return p;
        }

        static void Close(Jar jar, Pegasus p, PlayerControllerB player)
        {
            if (jar.Peg > 0 || p == null || p.Rider >= 0 || p.Data == null || p.Data.Wild || p.Dead || p.Dying || p.Bagged.Count > 0 || player.isPlayerDead || Vector3.Distance(p.transform.position, player.transform.position) > Jar.Reach + 3f) return;
            PutIn(jar, p);
        }

        /// <summary>Host: this pegasus goes into this jar.</summary>
        static void PutIn(Jar jar, Pegasus p)
        {
            Cargo.DropAll(p); // only as the ship leaves: otherwise its bags have to be empty first
            p.Data.Stamina = p.Stamina; p.Data.Stays = p.Data.Kept = false;
            foreach (var j in Object.FindObjectsOfType<Jar>()) if (j == jar || j.HomeOf == p.Data.Id) j.HomeOf = 0;
            jar.Set(p.Data.Id, p.Data); SendJar(jar);
            p.Net_.Despawn(true);
        }

        static void SayPutAway() => Hud.Say("Put away in an empty jar on the ship");

        /// <summary>Where the ship stood as it started to take off (set in RoundPatches.TakingOff).</summary>
        internal static Vector3? LeftFrom;

        /// <summary>Host, as the ship leaves, if the setting is on: pegasi that are still outdoors go into empty jars in the
        /// ship, which the game will keep. Each one's own jar comes first. Then the ones nearest the ship get any other
        /// empty jars, and jars that are home to another pegasus are used last. Returns how many were put away.</summary>
        internal static int PutAway()
        {
            if (!IsHost || !Plugin.C.PutAway.Value || CompanyStay.Here) return 0;
            var jars = Object.FindObjectsOfType<Jar>().Where(j => j.Peg == -1 && j.IsSpawned && j.isInShipRoom && !j.deactivated).ToList();
            // where the ship stood: by now it has flown up, and distances from up there can put a far pegasus first (2026-12-05)
            var ship = LeftFrom ?? StartOfRound.Instance.elevatorTransform.position;
            int done = 0;
            var order = Pegasus.All.Where(p => p != null && p.Data != null && !p.Data.Wild && !p.Dead && !p.Dying && p.Net_ != null && p.Net_.IsSpawned)
                .OrderByDescending(p => jars.Any(j => j.HomeOf == p.Data.Id)).ThenBy(p => Vector3.Distance(p.transform.position, ship)).ToList();
            if (order.Count > 0)
                Plugin.Log.LogInfo($"Putting pegasi away into {jars.Count} empty jar(s), in this order: " + string.Join(", ", order.Select(p =>
                    $"{p.Data.Name} ({(jars.Any(j => j.HomeOf == p.Data.Id) ? "own jar, " : "")}{Vector3.Distance(p.transform.position, ship):0} m)"))
                    + $"; not counted: {string.Join(", ", Pegasus.All.Where(p => p != null && !order.Contains(p)).Select(p => $"{p.Data?.Name} (wild {p.Data?.Wild}, dead {p.Dead}, dying {p.Dying}, spawned {p.Net_ != null && p.Net_.IsSpawned})"))}");
            foreach (var p in order)
            {
                var jar = jars.FirstOrDefault(j => j.HomeOf == p.Data.Id) ?? jars.OrderBy(j => j.HomeOf == 0 ? 0 : 1).FirstOrDefault();
                if (jar == null) break;
                jars.Remove(jar);
                if (p.Rider >= 0) { p.SetRider(-1); SendInfo(p); }
                PutIn(jar, p);
                Plugin.Log.LogInfo($"{p.Data.Name} was put away as the ship left");
                done++;
            }
            if (done > 0)
            {
                SayPutAway();
                foreach (var c in Others.ToList())
                    using (var w = new FastBufferWriter(4, Allocator.Temp)) { w.WriteValueSafe(done); NM.CustomMessagingManager.SendNamedMessage(MAway, c, w, NetworkDelivery.ReliableSequenced); }
            }
            return done;
        }

        /// <summary>Host: every pegasus still outdoors is left behind, for good unless this is somewhere that keeps them.</summary>
        internal static void LeaveBehind()
        {
            if (!IsHost) return;
            PutAway();
            bool keeps = CompanyStay.Here;
            if (keeps) CompanyStay.Remember();
            foreach (var p in Pegasus.All.ToList())
            {
                // One that's just gone into a jar is still in this list until the end of the frame. It must keep its details
                if (p == null || p.Net_ == null || !p.Net_.IsSpawned) continue;
                Plugin.Log.LogInfo($"{p.Data?.Name} {(keeps ? "is staying at the Company" : "was left behind")}");
                if (p.Rider >= 0) { p.SetRider(-1); SendInfo(p); }
                Cargo.DropAll(p);
                if (p.Data != null && !keeps) Store.All.Remove(p.Data.Id);
                p.Net_.Despawn(true);
            }
        }
    }
}
