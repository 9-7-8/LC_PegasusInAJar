using System.Linq;
using UnityEngine;

namespace PegasusMod
{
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

        /// <summary>Goes home now (to p.Home), instead of waiting for its next time to.</summary>
        internal void GoHome(Pegasus p) => Begin(p, Doing.Return, p.Home);

        internal void NextReturn()
        {
            float a = Plugin.C.ReturnMin.Value, b = Plugin.C.ReturnMax.Value;
            ReturnAt = Time.time + Random.Range(Mathf.Min(a, b), Mathf.Max(a, b));
        }

        /// <summary>It's standing still in the ship (her ask, 2026-12-05: "if the Pegasus is in the ship, it stops wandering").</summary>
        internal bool Parked { get; private set; }

        internal void Think(Pegasus p, float dt)
        {
            var pos = p.transform.position;
            if (p.Home == Vector3.zero) p.Home = pos;
            // In the ship it stays put: no wandering, no going home, no haynet, so it never walks out by itself.
            if (Pegasus.InShip(pos))
            {
                if (!Parked) { Parked = true; Now = Doing.Wait; AtJar = ghost = homing = false; corners = null; }
                Grazing = false; waitFrom = Time.time; until = Time.time + 2f; NextReturn();
                p.Drive(Vector3.zero, 4f, 4f, dt);
                return;
            }
            if (Parked) { Parked = false; centre = pos; } // just ridden out of the ship
            // A home inside the ship (it woke up there from a figurine) would only call it back in, so its home is where it
            // was left outside instead. A jar put down outdoors still becomes its home as usual.
            if (Pegasus.InShip(p.Home)) p.Home = pos;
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
