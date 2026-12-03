using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using LethalLib.Modules;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>The jar a pegasus lives in. Using a full one outdoors puts it down and lets the pegasus out. Using an empty
    /// one near a pegasus puts it in. It can be carried anywhere, but only opened outdoors.</summary>
    internal class Jar : GrabbableObject
    {
        internal static Item Item;
        internal const float Reach = 6f, Tall = 0.42f;

        /// <summary>Which pegasus is inside: its number, -1 = empty, 0 = new (the host hasn't decided yet).</summary>
        internal int Peg;
        /// <summary>Host: if it's empty, the pegasus that's out of it now. It's saved, so each one can find its own jar again.</summary>
        internal int HomeOf;
        string pegName; int coat, bags;
        GameObject tiny;

        internal static void Register()
        {
            var prefab = NetworkPrefabs.CreateNetworkPrefab("Pegasus_Jar");
            int props = LayerMask.NameToLayer("Props"); if (props >= 0) prefab.layer = props;
            prefab.tag = "PhysicsProp";
            var box = prefab.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, Tall / 2f, 0f); box.size = new Vector3(Tall * 0.75f, Tall, Tall * 0.75f);
            var glass = Model.BuildJar(prefab.transform, Tall, prefab.layer);

            var scan = new GameObject("ScanNode");
            scan.transform.SetParent(prefab.transform, false);
            scan.transform.localPosition = new Vector3(0f, Tall / 2f, 0f);
            int scanLayer = LayerMask.NameToLayer("ScanNode"); if (scanLayer >= 0) scan.layer = scanLayer;
            var sc = scan.AddComponent<BoxCollider>(); sc.isTrigger = true; sc.size = Vector3.one * 0.5f;
            var node = scan.AddComponent<ScanNodeProperties>();
            node.headerText = "Jar"; node.subText = ""; node.nodeType = 0; node.minRange = 1; node.maxRange = 20; node.requiresLineOfSight = true;
            var audio = prefab.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.maxDistance = 20f;

            Item = ScriptableObject.CreateInstance<Item>();
            Item.name = "Pegasus_JarItem"; Item.itemName = "Pegasus jar"; Item.spawnPrefab = prefab;
            Item.weight = 1.02f; Item.isScrap = false; Item.canBeGrabbedBeforeGameStart = true; Item.itemSpawnsOnGround = true;
            Item.saveItemVariable = true; Item.syncUseFunction = false;
            Item.requiresBattery = false; // new items have one unless told otherwise
            Item.positionOffset = new Vector3(0.02f, 0.1f, -0.12f); Item.rotationOffset = new Vector3(0f, 90f, -90f);
            Item.restingRotation = Vector3.zero; Item.verticalOffset = 0f;
            Item.toolTips = new[] { "Open / catch : [LMB]" };
            Item.meshVariants = new Mesh[0]; Item.materialVariants = new Material[0]; Item.clinkAudios = new AudioClip[0];
            Item.spawnPositionTypes = new List<ItemGroup>();

            var j = prefab.AddComponent<Jar>();
            j.grabbable = true; j.grabbableToEnemies = false; j.itemProperties = Item; j.mainObjectRenderer = glass;
            prefab.AddComponent<Findable>();
            NetworkPrefabs.RegisterNetworkPrefab(prefab);
            Items.RegisterShopItem(Item, null, null, null, Plugin.C.JarPrice.Value);
        }

        /// <summary>Once the game's items exist: borrow an icon and sounds from the pickle jar.</summary>
        internal static void Borrow()
        {
            var items = StartOfRound.Instance?.allItemsList?.itemsList;
            var from = items?.FirstOrDefault(i => i != null && i.itemName == "Jar of pickles") ?? items?.FirstOrDefault(i => i != null && i.itemIcon != null);
            if (from == null) return;
            Item.itemIcon = from.itemIcon;
            foreach (var i in new[] { Item, Saddlebag.Item, Carrot.Item }) { i.pocketSFX = from.pocketSFX; i.throwSFX = from.throwSFX; i.grabSFX = from.grabSFX; i.dropSFX = from.dropSFX; }
            // glass sounds would be wrong for these two
            var soft = items.FirstOrDefault(i => i != null && i.itemName == "Plastic fish") ?? items.FirstOrDefault(i => i != null && i.itemName == "Rubber Ducky");
            if (soft != null) foreach (var i in new[] { Saddlebag.Item, Carrot.Item }) { i.grabSFX = soft.grabSFX; i.dropSFX = soft.dropSFX; }
        }

        public override void Start()
        {
            base.Start();
            Model.PaintJar(transform);
            Show();
            StartCoroutine(Net.IsHost ? Decide() : Ask());
        }

        /// <summary>Host: a new jar gets a pegasus, if that's turned on. One from a save has already been told what's inside.</summary>
        IEnumerator Decide()
        {
            yield return new WaitForSeconds(1f);
            // There's only ever one of each pegasus
            if (Peg > 0 && (Pegasus.All.Any(p => p.Data?.Id == Peg) || FindObjectsOfType<Jar>().Any(j => j != this && j.Peg == Peg)))
            {
                Plugin.Log.LogWarning($"{Store.Get(Peg).Name} is already somewhere else, so this jar is empty");
                Peg = -1;
            }
            if (Peg > 0) { var d = Store.Get(Peg); d.Stays = d.Kept = false; }
            if (Peg == 0) Set(Plugin.C.FullJars.Value ? Store.New().Id : -1, null);
            else Set(Peg, null);
            Net.SendJar(this);
        }

        IEnumerator Ask()
        {
            while (Peg == 0)
            {
                yield return new WaitForSeconds(1.5f);
                if (Peg == 0 && IsSpawned) Net.Act("askjar", NetworkObjectId);
            }
        }

        /// <summary>Everyone: what's inside now.</summary>
        internal void Set(int peg, PegData data)
        {
            Peg = peg;
            if (peg > 0 && data == null && Net.IsHost) data = Store.Get(peg);
            pegName = peg > 0 ? data?.Name : null; coat = peg > 0 && data != null ? data.Coat : 0; bags = peg > 0 && data != null ? data.Bags : 0;
            Show();
        }

        void Show()
        {
            var node = GetComponentInChildren<ScanNodeProperties>();
            if (node != null) { node.headerText = Peg > 0 ? pegName ?? "Pegasus" : "Jar"; node.subText = Peg > 0 ? "In its jar" : "Empty"; }
            if (Peg > 0 && tiny == null)
            {
                var a = Model.Build(transform, Tall * 0.12f, gameObject.layer, coat);
                a.transform.localPosition = new Vector3(0f, Tall * 0.3f, 0f);
                a.Play("hover", 1.3f, 0f);
                tiny = a.gameObject;
            }
            else if (Peg <= 0 && tiny != null) { Destroy(tiny); tiny = null; }
            else if (tiny != null) tiny.GetComponent<PegAnim>().SetCoat(coat);
            if (Peg > 0 && tiny != null)
            {
                tiny.GetComponent<PegAnim>().SetBags(bags);
                if (mainObjectRenderer != null) ShowTiny(mainObjectRenderer.enabled);
            }
        }

        /// <summary>The game only hides ordinary meshes when an item is put away, so this does the tiny pegasus too.</summary>
        public override void EnableItemMeshes(bool enable)
        {
            base.EnableItemMeshes(enable);
            ShowTiny(enable);
        }

        void ShowTiny(bool show)
        {
            if (tiny == null) return;
            foreach (var r in tiny.GetComponentsInChildren<Renderer>(true)) r.enabled = show;
        }

        internal static bool CanOpen(PlayerControllerB p) =>
            StartOfRound.Instance.shipHasLanded && !StartOfRound.Instance.shipIsLeaving && !p.isInsideFactory && !p.isInHangarShipRoom && !p.isPlayerDead && Pegasus.RiddenBy(p) == null;

        public override void ItemActivate(bool used, bool buttonDown = true)
        {
            base.ItemActivate(used, buttonDown);
            var p = playerHeldBy;
            if (!buttonDown || !IsOwner || p == null || p != Pegasus.Local) return;
            if (Pegasus.RiddenBy(p) != null) { Hud.Say("Get off first"); return; }
            if (Peg > 0)
            {
                if (!CanOpen(p)) { Hud.Say("You can only open it outdoors, on a moon"); return; }
                Net.Act("open", NetworkObjectId);
                if (p.currentlyHeldObjectServer == this) p.DiscardHeldObject(); // the pegasus stays near where its jar is
                return;
            }
            var near = Pegasus.All.Where(x => x.Known && x.Data != null && !x.Dead && !x.Dying && x.Rider < 0 && Vector3.Distance(x.transform.position, p.transform.position) < Reach)
                .OrderBy(x => Vector3.Distance(x.transform.position, p.transform.position)).FirstOrDefault();
            if (near == null) Hud.Say("There's no pegasus close enough");
            else if (near.Data.Wild) Hud.Say("You need to tame it first");
            else if (near.Bagged.Count > 0) Hud.Say("Empty its saddlebags first");
            else Net.Act("close", NetworkObjectId, near.Id);
        }

        /// <summary>One number: above 0 is the pegasus inside, -1 is empty, and -2 or less is empty but home to pegasus 1, 2, 3...</summary>
        public override int GetItemDataToSave() => Peg <= 0 && HomeOf > 0 && Store.All.ContainsKey(HomeOf) ? -(HomeOf + 1) : Peg;
        public override void LoadItemSaveData(int saveData)
        {
            Peg = saveData < -1 ? -1 : saveData;
            HomeOf = saveData < -1 ? -saveData - 1 : 0;
        }
    }
}
