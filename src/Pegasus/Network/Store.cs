using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>The host's list of every pegasus that's in a jar or outdoors.</summary>
    internal static class Store
    {
        const string Key = "Pegasus_Pegasi", NextKey = "Pegasus_NextId";
        internal static readonly Dictionary<int, PegData> All = new Dictionary<int, PegData>();
        static int next = 1;
        static readonly string[] names = { "Nimbus", "Clover", "Juniper", "Thistle", "Comet", "Marzipan", "Biscuit", "Zephyr", "Pudding", "Cirrus", "Bramble", "Moth", "Figgy", "Halo", "Sorrel", "Dandelion", "Mistral", "Waffles", "Aster", "Teacup" };

        internal static PegData New(int id = 0)
        {
            if (id <= 0) { while (All.ContainsKey(next)) next++; id = next++; }
            var free = names.Where(n => All.Values.All(d => d.Name != n)).ToArray();
            var pick = free.Length > 0 ? free : names;
            return All[id] = new PegData { Id = id, Name = pick[UnityEngine.Random.Range(0, pick.Length)], Coat = UnityEngine.Random.Range(1, int.MaxValue) };
        }

        internal static PegData Get(int id) => All.TryGetValue(id, out var d) ? d : New(id);

#if DEBUG
        /// <summary>For tests: what's saved right now, as text.</summary>
        internal static string OnDisk() { var f = GameNetworkManager.Instance.currentSaveFileName; return ES3.KeyExists(Key, f) ? ES3.Load<string>(Key, f) : ""; }
#endif

        internal static void Load()
        {
            All.Clear(); next = 1;
            try
            {
                var file = GameNetworkManager.Instance.currentSaveFileName;
                next = Mathf.Max(1, ES3.Load(NextKey, file, 1));
                if (ES3.KeyExists(Key, file))
                    foreach (var d in JsonConvert.DeserializeObject<List<PegData>>(ES3.Load<string>(Key, file)) ?? new List<PegData>()) All[d.Id] = d;
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't load the saved pegasi: {e.Message}"); }
        }

        internal static void Save()
        {
            try
            {
                var file = GameNetworkManager.Instance.currentSaveFileName;
                ES3.Save(Key, JsonConvert.SerializeObject(All.Values.ToList()), file);
                ES3.Save(NextKey, next, file);
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't save the pegasi: {e.Message}"); }
        }
    }
}
