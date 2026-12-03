using System.Collections.Generic;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Where a pegasus shouldn't go by itself: water and quicksand, places that kill players or send them back, cliff
    /// edges, and anywhere with no ground below. Flood water rises during the day, so the host keeps looking for new ones.
    /// Riders can still go where they like.</summary>
    internal static class Hazard
    {
        internal const float Margin = 1.5f;     // how far it stays from them
        internal const float Edge = 2.2f;       // there has to be ground this far around where it lands...
        internal const float Drop = 2.5f;       // ...and no more than this far up or down
        internal const float Deep = 90f;        // ground further below than this doesn't count
        internal const float Above = 2f;        // how far above a hazard it hovers

        class Zone { internal Collider Shape; internal bool Deadly; }
        static readonly List<Zone> zones = new List<Zone>();
        static float lookAt;

        static int Solid => StartOfRound.Instance.collidersAndRoomMaskAndDefault;

        /// <summary>Looks for them again the next time they're needed.</summary>
        internal static void Forget() { zones.Clear(); lookAt = 0f; }

        internal static int Count { get { Look(); return zones.Count; } }

        static void Look()
        {
            if (Time.time < lookAt && lookAt <= Time.time + 10f) return;
            lookAt = Time.time + 10f;
            zones.Clear();
            foreach (var q in Object.FindObjectsOfType<QuicksandTrigger>()) if (!(q.isWater && q.isInsideWater)) Add(q, false);
            foreach (var k in Object.FindObjectsOfType<KillLocalPlayer>()) Add(k, true);
            foreach (var o in Object.FindObjectsOfType<OutOfBoundsTrigger>()) if (!o.disableWhenRoundStarts) Add(o, true);
        }

        static void Add(Component on, bool deadly)
        {
            if (on.transform.IsChildOf(StartOfRound.Instance.elevatorTransform)) return; // the ship's own
            foreach (var c in on.GetComponents<Collider>()) if (c.isTrigger) zones.Add(new Zone { Shape = c, Deadly = deadly });
        }

        static bool Live(Zone z) => z.Shape != null && z.Shape.enabled && z.Shape.gameObject.activeInHierarchy;

        static bool Within(Collider c, Vector3 at, float margin)
        {
            if (c.bounds.SqrDistance(at) > margin * margin + 1e-4f) return false;
            if (c is MeshCollider m && !m.convex) return true; // only its box can be checked
            return (c.ClosestPoint(at) - at).sqrMagnitude <= margin * margin + 1e-4f;
        }

        /// <summary>Whether this point is in a hazard, or this close to one.</summary>
        internal static bool Inside(Vector3 at, float margin)
        {
            Look();
            foreach (var z in zones) if (Live(z) && Within(z.Shape, at, margin)) return true;
            return false;
        }

        /// <summary>Whether any of a pegasus standing (or flying) here is in one, or this close to one.</summary>
        internal static bool Body(Vector3 feet, float margin) => Inside(feet + Vector3.up * 0.2f, margin) || Inside(feet + Vector3.up * 1.2f, margin) || Inside(feet + Vector3.up * 2.2f, margin);

        static bool In(Vector3 p) => !Area.Known || p.x > Area.Min.x && p.x < Area.Max.x && p.z > Area.Min.z && p.z < Area.Max.z && p.y < Area.Max.y;

        /// <summary>Whether there's ground below this, with nothing deadly on the way down to it.</summary>
        internal static bool GroundBelow(Vector3 at, out Vector3 ground)
        {
            ground = at;
            if (!Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, Deep, Solid, QueryTriggerInteraction.Ignore)) return false;
            ground = hit.point;
            Look();
            var ray = new Ray(at + Vector3.up * 0.5f, Vector3.down);
            foreach (var z in zones)
                if (z.Deadly && Live(z) && (Within(z.Shape, ray.origin, 0f) || z.Shape.Raycast(ray, out _, hit.distance))) return false;
            return true;
        }

        /// <summary>Whether it can stand here: solid ground that isn't too steep or near an edge, and away from hazards.</summary>
        internal static bool Safe(Vector3 at)
        {
            if (!In(at) || !Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, Solid, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) return false;
            if (Body(hit.point, Margin) || !GroundBelow(hit.point + Vector3.up * 0.5f, out _)) return false;
            for (int i = 0; i < 8; i++)
            {
                var side = hit.point + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * Edge;
                // something taller than it, like a wall, isn't an edge
                if (Physics.Linecast(hit.point + Vector3.up * 1.2f, side + Vector3.up * 1.2f, Solid, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(side + Vector3.up * (Drop + 0.1f), Vector3.down, out _, Drop * 2f + 0.2f, Solid, QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        /// <summary>Whether it can hover here: away from hazards, and with dry ground below.</summary>
        internal static bool SafeAir(Vector3 at) => In(at) && !Body(at, Margin) && GroundBelow(at, out var ground) && !Body(ground, 0f);

        /// <summary>Whether it can walk this way without going into a hazard or off an edge.</summary>
        internal static bool SafeWalk(Vector3[] corners)
        {
            for (int i = 1; i < corners.Length; i++)
            {
                float far = Vector3.Distance(corners[i - 1], corners[i]);
                for (float d = 0f; d <= far; d += 1f) if (!SafeStep(Vector3.Lerp(corners[i - 1], corners[i], far < 0.01f ? 1f : d / far))) return false;
                if (!SafeStep(corners[i])) return false;
            }
            return true;
        }

        /// <summary>Whether it can step here. A path can cut a corner a little, so this is less strict than standing.</summary>
        internal static bool SafeStep(Vector3 at) =>
            Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, Solid, QueryTriggerInteraction.Ignore) && !Body(hit.point, 0.5f) && GroundBelow(hit.point + Vector3.up * 0.5f, out _);

        /// <summary>Whether it can fly straight there at about this height. It can cross above water, but never over nothing.</summary>
        internal static bool SafeFlight(Vector3 from, Vector3 to, float height)
        {
            float far = new Vector2(to.x - from.x, to.z - from.z).magnitude;
            for (float d = 4f; d < far; d += 3f)
            {
                var at = Vector3.Lerp(from, to, d / far);
                at.y = Mathf.Max(height, at.y);
                if (!In(at) || Body(at, 0.5f) || !GroundBelow(at, out _)) return false;
            }
            return true;
        }

        /// <summary>The lowest height here, at or above this, that's out of every hazard and this far above them.</summary>
        internal static float Over(Vector3 feet, float clear)
        {
            Look();
            float y = feet.y;
            for (int tries = 0; tries < 6; tries++)
            {
                float top = float.MinValue;
                foreach (var z in zones)
                {
                    if (!Live(z) || !Body1(z.Shape, new Vector3(feet.x, y, feet.z))) continue;
                    var b = z.Shape.bounds;
                    var ray = new Ray(new Vector3(feet.x, b.max.y + 1f, feet.z), Vector3.down);
                    top = Mathf.Max(top, z.Shape.Raycast(ray, out var hit, b.size.y + 2f) ? hit.point.y : b.max.y);
                }
                if (top == float.MinValue || top + clear <= y) break;
                y = top + clear;
            }
            return y;
        }

        static bool Body1(Collider c, Vector3 feet) => Within(c, feet + Vector3.up * 0.2f, 0.3f) || Within(c, feet + Vector3.up * 1.2f, 0.3f) || Within(c, feet + Vector3.up * 2.2f, 0.3f);
    }
}
