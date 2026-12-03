using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using NetworkPrefabs = LethalLib.Modules.NetworkPrefabs;
using Unity.Netcode;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>LethalLib marks its prefabs HideAndDontSave, and copies inherit that, so the game's searches miss them. This takes the mark off each copy.</summary>
    internal class Findable : MonoBehaviour { void Awake() { gameObject.hideFlags = HideFlags.None; } }

    /// <summary>One pegasus outdoors. Whoever rides it moves it (the host does when nobody is riding), and everyone else follows along.</summary>
    internal class Pegasus : MonoBehaviour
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
        internal bool Fall;                 // its rider is coming off wherever they are, instead of being put on the ground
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

        // ---------------- moving ----------------
        /// <summary>Moves towards this velocity. In the air it can go any way; on the ground only the sideways part counts.</summary>
        internal void Drive(Vector3 want, float faster, float slower, float dt)
        {
            var flat = new Vector3(Vel.x, 0f, Vel.z); var wantFlat = new Vector3(want.x, 0f, want.z);
            bool slowing = wantFlat.sqrMagnitude < 0.01f;
            flat = Vector3.MoveTowards(flat, wantFlat, (slowing ? slower : faster) * dt);
            float y = Vel.y;
            if (Air) y = Mathf.MoveTowards(y, want.y, (Mathf.Abs(want.y) < 0.01f ? slower : faster) * dt);
            else y = 0f;
            Vel = new Vector3(flat.x, y, flat.z);
            KeepInBounds(dt);
            if (Air) FlyStep(dt); else WalkStep(dt);
        }

        internal void TakeOff(float up)
        {
            if (Air) return;
            Air = true; sinceTakeOff = 0f; Vel.y = up;
        }

        float Height => Rider >= 0 ? TallRidden : Tall;

        /// <summary>The ground under it: from this far above its feet to this far below.</summary>
        internal static bool Ground(Vector3 at, float above, float below, out RaycastHit hit) =>
            Physics.SphereCast(at + Vector3.up * (above + 0.3f), 0.3f, Vector3.down, out hit, above + below, Solid, QueryTriggerInteraction.Ignore);

        // Its body is much longer than it's wide. The upright shape in the middle is what it stands on, and these are the rest:
        // its head and neck, and its rump. Each is a ball this far forwards, this high and this big. (Its wings can still go through things.)
        internal struct End { public float Forward, Up, Size; }
        internal static readonly End[] Ends =
        {
            new End { Forward = 1.08f, Up = 2.15f, Size = 0.40f },
            new End { Forward = -0.95f, Up = 1.50f, Size = 0.42f },
        };
        internal static Vector3 EndAt(Vector3 pos, float yaw, End e) => pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, e.Up, e.Forward);

        /// <summary>How far this end of it is into something, facing this way (m): 0 if there's room for all of it. It looks
        /// from the middle of its body, so a wall in between counts too.</summary>
        internal static float Into(Vector3 pos, float yaw, End e)
        {
            var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Mathf.Sign(e.Forward);
            float far = Mathf.Abs(e.Forward);
            return Physics.SphereCast(pos + Vector3.up * e.Up, e.Size, dir, out var hit, far, Solid, QueryTriggerInteraction.Ignore) ? far - hit.distance : 0f;
        }

        /// <summary>Turns to face this way. If its head or rump would go into something, it steps away to make room. If there
        /// isn't any, it doesn't turn. Returns whether it turned.</summary>
        internal bool Turn(float yaw)
        {
            var was = transform.position; float wasYaw = transform.eulerAngles.y;
            var pos = was;
            for (int i = 0; i < 3; i++)
            {
                float most = 0f; var push = Vector3.zero;
                foreach (var e in Ends)
                {
                    float into = Into(pos, yaw, e);
                    if (into <= most) continue;
                    most = into; push = Quaternion.Euler(0f, yaw, 0f) * Vector3.back * (Mathf.Sign(e.Forward) * (into + 0.02f));
                }
                if (most < 0.01f) break;
                pos = Sweep(pos, push, Air ? 0f : StepUp, yaw, false);
            }
            float left = Ends.Max(e => Into(pos, yaw, e)), before = Ends.Max(e => Into(was, wasYaw, e));
            // It can always turn to somewhere no worse than where it is, so it can't get stuck
            if (left > 0.05f && left > before + 0.001f) { Yaw = wasYaw; return false; }
            Yaw = yaw;
            if (pos != was) transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return true;
        }

        /// <summary>Moves its body, sliding along whatever it meets. "raise" lets it pass over low things like steps.</summary>
        Vector3 Sweep(Vector3 pos, Vector3 move, float raise, float yaw, bool slide = true)
        {
            for (int i = 0; i < 4 && move.sqrMagnitude > 1e-7f; i++)
            {
                float dist = move.magnitude; var dir = move / dist;
                var low = pos + Vector3.up * (Radius + raise); var high = pos + Vector3.up * Mathf.Max(Radius + raise + 0.01f, Height - Radius);
                bool any = Physics.CapsuleCast(low, high, Radius, dir, out var hit, dist + 0.03f, Solid, QueryTriggerInteraction.Ignore);
                foreach (var e in Ends)
                    if (Physics.SphereCast(EndAt(pos, yaw, e), e.Size, dir, out var h, dist + 0.03f, Solid, QueryTriggerInteraction.Ignore) && (!any || h.distance < hit.distance)) { hit = h; any = true; }
                if (!any) { pos += move; break; }
                float go = Mathf.Clamp(hit.distance - 0.03f, 0f, dist);
                pos += dir * go;
                if (!slide) break;
                var n = hit.normal;
                if (!Air) { n.y = 0f; if (n.sqrMagnitude < 0.001f) break; n.Normalize(); }
                move = Vector3.ProjectOnPlane(dir * (dist - go), n);
                if (Vector3.Dot(Vel, n) < 0f) Vel = Vector3.ProjectOnPlane(Vel, n);
            }
            return pos;
        }

        void WalkStep(float dt)
        {
            var from = transform.position;
            var pos = Sweep(from, new Vector3(Vel.x, 0f, Vel.z) * dt, StepUp, transform.eulerAngles.y);
            if (Ground(pos, StepUp + 0.4f, 1f, out var hit))
            {
                if (hit.normal.y < 0.55f && hit.point.y > from.y + 0.02f) { Vel = Vector3.zero; return; } // too steep to climb
                pos.y = Mathf.Lerp(pos.y, hit.point.y, 1f - Mathf.Exp(-18f * dt));
                if (Mathf.Abs(pos.y - hit.point.y) < 0.01f) pos.y = hit.point.y;
            }
            else if (Vel.sqrMagnitude > 0.01f || !Ground(pos, StepUp + 0.4f, 3f, out _)) { Air = true; sinceTakeOff = 1f; } // off an edge: it spreads its wings
            transform.position = pos;
        }

        void FlyStep(float dt)
        {
            var pos = Sweep(transform.position, Vel * dt, 0f, transform.eulerAngles.y);
            if (sinceTakeOff > 0.4f && Vel.y <= 0.05f && Ground(pos, 0.5f, 0.2f, out var hit) && hit.normal.y > 0.55f && (Vel.y < -0.3f || hit.point.y > pos.y - 0.05f))
            {
                Air = false; Vel.y = 0f; pos.y = hit.point.y;
            }
            transform.position = pos;
        }

        /// <summary>Slows it, then turns it back, near the edges of the moon and at the height limit.</summary>
        void KeepInBounds(float dt)
        {
            if (!Area.Known) return;
            var p = transform.position;
            float push = 20f * dt;
            if (p.x < Area.Min.x && Vel.x < 4f) Vel.x += push; else if (p.x > Area.Max.x && Vel.x > -4f) Vel.x -= push;
            if (p.z < Area.Min.z && Vel.z < 4f) Vel.z += push; else if (p.z > Area.Max.z && Vel.z > -4f) Vel.z -= push;
            if (Air && p.y > Area.Max.y && Vel.y > -3f) Vel.y -= push;
            // Fell through the world: back to its home
            if (p.y < Area.Min.y - 40f) { transform.position = Home != Vector3.zero ? Home : Area.Ship; Vel = Vector3.zero; Air = false; }
        }

        internal void Place(Vector3 pos) { transform.position = pos; }
    }

    /// <summary>How far pegasi can go on this moon: around its outdoor monster points and the ship.</summary>
    internal static class Area
    {
        internal static bool Known;
        internal static Vector3 Min, Max, Ship;
        internal const float Edge = 35f;

        internal static void Work()
        {
            Known = false;
            var sor = StartOfRound.Instance;
            var points = GameObject.FindGameObjectsWithTag("OutsideAINode").Select(g => g.transform.position).ToList();
            Ship = sor.outsideShipSpawnPosition.position;
            if (points.Count == 0) { Plugin.Log.LogInfo("No outdoor points on this moon, so pegasi can go 200 m from the ship"); points.Add(Ship + new Vector3(200f, 0f, 200f)); points.Add(Ship - new Vector3(200f, 0f, 200f)); }
            points.Add(Ship);
            Min = points.Aggregate(Vector3.Min) - Vector3.one * Edge;
            Max = points.Aggregate(Vector3.Max) + new Vector3(Edge, Plugin.C.MaxHeight.Value, Edge);
            Known = true;
            Plugin.Log.LogInfo($"Pegasi can go from {Min} to {Max}");
        }
    }

    /// <summary>The host's pegasus when nobody is riding it: it wanders near its jar, and goes back exactly to it every 1 to 3 minutes.
    /// It stays out of hazards (see Hazard). If its jar is in one, it goes back to right above its jar instead.</summary>
    internal class Mind
    {
        internal enum Doing { Wait, Go, Return, GoEat, Eat }
        internal Doing Now = Doing.Wait;
        internal bool Grazing { get; private set; }
        internal float ReturnAt;         // when it next goes back
        internal bool AtJar;             // waiting exactly at its jar
#if DEBUG
        internal int Returns;            // how many times it has got there (for the test)
#endif
        Vector3 target, centre, stuckPos, homeAt;
        float until, stuckAt, waitFrom, hungryAt, lookAt, stepAt;
        internal bool HoverHome { get; private set; } // its jar is in a hazard, so it hovers above it
        bool fly, hoverThere, ghost;
        internal bool Ghost => ghost || Now == Doing.Return && homing; // passing through things, or on the exact last bit of the way home
        bool homing;
        readonly UnityEngine.AI.NavMeshPath path = new UnityEngine.AI.NavMeshPath();
        Vector3[] corners; int corner;

        internal void Reset(Pegasus p)
        {
            Now = Doing.Wait; Grazing = false; corners = null; ghost = homing = AtJar = false;
            waitFrom = Time.time; until = Time.time + 2f;
            centre = p.transform.position;
            NextReturn();
        }

        /// <summary>It's just come out of its jar here.</summary>
        internal void Start(Vector3 at) { centre = at; Now = Doing.Wait; waitFrom = Time.time; until = Time.time + 4f; NextReturn(); }

        internal void NextReturn()
        {
            float a = Plugin.C.ReturnMin.Value, b = Plugin.C.ReturnMax.Value;
            ReturnAt = Time.time + Random.Range(Mathf.Min(a, b), Mathf.Max(a, b));
        }

        internal void Think(Pegasus p, float dt)
        {
            var pos = p.transform.position;
            if (p.Home == Vector3.zero) p.Home = pos;
            if (Now != Doing.Return && Time.time >= ReturnAt) Begin(p, Doing.Return, p.Home);
            StayOut(p, pos);
            // Going home comes first, and it never goes further from its jar to eat than it would anyway
            if ((Now == Doing.Wait || Now == Doing.Go) && Time.time >= hungryAt)
            {
                hungryAt = Time.time + 1f;
                if (Haynet.Wants(p, out var spot) && Vector3.Distance(spot, p.Home) <= Plugin.C.Wander.Value) { if (Vector3.Distance(pos, p.Home) <= Plugin.C.Wander.Value) centre = p.Home; if (!Begin(p, Doing.GoEat, spot)) hungryAt = Time.time + 5f; }
            }
            if (Now == Doing.Eat)
            {
                Grazing = true;
                p.Drive(Vector3.zero, 4f, 4f, dt);
                if (Haynet.Net_ != null)
                {
                    var face = Flat(Haynet.Net_.transform.position - pos);
                    if (face.sqrMagnitude > 0.05f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Quaternion.LookRotation(face).eulerAngles.y, 180f * dt);
                }
                if (Time.time >= until) { Haynet.Eat(p); Now = Doing.Wait; waitFrom = Time.time; until = Time.time + 4f; }
                return;
            }

            if (Now == Doing.Wait)
            {
                // Waiting in the air is hovering; on the ground it stands or grazes
                Grazing = !p.Air && Time.time > waitFrom + 3f;
                if (AtJar) { p.Vel = Vector3.zero; p.Place(Vector3.MoveTowards(pos, HomeSpot(), 3f * dt)); p.Air = HoverHome; if (Time.time >= until) { AtJar = false; Choose(p); } return; } // exactly there, even if it's close to a wall
                p.Drive(Vector3.zero, 4f, 4f, dt);
                if (Time.time >= until) Choose(p);
                return;
            }
            Grazing = false;
            if (Now == Doing.Return) target = HomeSpot(); // water can rise or fall on the way
            var left = target - pos; var flat = new Vector3(left.x, 0f, left.z);

            // The last bit of the way home is exact
            homing = Now == Doing.Return && flat.magnitude < 2.5f && Mathf.Abs(left.y) < 3f;
            if (homing)
            {
                p.Vel = Vector3.zero;
                p.Place(Vector3.MoveTowards(pos, target, 3f * dt));
                if (Vector3.Distance(p.transform.position, target) < 0.001f)
                {
                    p.Place(target); p.Air = HoverHome; ghost = false; corners = null;
                    Now = Doing.Wait; waitFrom = Time.time; until = Time.time + Plugin.C.WaitAtJar.Value; AtJar = true; homing = false;
                    centre = homeAt;
#if DEBUG
                    Returns++;
#endif
                    NextReturn();
                }
                return;
            }
            if ((Now == Doing.Go || Now == Doing.GoEat) && (hoverThere ? left.magnitude < 2f : flat.magnitude < 1.5f && !p.Air || ghost && left.magnitude < 0.01f))
            {
                if (ghost && !hoverThere) { p.Air = false; p.Vel = Vector3.zero; } // it came down through something, right where it was going
                bool eat = Now == Doing.GoEat;
                Now = eat ? Doing.Eat : Doing.Wait; waitFrom = Time.time; ghost = false; corners = null;
                until = Time.time + (eat ? Haynet.EatSeconds : Random.Range(6f, 20f));
                return;
            }

            // Stuck: fly instead of walking, then pass through whatever's in the way
            if (Time.time >= stuckAt)
            {
                if ((pos - stuckPos).magnitude < 1f)
                {
                    if (fly) ghost = true;
                    else if (Now == Doing.Return || Hazard.SafeFlight(pos, target, Mathf.Max(pos.y, target.y) + 3f)) { fly = true; corners = null; }
                    else { Stop(p); return; } // it can't get there safely, so it goes somewhere else
                }
                stuckPos = pos; stuckAt = Time.time + 5f;
            }

            bool hurry = Now == Doing.Return;
            float speed = fly ? (hurry ? 9f : 6f) : (hurry && flat.magnitude > 8f ? 6f : 1.5f);
            Vector3 want;
            if (!fly)
            {
                while (corners != null && corner < corners.Length - 1 && Flat(corners[corner] - pos).magnitude < 0.8f) corner++;
                var to = Flat((corners != null ? corners[corner] : target) - pos);
                want = to.sqrMagnitude > 0.01f ? to.normalized * speed : Vector3.zero;
                // Something may have changed since it chose this way, such as rising water
                if (Time.time >= stepAt && to.sqrMagnitude > 0.01f)
                {
                    stepAt = Time.time + 0.25f;
                    if (!Hazard.SafeStep(pos + to.normalized * 1.5f) && !Hazard.Body(pos, 0f))
                    {
                        if (Now != Doing.Return) { Stop(p); return; }
                        fly = true; corners = null; p.Vel = Vector3.zero;
                        return;
                    }
                }
            }
            else
            {
                if (!p.Air) { if (Pegasus.Ground(pos, 1f, 1f, out _)) p.TakeOff(3f); else p.Air = true; }
                float far = flat.magnitude;
                // Up and over, then down when it's close. It never leaves the sphere around its centre.
                float cruise = Mathf.Max(pos.y, target.y) + (far > 12f ? 3f : 0f);
                cruise = Mathf.Min(cruise, target.y + 14f);
                if (Now != Doing.Return)
                {
                    float r = Plugin.C.Wander.Value * 0.95f, across = Flat(pos - centre).magnitude;
                    cruise = Mathf.Min(cruise, centre.y + Mathf.Sqrt(Mathf.Max(0f, r * r - across * across)));
                }
                // Close to somewhere on the ground, it aims a little below it, so that it lands instead of hovering just above
                float height = far > 7f ? cruise : hoverThere ? target.y : target.y - 1f;
                height = Mathf.Max(height, Hazard.Over(new Vector3(pos.x, height, pos.z), Hazard.Above)); // above any water on the way
                want = (far > 0.3f ? flat / far * Mathf.Min(speed, far + 0.5f) : Vector3.zero) + Vector3.up * Mathf.Clamp((height - pos.y) * 1.2f, -5f, 5f);
            }
            var heading = Flat(want);
            if (heading.sqrMagnitude > 0.05f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Quaternion.LookRotation(heading).eulerAngles.y, 130f * dt);
            if (ghost)
            {
                p.Vel = left.normalized * 6f; p.Air = true;
                p.Place(Vector3.MoveTowards(pos, target, 6f * dt));
            }
            else p.Drive(want, 6f, 6f, dt);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Where it goes when it goes home: exactly to its jar, or right above it if the jar is in a hazard.</summary>
        Vector3 HomeSpot()
        {
            float y = Hazard.Over(homeAt, Hazard.Above);
            HoverHome = y > homeAt.y + 0.01f;
            return new Vector3(homeAt.x, y, homeAt.z);
        }

#if DEBUG
        /// <summary>For the test: stops waiting.</summary>
        internal void Hurry() { if (Now == Doing.Wait && !AtJar) until = Time.time; }
#endif

        void Stop(Pegasus p)
        {
            p.Vel = Vector3.zero;
            Now = Doing.Wait; Grazing = false; ghost = false; corners = null; waitFrom = Time.time; until = Time.time + 1f;
        }

        /// <summary>Stops it drifting into a hazard, and gets it out if it's in one (its rider left it there, or the water has risen).</summary>
        void StayOut(Pegasus p, Vector3 pos)
        {
            if (Now == Doing.Return || AtJar) return;
            if (Now == Doing.Wait && p.Vel.sqrMagnitude > 0.5f && !Hazard.Body(pos, 0f))
            {
                var ahead = pos + p.Vel.normalized * Mathf.Max(1.5f, p.Vel.magnitude * 0.2f);
                if (p.Air ? Hazard.Body(ahead, 0.3f) || !Hazard.GroundBelow(ahead, out _) && Hazard.GroundBelow(pos, out _) : !Hazard.SafeStep(ahead)) p.Vel = Vector3.zero;
            }
            if (Time.time < lookAt) return;
            lookAt = Time.time + 1f;
            if (Now == Doing.Go || Now == Doing.GoEat)
            {
                if (Hazard.Body(target, 0.3f)) Stop(p);
                return;
            }
            if (!Hazard.Body(pos, 0.3f)) return;
            // The nearest safe place. If there isn't one, it hovers above the hazard.
            float r = Plugin.C.Wander.Value, near = float.MaxValue; var best = Vector3.zero;
            for (int i = 0; i < 30; i++)
            {
                var at = pos + Random.insideUnitSphere * Mathf.Lerp(5f, r, i / 29f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 12f, UnityEngine.AI.NavMesh.AllAreas) || !Hazard.Safe(hit.position)) continue;
                float far = Vector3.Distance(hit.position, pos) + (Vector3.Distance(hit.position, centre) > r * 0.9f ? 1000f : 0f); // near its jar, if it can
                if (far < near) { near = far; best = hit.position; }
            }
            if (near < float.MaxValue) Begin(p, Doing.Go, best, true, true);
            else Begin(p, Doing.Go, new Vector3(pos.x, Hazard.Over(pos, Hazard.Above * 2f), pos.z), true, true, true);
        }

        /// <summary>Somewhere to go, around its centre. Null if this try didn't find anywhere safe.</summary>
        internal static Vector3? Pick(Vector3 centre, Vector3 from, float r, out bool hover)
        {
            var at = centre + Random.insideUnitSphere * (r * 0.85f);
            hover = Random.value < 0.25f;
            if (hover)
            {
                if (at.y < centre.y + 4f) at.y = centre.y + Random.Range(4f, 10f);
                if (Vector3.Distance(at, centre) > r * 0.9f || Physics.CheckSphere(at + Vector3.up * 1.2f, 2f, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore) || !Hazard.SafeAir(at)) return null;
                return at;
            }
            if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 12f, UnityEngine.AI.NavMesh.AllAreas)) return null;
            if (Vector3.Distance(hit.position, centre) > r * 0.9f || Vector3.Distance(hit.position, from) < 3f || !Hazard.Safe(hit.position)) return null;
            return hit.position;
        }

        void Choose(Pegasus p)
        {
            // Around its jar, unless it was left somewhere further away: then around that spot until it goes back
            float r = Plugin.C.Wander.Value;
            if (Vector3.Distance(p.transform.position, p.Home) <= r) centre = p.Home;
            for (int i = 0; i < 20; i++)
            {
                var at = Pick(centre, p.transform.position, r, out bool hover);
                if (at.HasValue && Begin(p, Doing.Go, at.Value, hover, false, hover)) return;
            }
            Now = Doing.Wait;
            until = Time.time + 5f; // nowhere suitable: try again soon
        }

        /// <summary>Sets off. Returns false, and doesn't, if it can't get there safely. Going home always works, and so does getting out of a hazard ("mustGo").</summary>
        bool Begin(Pegasus p, Doing what, Vector3 to, bool mustFly = false, bool mustGo = false, bool hover = false)
        {
            if (what == Doing.Return) { homeAt = to; to = HomeSpot(); mustFly |= HoverHome; }
            Now = what; target = to; AtJar = false; hoverThere = hover; ghost = false; corners = null; corner = 1; fly = true;
            stuckPos = p.transform.position; stuckAt = Time.time + 6f;
            var from = p.transform.position;
            // It walks if there's a short and safe enough way. Otherwise it flies.
            if (!mustFly && !p.Air && UnityEngine.AI.NavMesh.SamplePosition(from, out var a, 2f, UnityEngine.AI.NavMesh.AllAreas) && UnityEngine.AI.NavMesh.SamplePosition(to, out var b, 2f, UnityEngine.AI.NavMesh.AllAreas)
                && UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete && path.corners.Length > 1)
            {
                float length = 0f;
                for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                bool staysNear = what == Doing.Return || path.corners.All(c => Vector3.Distance(c, centre) < Plugin.C.Wander.Value * 0.95f);
                if (staysNear && length < Vector3.Distance(from, to) * 1.6f + 3f && Hazard.SafeWalk(path.corners)) { fly = false; corners = path.corners; }
            }
            if (fly && !mustGo && what != Doing.Return && !Hazard.SafeFlight(from, to, Mathf.Max(from.y, to.y) + 3f)) { Now = Doing.Wait; until = Time.time + 1f; return false; }
            return true;
        }
    }
}
