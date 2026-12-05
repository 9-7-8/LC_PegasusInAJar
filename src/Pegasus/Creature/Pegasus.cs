using System.Collections.Generic;
using GameNetcodeStuff;
using NetworkPrefabs = LethalLib.Modules.NetworkPrefabs;
using Unity.Netcode;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>One pegasus outdoors. Whoever rides it moves it (the host does when nobody is riding), and everyone else follows along.</summary>
    internal partial class Pegasus : MonoBehaviour
    {
        internal static GameObject Prefab;
        internal static readonly List<Pegasus> All = new List<Pegasus>();

        internal NetworkObject Net_;
        internal ulong Id => Net_.NetworkObjectId;
        internal PegData Data;              // the host's; a copy on other players' games
        internal int Rider = -1;            // the rider's player number
        internal bool Known;                // we've heard from the host about it
        internal Vector3 Vel;
        internal float Yaw, Stamina = 1f;   // stamina: 0 to 1
        internal bool Air;
        internal Vector3 Home;              // host: where its jar is
        internal ulong JarId;               // host
        internal readonly Mind Mind = new Mind();

        // what's in its saddlebags: the host's list, and the items that are packed away on this game (see Cargo)
        internal readonly List<ulong> Bagged = new List<ulong>();
        internal readonly List<GrabbableObject> Packed = new List<GrabbableObject>();
        internal bool ToPack;
        internal Transform Pack;
        // dying is gliding down to land, and then it's dead (see Care)
        internal bool Dying, Dead; internal float DyingSince;
        // being tamed (see Wild)
        internal Breaking Break; internal float BreakTop, BreakSince, BreakFrom, BuckAgain, RestUntil;
        internal bool BreakStarted, SaidThrown;
        internal Vector3 MountedAt;         // host: where it was when its rider jumped on, for going back after a failed try
        internal bool Fall;                 // its rider is coming off wherever they are, instead of being put on the ground
        internal bool Thrown;               // and it threw them (see Throw)
        internal bool Deadly;               // the host's roll for this ride: if it throws its rider, the fall kills (see Throw)
        internal int LastRider = -1; internal float LastRiderAt;

        AudioSource speaker;
        float packAt, careAt, lastFood = 1f, lastHealth = 1f, lastPhase;
        bool lastWild; Breaking lastBreak; string lastClip;

        Transform look;
        /// <summary>The way its body leans.</summary>
        internal Transform Back => look;
        internal PegAnim Anim;
        float bank, pitch, sendAt, sinceTakeOff, askAt, checkAt;
        Vector3 netPos; float netAt; bool heard;
        /// <summary>Where it really is: our own place for it if we're moving it, otherwise the last place we heard.</summary>
        internal Vector3 Where => Mine || !heard ? transform.position : netPos;

        internal const float Radius = 0.6f, Tall = 2.5f, TallRidden = 3.5f, Seat = 0.85f, SeatBack = 0.45f, StepUp = 0.6f;

        internal static void Register()
        {
            Prefab = NetworkPrefabs.CreateNetworkPrefab("Pegasus_Pegasus");
            Prefab.AddComponent<Pegasus>();
            Prefab.AddComponent<Findable>();
            NetworkPrefabs.RegisterNetworkPrefab(Prefab);
        }

        static int Solid => StartOfRound.Instance.collidersAndRoomMaskAndDefault;
        internal static PlayerControllerB Local => StartOfRound.Instance != null ? StartOfRound.Instance.localPlayerController : null;
        internal PlayerControllerB RiderPlayer => Rider >= 0 && Rider < StartOfRound.Instance.allPlayerScripts.Length ? StartOfRound.Instance.allPlayerScripts[Rider] : null;
        internal static Pegasus RiddenBy(PlayerControllerB p)
        {
            if (p != null) foreach (var x in All) if (x.Rider >= 0 && x.RiderPlayer == p) return x;
            return null;
        }
        bool Mine => Rider >= 0 ? RiderPlayer == Local : Net.IsHost;

        /// <summary>Whether this place (its feet) is inside the ship's room: the same box the game uses for players and items.</summary>
        internal static bool InShip(Vector3 at)
        {
            var box = StartOfRound.Instance != null ? StartOfRound.Instance.shipInnerRoomBounds : null;
            return box != null && box.bounds.Contains(at + Vector3.up * 0.3f);
        }
        internal bool InShipNow => InShip(transform.position);

        /// <summary>Where the rider's feet go: behind the wings, so its neck doesn't fill their view.</summary>
        internal Vector3 SeatAt => transform.position + Vector3.up * Seat - transform.forward * SeatBack;

        // ---------------- starting and ending ----------------
        void Awake()
        {
            Net_ = GetComponent<NetworkObject>();
            Pack = new GameObject("Pack").transform;
            Pack.SetParent(transform, false); Pack.localPosition = new Vector3(0f, 1.6f, -0.6f); // the middle of its back
        }

        void Start()
        {
            All.Add(this);
            lastYaw = Yaw = transform.eulerAngles.y;
            netPos = transform.position;
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);
            Anim = Model.Build(look, Model.Scale, 0, Data?.Coat ?? 0);
            speaker = Sounds.Speaker(gameObject);
            if (Data != null) { lastFood = Data.Food; lastHealth = Data.Health; lastWild = Data.Wild; }
            if (Net.IsHost) { Known = true; Net.SendInfo(this); }
        }

        void OnDestroy()
        {
            if (Rider >= 0 && RiderPlayer == Local) Riding.Off(this, false);
            All.Remove(this);
            if (StartOfRound.Instance != null && Local != null) Cargo.LetGo(this);
        }

        /// <summary>Everyone: what it's doing with someone on its back, if it's wild.</summary>
        internal void SetBreak(Breaking what, float top)
        {
            if (what == Break) return;
            Break = what; BreakTop = top; BreakSince = Time.time; BreakStarted = SaidThrown = false; BuckAgain = 0f;
        }

        /// <summary>Everyone: this player is riding now (-1 = nobody).</summary>
        internal void SetRider(int who)
        {
            if (who == Rider) return;
            bool wasMe = Rider >= 0 && RiderPlayer == Local;
            if (Rider >= 0) { LastRider = Rider; LastRiderAt = Time.time; }
            Rider = who;
            bool isMe = Rider >= 0 && RiderPlayer == Local;
            if (wasMe && !isMe) Riding.Off(this, !Fall);
            if (isMe && !wasMe) Riding.On(this);
            heard = false; netPos = transform.position;
            Mind.Reset(this);
        }

        // ---------------- every frame ----------------
        void Update()
        {
            var sor = StartOfRound.Instance;
            if (sor == null || !Net_.IsSpawned) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (!Known && Time.time >= askAt) { askAt = Time.time + 2f; Net.Act("ask", Id); }
            if (ToPack && Time.time >= packAt) { packAt = Time.time + 1f; Cargo.Apply(this, null, null); }
            if (Net.IsHost)
            {
                HostChecks();
                Wild.Tick(this); Care.Tick(this, dt);
                if (Time.time >= careAt) { careAt = Time.time + 1f; Net.SendCare(this); }
            }
            if (Data != null) { Anim.SetCoat(Data.Coat); Anim.SetBags(Data.Bags); Notice(); }
            if (Dead)
            {
                Vel = Vector3.zero; Air = false;
                Anim.Play("die", 1f, 0.25f);
                if (Net.IsHost && Time.time >= sendAt) { sendAt = Time.time + 1f; Net.SendState(this); }
                else if (!Net.IsHost && heard) transform.position = netPos;
                return;
            }

            if (Mine)
            {
                if (Rider >= 0) { if (Break != Breaking.No) Wild.Steer(this, dt); else Riding.Steer(this, dt); }
                else if (Dying) Drive(Vector3.down * 4f, 6f, 6f, dt);
                else Mind.Think(this, dt);
                if (Air) { sinceTakeOff += dt; Stamina -= Rider >= 0 && Break == Breaking.No ? dt / Plugin.C.Stamina.Value : 0f; }
                else Stamina += dt / Plugin.C.Rest.Value;
                Stamina = Mathf.Clamp01(Stamina);
                if (Rider >= 0 || !Mind.Ghost && !Mind.AtJar) Turn(Yaw); // something may have moved it close to a wall
                transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
                if (Time.time >= sendAt) { sendAt = Time.time + 1f / 15f; Net.SendState(this); }
            }
            else if (heard)
            {
                // Where it should be by now, allowing for the time since we last heard
                var to = netPos + Vel * Mathf.Min(Time.time - netAt, 0.25f);
                float far = Vector3.Distance(transform.position, to);
                transform.position = far > 12f ? to : Vector3.Lerp(transform.position, to, 1f - Mathf.Exp(-12f * dt));
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, Yaw, 0f), 1f - Mathf.Exp(-10f * dt));
            }
            Animate(dt);
        }

        internal void Heard(Vector3 pos, Vector3 vel, float yaw, bool air, float stamina)
        {
            netPos = pos; Vel = vel; Yaw = yaw; Air = air; Stamina = stamina; netAt = Time.time; heard = true;
            if (Net.IsHost && Rider >= 0) Mind.Reset(this);
        }

        /// <summary>Everyone: the messages and sounds for what's changed since the last frame.</summary>
        void Notice()
        {
            Care.Warn(this, lastFood, Data.Food);
            if (Data.Food > lastFood + 0.02f) Sounds.Play(speaker, "munch", 0.8f);
            if (Data.Health < lastHealth - 0.01f || Break != lastBreak && Break != Breaking.No) Sounds.Play(speaker, "neigh", 1f);
            if (lastWild && !Data.Wild)
            {
                Sounds.Play(speaker, "snort", 1f);
                if (Local != null && Vector3.Distance(Local.transform.position, transform.position) < 10f) Hud.Say("It's tame now!");
            }
            lastFood = Data.Food; lastHealth = Data.Health; lastWild = Data.Wild; lastBreak = Break;
        }

        void HostChecks()
        {
            if (Time.time < checkAt || Dead) return;
            checkAt = Time.time + 0.25f;
            if (Bagged.RemoveAll(id => Net.Find<GrabbableObject>(id) == null) > 0) { Cargo.Apply(this, null, null); Net.SendInfo(this); } // something else removed them
            if (Rider >= 0)
            {
                var p = RiderPlayer;
                if (p == null || !p.isPlayerControlled || p.isPlayerDead || p.isInsideFactory || p.inAnimationWithEnemy != null || Fox.Has(p)) { SetRider(-1); Net.SendInfo(this); }
            }
            // Home is where the jar was last put down outdoors
            var jar = Net.Find<Jar>(JarId);
            if (jar != null && !jar.isHeld && !jar.isHeldByEnemy && !jar.isInFactory && !jar.isInShipRoom && jar.reachedFloorTarget)
                Home = jar.transform.position;
        }

        float lastYaw;
        void Animate(float dt)
        {
            var flat = new Vector3(Vel.x, 0f, Vel.z);
            float speed = flat.magnitude, full = Mathf.Max(1f, Riding.RunSpeed(Local));
            if (Break != Breaking.No && speed < 1.5f && Mathf.Abs(Vel.y) < 1.5f) { Anim.Play("buck", 1f, 0.2f); Anim.Again(); }
            else if (Air)
            {
                if (Vel.y < -2.2f && speed > 1f || Vel.y < -4f) Anim.Play("glide", 1f);
                else if (speed < 2.5f) Anim.Play("hover", 1.1f + Mathf.Clamp(Vel.y, 0f, 5f) * 0.08f);
                else Anim.Play("fly", Mathf.Lerp(1f, 1.5f, speed / full));
            }
            else if (speed < 0.25f) Anim.Play(Rider < 0 && Mind.Grazing ? "graze" : "idle", 1f, 0.5f);
            else if (speed < 3.5f) Anim.Play("walk", speed / (Model.WalkSpeed * Model.Scale), 0.25f);
            else Anim.Play("gallop", Mathf.Lerp(1.2f, 2.3f, speed / full), 0.25f);

            Beats();
            float yaw = transform.eulerAngles.y;
            float turn = dt > 0f ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0f;
            lastYaw = yaw;
            float wantBank = Air ? Mathf.Clamp(-turn * speed / full * 0.28f, -28f, 28f) : Mathf.Clamp(-turn * speed / full * 0.08f, -8f, 8f);
            float wantPitch = Air ? Mathf.Clamp(-Vel.y * 2.2f, -18f, 18f) : 0f;
            bank = Mathf.Lerp(bank, wantBank, 1f - Mathf.Exp(-4f * dt));
            pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-4f * dt));
            look.localRotation = Quaternion.Euler(pitch, 0f, bank);
        }

        /// <summary>Wing beats and hoofbeats, in time with its animations.</summary>
        void Beats()
        {
            float now = Anim.Phase; string clip = Anim.Current;
            if (clip != lastClip) { lastClip = clip; lastPhase = now; return; }
            bool At(float beat) => lastPhase <= now ? beat > lastPhase && beat <= now : beat > lastPhase || beat <= now;
            if (clip == "fly" || clip == "hover") { if (At(0.15f)) Sounds.Play(speaker, "flap", 0.7f); }
            else if (clip == "gallop") { foreach (var b in gallop) if (At(b)) Sounds.Play(speaker, "hoof", 0.55f, 0.12f); }
            else if (clip == "walk") { foreach (var b in walk) if (At(b)) Sounds.Play(speaker, "hoof", 0.25f, 0.12f); }
            lastPhase = now;
        }
        static readonly float[] gallop = { 0.05f, 0.2f, 0.35f, 0.5f }, walk = { 0f, 0.25f, 0.5f, 0.75f };
    }
}
