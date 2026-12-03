using System;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using LethalLib.Modules;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>Things from the store that are used on a pegasus, and used up: saddlebags and carrots.</summary>
    internal abstract class Goods : GrabbableObject
    {
        internal const float Reach = 5f;
        protected abstract Shape Looks { get; }

        protected static Item Make<T>(string id, Shape looks, float tall, Vector3 box, Action<Item> set) where T : Goods
        {
            var prefab = LethalLib.Modules.NetworkPrefabs.CreateNetworkPrefab("Pegasus_" + id);
            int props = LayerMask.NameToLayer("Props"); if (props >= 0) prefab.layer = props;
            prefab.tag = "PhysicsProp";
            var b = prefab.AddComponent<BoxCollider>();
            b.center = new Vector3(0f, box.y / 2f, 0f); b.size = box;
            var main = looks.Build(prefab.transform, tall, prefab.layer);
            var audio = prefab.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.maxDistance = 20f;

            var item = ScriptableObject.CreateInstance<Item>();
            item.name = "Pegasus_" + id + "Item"; item.spawnPrefab = prefab;
            item.isScrap = false; item.canBeGrabbedBeforeGameStart = true; item.itemSpawnsOnGround = true;
            item.requiresBattery = false; item.syncUseFunction = false; item.saveItemVariable = false;
            item.meshVariants = new Mesh[0]; item.materialVariants = new Material[0]; item.clinkAudios = new AudioClip[0];
            item.spawnPositionTypes = new List<ItemGroup>();
            item.positionOffset = new Vector3(0.02f, 0.08f, -0.1f); item.rotationOffset = new Vector3(0f, 90f, -90f);
            item.restingRotation = Vector3.zero; item.verticalOffset = 0f;
            set(item);
            var icon = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Pegasus_" + id + "Icon", hideFlags = HideFlags.HideAndDontSave };
            ImageConversion.LoadImage(icon, Model.Resource(id.ToLowerInvariant() + "_icon.png"));
            item.itemIcon = Sprite.Create(icon, new Rect(0f, 0f, icon.width, icon.height), new Vector2(0.5f, 0.5f));
            item.itemIcon.hideFlags = HideFlags.HideAndDontSave;

            var scan = new GameObject("ScanNode");
            scan.transform.SetParent(prefab.transform, false);
            scan.transform.localPosition = new Vector3(0f, box.y / 2f, 0f);
            int scanLayer = LayerMask.NameToLayer("ScanNode"); if (scanLayer >= 0) scan.layer = scanLayer;
            var sc = scan.AddComponent<BoxCollider>(); sc.isTrigger = true; sc.size = Vector3.one * 0.5f;
            var node = scan.AddComponent<ScanNodeProperties>();
            node.headerText = item.itemName; node.subText = ""; node.nodeType = 0; node.minRange = 1; node.maxRange = 20; node.requiresLineOfSight = true;

            var g = prefab.AddComponent<T>();
            g.grabbable = true; g.grabbableToEnemies = false; g.itemProperties = item; g.mainObjectRenderer = main;
            prefab.AddComponent<Findable>();
            LethalLib.Modules.NetworkPrefabs.RegisterNetworkPrefab(prefab);
            return item;
        }

        public override void Start()
        {
            base.Start();
            Looks.Paint(transform);
        }

        /// <summary>The pegasus this player is riding, or the nearest one they can use this on.</summary>
        protected static Pegasus Nearest(PlayerControllerB p) => Pegasus.RiddenBy(p)
            ?? Pegasus.All.Where(x => x != null && x.Known && !x.Dead && x.Data != null && Vector3.Distance(x.transform.position, p.transform.position) < Reach)
                .OrderBy(x => Vector3.Distance(x.transform.position, p.transform.position)).FirstOrDefault();

        /// <summary>The holder lets go of it, then the host uses it up.</summary>
        protected void Use(string what, Pegasus on)
        {
            var id = NetworkObjectId;
            playerHeldBy.DiscardHeldObject();
            Net.Act(what, on.Id, id);
        }

        /// <summary>Host: uses this up on a pegasus, if it still can be. "use" does it, and says whether it worked.</summary>
        internal static void Spend(Goods item, Pegasus p, PlayerControllerB who, Func<bool> use)
        {
            if (item == null || p == null || p.Data == null || p.Dead || who == null || Vector3.Distance(who.transform.position, p.transform.position) > Reach + 3f) return;
            p.StartCoroutine(Cargo.OnceLetGo(item, () =>
            {
                if (p.Dead || Vector3.Distance(item.transform.position, p.transform.position) > 15f || !use()) return;
                item.NetworkObject.Despawn(true);
                Net.SendInfo(p);
            }));
        }
    }

    internal class Saddlebag : Goods
    {
        internal static Item Item;
        internal const float Tall = 0.30f;
        protected override Shape Looks => Shape.Bag;

        internal static void Register()
        {
            Item = Make<Saddlebag>("Saddlebag", Shape.Bag, Tall, new Vector3(0.38f, 0.3f, 0.24f), i =>
            {
                i.itemName = "Saddlebag"; i.weight = 1.03f;
                i.toolTips = new[] { "Put on pegasus : [LMB]" };
            });
            Items.RegisterShopItem(Item, null, null, null, Plugin.C.BagPrice.Value);
        }

        public override void ItemActivate(bool used, bool buttonDown = true)
        {
            base.ItemActivate(used, buttonDown);
            var me = playerHeldBy;
            if (!buttonDown || !IsOwner || me == null || me != Pegasus.Local) return;
            var p = Nearest(me);
            if (p == null) Hud.Say("There's no pegasus close enough");
            else if (p.Data.Wild) Hud.Say("You need to tame it first");
            else if (p.Data.Bags >= Cargo.MostBags) Hud.Say("It can't carry any more saddlebags");
            else Use("fit", p);
        }
    }

    internal class Carrot : Goods
    {
        internal static Item Item;
        internal const float Tall = 0.36f;
        protected override Shape Looks => Shape.Carrot;

        internal static void Register()
        {
            Item = Make<Carrot>("Carrot", Shape.Carrot, Tall, new Vector3(0.14f, 0.36f, 0.14f), i =>
            {
                i.itemName = "Carrot"; i.weight = 1f;
                i.toolTips = new[] { "Feed to pegasus : [LMB]" };
            });
            Items.RegisterShopItem(Item, null, null, null, Plugin.C.CarrotPrice.Value);
        }

        public override void ItemActivate(bool used, bool buttonDown = true)
        {
            base.ItemActivate(used, buttonDown);
            var me = playerHeldBy;
            if (!buttonDown || !IsOwner || me == null || me != Pegasus.Local) return;
            var p = Nearest(me);
            if (p == null) Hud.Say("There's no pegasus close enough");
            else if (!p.Data.Wild && p.Data.Food >= 0.995f) Hud.Say("It isn't hungry");
            else Use("feed", p);
        }
    }
}
