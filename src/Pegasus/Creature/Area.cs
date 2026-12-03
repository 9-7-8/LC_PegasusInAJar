using System.Linq;
using UnityEngine;

namespace PegasusMod
{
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
}
