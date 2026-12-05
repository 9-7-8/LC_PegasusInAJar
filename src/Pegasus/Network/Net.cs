using System;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using Newtonsoft.Json;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Messages between the host and the other players.</summary>
    internal static partial class Net
    {
        class Msg
        {
            public string What; public ulong Id, Other; public int Rider = -1, Peg, By = -1; public PegData Data;
            public ulong[] Bagged; public List<Cargo.Drop> Drops; public bool Dead, Dying, Fall, Thrown, Deadly; public Breaking Break; public float BreakTop, RestFor;
        }
        const string MAct = "Pegasus.Act", MInfo = "Pegasus.Info", MJar = "Pegasus.Jar", MState = "Pegasus.State", MAway = "Pegasus.Away", MCare = "Pegasus.Care", MHay = "Pegasus.Hay";

        static NetworkManager NM => NetworkManager.Singleton;
        internal static bool IsHost => NM != null && NM.IsServer;

        internal static T Find<T>(ulong id) where T : Component =>
            NM?.SpawnManager != null && NM.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null ? no.GetComponent<T>() : null;

        internal static void Init()
        {
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            foreach (var n in new[] { MAct, MInfo, MJar, MState, MAway, MCare, MHay }) cm.UnregisterNamedMessageHandler(n);
            cm.RegisterNamedMessageHandler(MAct, (who, r) =>
            {
                if (!IsHost) return;
                var m = Read(r);
                if (m != null) Do(m, who);
            });
            cm.RegisterNamedMessageHandler(MInfo, (who, r) =>
            {
                if (IsHost || who != NetworkManager.ServerClientId) return;
                var m = Read(r); var p = m == null ? null : Find<Pegasus>(m.Id);
                if (p == null) return; // not here yet: it asks once it is
                p.Known = true; p.Data = m.Data;
                p.Dying = m.Dying; p.RestUntil = Time.time + m.RestFor;
                p.SetBreak(m.Break, m.BreakTop);
                p.Fall = m.Fall; p.Thrown = m.Thrown; p.Deadly = m.Deadly; p.SetRider(m.Rider); p.Fall = p.Thrown = false;
                p.Dead = m.Dead;
                p.Bagged.Clear(); if (m.Bagged != null) p.Bagged.AddRange(m.Bagged);
                var players = StartOfRound.Instance.allPlayerScripts;
                Cargo.Apply(p, m.Drops, m.By >= 0 && m.By < players.Length ? players[m.By] : null);
            });
            cm.RegisterNamedMessageHandler(MJar, (who, r) =>
            {
                if (IsHost || who != NetworkManager.ServerClientId) return;
                var m = Read(r);
                if (m == null) return;
                var jar = Find<Jar>(m.Id);
                if (jar != null) jar.Set(m.Peg, m.Data); else Find<Figurine>(m.Id)?.Set(m.Peg, m.Data);
            });
            cm.RegisterNamedMessageHandler(MCare, (who, r) =>
            {
                if (IsHost || who != NetworkManager.ServerClientId) return;
                r.ReadValueSafe(out ulong id); r.ReadValueSafe(out float food); r.ReadValueSafe(out float health);
                var p = Find<Pegasus>(id);
                if (p?.Data != null) { p.Data.Food = food; p.Data.Health = health; }
            });
            cm.RegisterNamedMessageHandler(MHay, (who, r) =>
            {
                if (IsHost || who != NetworkManager.ServerClientId) return;
                r.ReadValueSafe(out float hay);
                bool up = true; // a host on 0.1.3 or older doesn't say: its net was always up
                if (r.Position < r.Length) r.ReadValueSafe(out up);
                if (!Haynet.Heard) { Haynet.Heard = true; Plugin.Log.LogInfo($"The host says the haynet is {(up ? "up" : "not up yet")}"); }
                Haynet.Set(hay, up);
            });
            cm.RegisterNamedMessageHandler(MAway, (who, r) => { if (!IsHost && who == NetworkManager.ServerClientId) SayPutAway(); });
            cm.RegisterNamedMessageHandler(MState, (who, r) =>
            {
                r.ReadValueSafe(out ulong id); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out Vector3 vel);
                r.ReadValueSafe(out float yaw); r.ReadValueSafe(out bool air); r.ReadValueSafe(out float stamina);
                var p = Find<Pegasus>(id);
                if (p == null) return;
                if (IsHost)
                {
                    // Only its rider can move it
                    if (p.Rider < 0 || p.RiderPlayer == null || p.RiderPlayer.actualClientId != who) return;
                }
                else if (who != NetworkManager.ServerClientId || p.Rider >= 0 && p.RiderPlayer == Pegasus.Local) return;
                if (Bad(pos) || Bad(vel) || float.IsNaN(yaw) || float.IsNaN(stamina)) return;
                p.Heard(pos, vel, yaw, air, Mathf.Clamp01(stamina));
                if (IsHost) ToOthers(p, who);
            });
        }

        static bool Bad(Vector3 v) => float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z);

        static Msg Read(FastBufferReader r)
        {
            try { r.ReadValueSafe(out string s); return JsonConvert.DeserializeObject<Msg>(s); }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't read a message: {e.Message}"); return null; }
        }

        static void Send(string name, Msg m, ulong to)
        {
            if (NM?.CustomMessagingManager == null) return;
            var s = JsonConvert.SerializeObject(m);
            using (var w = new FastBufferWriter(s.Length * 2 + 16, Allocator.Temp))
            {
                w.WriteValueSafe(s);
                NM.CustomMessagingManager.SendNamedMessage(name, to, w, NetworkDelivery.ReliableSequenced);
            }
        }

        static IEnumerable<ulong> Others => NM.ConnectedClientsIds.Where(c => c != NM.LocalClientId);

        /// <summary>Asks the host to do something. Id is the pegasus or jar, and other is the pegasus to put in a jar.</summary>
        internal static void Act(string what, ulong id, ulong other = 0)
        {
            var m = new Msg { What = what, Id = id, Other = other };
            if (IsHost) Do(m, NM.LocalClientId); else Send(MAct, m, NetworkManager.ServerClientId);
        }

        /// <summary>Tells everyone about a pegasus. "drops" is what's just been taken out of its bags, and who did it.</summary>
        internal static void SendInfo(Pegasus p, List<Cargo.Drop> drops = null, PlayerControllerB by = null)
        {
            if (p.Net_ == null || !p.Net_.IsSpawned) return;
            foreach (var c in Others.ToList()) SendInfoTo(p, c, drops, by);
        }

        static void SendInfoTo(Pegasus p, ulong to, List<Cargo.Drop> drops = null, PlayerControllerB by = null) => Send(MInfo, new Msg
        {
            Id = p.Id, Rider = p.Rider, Data = p.Data, Dead = p.Dead, Dying = p.Dying, Fall = p.Fall, Thrown = p.Thrown, Deadly = p.Deadly, Break = p.Break, BreakTop = p.BreakTop,
            RestFor = Mathf.Max(0f, p.RestUntil - Time.time), Bagged = p.Bagged.ToArray(), Drops = drops, By = by != null ? (int)by.playerClientId : -1,
        }, to);

        internal static void SendCare(Pegasus p)
        {
            if (p.Data == null) return;
            foreach (var c in Others.ToList())
                using (var w = new FastBufferWriter(32, Allocator.Temp))
                {
                    w.WriteValueSafe(p.Id); w.WriteValueSafe(p.Data.Food); w.WriteValueSafe(p.Data.Health);
                    NM.CustomMessagingManager.SendNamedMessage(MCare, c, w, NetworkDelivery.ReliableSequenced);
                }
        }

        /// <summary>Host: tells everyone how much hay there is, and whether the net is up.</summary>
        internal static void SendHay() { foreach (var c in Others.ToList()) SendHay(c); }
        static void SendHay(ulong to)
        {
            using (var w = new FastBufferWriter(8, Allocator.Temp))
            {
                w.WriteValueSafe(Haynet.Hay); w.WriteValueSafe(Haynet.Up);
                NM.CustomMessagingManager.SendNamedMessage(MHay, to, w, NetworkDelivery.ReliableSequenced);
            }
        }

        /// <summary>Host: tells everyone which pegasus a figurine is (the same message as a jar's).</summary>
        internal static void SendFigurine(Figurine f) { foreach (var c in Others.ToList()) SendFigurine(f, c); }
        internal static void SendFigurine(Figurine f, ulong to) => Send(MJar, new Msg { Id = f.NetworkObjectId, Peg = f.Peg, Data = f.Peg > 0 ? Store.Get(f.Peg) : null }, to);

        internal static void SendJar(Jar j) { foreach (var c in Others.ToList()) SendJar(j, c); }
        static void SendJar(Jar j, ulong to) => Send(MJar, new Msg { Id = j.NetworkObjectId, Peg = j.Peg, Data = j.Peg > 0 ? Store.Get(j.Peg) : null }, to);

        internal static void SendState(Pegasus p)
        {
            if (NM?.CustomMessagingManager == null) return;
            if (IsHost) ToOthers(p, NM.LocalClientId);
            else using (var w = State(p)) NM.CustomMessagingManager.SendNamedMessage(MState, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced);
        }

        static void ToOthers(Pegasus p, ulong except)
        {
            foreach (var c in Others.ToList())
                if (c != except)
                    using (var w = State(p)) NM.CustomMessagingManager.SendNamedMessage(MState, c, w, NetworkDelivery.UnreliableSequenced);
        }

        static FastBufferWriter State(Pegasus p)
        {
            var w = new FastBufferWriter(64, Allocator.Temp);
            w.WriteValueSafe(p.Id); w.WriteValueSafe(p.Where); w.WriteValueSafe(p.Vel);
            w.WriteValueSafe(p.Yaw); w.WriteValueSafe(p.Air); w.WriteValueSafe(p.Stamina);
            return w;
        }
    }
}
