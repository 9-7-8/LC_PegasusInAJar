using System.Linq;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>One pegasus's body: moving it, keeping all of it out of walls, the ground under it, and the moon's limits.</summary>
    internal partial class Pegasus
    {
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
}
