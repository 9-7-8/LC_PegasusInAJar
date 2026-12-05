using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>The features test: jars that come down on other items, the way the drop ship drops them (2026-12-04).</summary>
    internal static partial class SelfTest
    {
        static IEnumerator DropPart(Vector3 spot)
        {
            var sor = StartOfRound.Instance;
            var tool = Any(i => !i.isScrap && i.itemName == "Shovel") ?? Any(i => i.isScrap && !i.twoHanded);
            Check("drop: there's an item to drop with the jars", () => tool != null ? null : "there isn't");
            if (tool == null) yield break;
            if (Pegasus.Ground(spot + Vector3.right * 6f, 3f, 6f, out var h)) spot = h.point;
            // As the drop ship does it (ItemDropship.OpenShipDoorsOnServer): from 3 m up, all at the same spot, falling from the start
            var high = spot + Vector3.up * 3f;
            GrabbableObject Drop(Item item)
            {
                var go = Object.Instantiate(item.spawnPrefab, high, Quaternion.identity, sor.propsContainer);
                var g = go.GetComponent<GrabbableObject>(); g.fallTime = 0f;
                go.GetComponent<Unity.Netcode.NetworkObject>().Spawn(false);
                return g;
            }
            var first = (Jar)Drop(Jar.Item);
            var shovel = Drop(tool);
            var second = (Jar)Drop(Jar.Item);
            yield return Wait(Jar.SettleSeconds + 1f);
            Note($"drop: the first jar moved {first.Moves} times, the second {second.Moves}; {Vector3.Distance(first.transform.position, shovel.transform.position):0.00} m and {Vector3.Distance(second.transform.position, shovel.transform.position):0.00} m from the {tool.itemName}");
            Check($"drop: no jar ends up with the {tool.itemName} inside it", () =>
                Jar.Inside(first.transform.position, shovel.transform.position) || Jar.Inside(second.transform.position, shovel.transform.position) ? "one did" : null);
            Check("drop: nor with the other jar inside it", () => Jar.Inside(first.transform.position, second.transform.position) || Jar.Inside(second.transform.position, first.transform.position) ? "they overlap" : null);
            Check("drop: they're all on the ground, close together", () =>
                new GrabbableObject[] { first, shovel, second }.Any(g => !g.reachedFloorTarget || Mathf.Abs(g.transform.position.y - spot.y) > 0.6f || Flat(g.transform.position - spot) > 1.5f)
                    ? string.Join(", ", new GrabbableObject[] { first, shovel, second }.Select(g => $"{g.itemProperties.itemName} {g.transform.position - spot:F2}")) : null);
            // what the game's own pick-up ray finds, aimed straight down at the shovel: a jar around it would be hit first
            var box = shovel.GetComponent<Collider>();
            var eye = (box != null ? box.bounds.center : shovel.transform.position) + Vector3.up * 1.5f;
            bool hitsShovel = Physics.Raycast(eye, Vector3.down, out var hit, 3f, Pegasus.Local.interactableObjectsMask, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<GrabbableObject>() == shovel;
            Check($"drop: looking down at the {tool.itemName}, it's what you'd pick up", () => hitsShovel ? null : $"the ray found {(hit.collider != null ? hit.collider.GetComponentInParent<GrabbableObject>()?.itemProperties?.itemName ?? hit.collider.name : "nothing")}");
            foreach (var g in new GrabbableObject[] { first, shovel, second }) if (g != null && g.IsSpawned) g.NetworkObject.Despawn(true);
        }
    }
}
