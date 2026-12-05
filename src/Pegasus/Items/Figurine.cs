using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LethalLib.Modules;
using UnityEngine;

namespace PegasusMod
{
    /// <summary>A pegasus that was inside the ship when it took off (her ask, 2026-12-05). It becomes a little, still figurine of
    /// itself on the ship's floor, which the game keeps and saves like any ship item, and it wakes up as itself again once the
    /// ship has fully landed and stopped moving. No jar is needed. It can be picked up and carried (her answer, 2026-12-05); it only
    /// wakes up while it's lying on the ship's floor or on open ground, or in the cupboard, where it wakes in front of the cupboard
    /// (her answer: "Wakes by the cupboard"). Not while someone holds it, it's on the Company desk, or it's inside the facility:
    /// then it wakes as soon as it's put down somewhere that counts. It's meant to be less convenient than a jar (her words).</summary>
    internal class Figurine : GrabbableObject
    {
        internal static Item Item;
        internal static readonly List<Figurine> All = new List<Figurine>();
        internal const float Size = 0.15f;      // compared with the real pegasus: about 0.4 m tall
        internal const float StillFor = 1f;     // the ship has to have stopped moving for this long (s)

        /// <summary>Which pegasus it is: its number, or 0 until the host has said.</summary>
        internal int Peg;
        string pegName; int coat, bags;
        PegAnim tiny;
        internal PegAnim Tiny => tiny;

        internal static void Register()
        {
            var prefab = NetworkPrefabs.CreateNetworkPrefab("Pegasus_Figurine");
            int props = LayerMask.NameToLayer("Props"); if (props >= 0) prefab.layer = props;
            prefab.tag = "PhysicsProp"; // what the game looks for to offer to pick it up
            float tall = Pegasus.Tall * Size;
            var box = prefab.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, tall / 2f, 0f); box.size = new Vector3(tall * 0.45f, tall, tall * 0.9f);

            var scan = new GameObject("ScanNode");
            scan.transform.SetParent(prefab.transform, false);
            scan.transform.localPosition = new Vector3(0f, tall / 2f, 0f);
            int scanLayer = LayerMask.NameToLayer("ScanNode"); if (scanLayer >= 0) scan.layer = scanLayer;
            var sc = scan.AddComponent<BoxCollider>(); sc.isTrigger = true; sc.size = Vector3.one * 0.5f;
            var node = scan.AddComponent<ScanNodeProperties>();
            node.headerText = "Pegasus"; node.subText = "Wakes up on the floor once the ship has landed"; node.nodeType = 0; node.minRange = 1; node.maxRange = 20; node.requiresLineOfSight = true;

            var audio = prefab.AddComponent<AudioSource>(); // the game plays grab and drop sounds through it
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.maxDistance = 20f;

            Item = ScriptableObject.CreateInstance<Item>();
            Item.name = "Pegasus_FigurineItem"; Item.itemName = "Pegasus figurine"; Item.spawnPrefab = prefab;
            Item.weight = 1.02f; Item.isScrap = false; Item.canBeGrabbedBeforeGameStart = false; Item.itemSpawnsOnGround = true;
            Item.saveItemVariable = true; Item.syncUseFunction = false; Item.requiresBattery = false;
            Item.positionOffset = new Vector3(0.02f, 0.1f, -0.12f); Item.rotationOffset = new Vector3(0f, 90f, -90f); // held like the jar
            Item.restingRotation = Vector3.zero; Item.verticalOffset = 0f;
            Item.toolTips = new string[0];
            Item.meshVariants = new Mesh[0]; Item.materialVariants = new Material[0]; Item.clinkAudios = new AudioClip[0];
            Item.spawnPositionTypes = new List<ItemGroup>();

            var f = prefab.AddComponent<Figurine>();
            f.grabbable = true; f.grabbableToEnemies = false; f.itemProperties = Item;
            prefab.AddComponent<Findable>(); // without it, copies keep LethalLib's HideAndDontSave, and the game's save (and every search) misses them
            NetworkPrefabs.RegisterNetworkPrefab(prefab);
            Items.RegisterItem(Item); // so the game saves it with the ship's other items
        }

        public override void Start()
        {
            base.Start();
            grabbable = true;
            All.Add(this);
            Show();
            StartCoroutine(Net.IsHost ? Decide() : Ask());
        }

        /// <summary>Host: there's only ever one of each pegasus, so a figurine of one that's somewhere else is nothing.</summary>
        IEnumerator Decide()
        {
            yield return new WaitForSeconds(1f);
            if (Peg > 0 && (Pegasus.All.Any(p => p != null && p.Data?.Id == Peg) || FindObjectsOfType<Jar>().Any(j => j.Peg == Peg) || FindObjectsOfType<Figurine>().Any(x => x != this && x.Peg == Peg)))
            {
                Plugin.Log.LogWarning($"{Store.Get(Peg).Name} is already somewhere else, so its figurine goes");
                Peg = 0;
            }
            if (Peg <= 0) { if (IsSpawned) NetworkObject.Despawn(true); yield break; }
            var d = Store.Get(Peg); d.Stays = d.Kept = false;
            Set(Peg, d);
            Net.SendFigurine(this);
        }

        IEnumerator Ask()
        {
            while (Peg == 0)
            {
                yield return new WaitForSeconds(1.5f);
                if (Peg == 0 && IsSpawned) Net.Act("askjar", NetworkObjectId);
            }
        }

        /// <summary>Everyone: which pegasus it is.</summary>
        internal void Set(int peg, PegData data)
        {
            Peg = peg;
            if (peg > 0 && data == null && Net.IsHost) data = Store.Get(peg);
            pegName = data?.Name; coat = data?.Coat ?? 0; bags = data?.Bags ?? 0;
            Show();
        }

        void Show()
        {
            var node = GetComponentInChildren<ScanNodeProperties>();
            if (node != null) node.headerText = pegName ?? "Pegasus";
            if (Peg <= 0) return;
            if (tiny == null)
            {
                tiny = Model.Build(transform, Model.Scale * Size, gameObject.layer, coat);
                tiny.Play("idle", 0f, 0f); // standing still
            }
            tiny.SetCoat(coat); tiny.SetBags(bags);
        }

        /// <summary>Held, it stands upright on the hand, facing the way the holder looks (the jar's hand angle tipped it on its
        /// back). On the floor the model sits as it was made.</summary>
        public override void LateUpdate()
        {
            base.LateUpdate();
            if (tiny == null) return;
            if (parentObject != null && playerHeldBy != null)
            {
                var ahead = playerHeldBy.transform.forward; ahead.y = 0f;
                if (ahead.sqrMagnitude > 0.001f) tiny.transform.rotation = Quaternion.LookRotation(ahead.normalized, Vector3.up);
            }
            else tiny.transform.localRotation = Quaternion.identity;
        }

        public override void OnDestroy() { All.Remove(this); base.OnDestroy(); }

        public override int GetItemDataToSave() => Peg;
        public override void LoadItemSaveData(int saveData) => Peg = Mathf.Max(0, saveData);

        // ---------------- the host: taking off and landing ----------------
        /// <summary>Host, as the ship starts to take off: every tame pegasus inside it becomes a figurine where it stands.
        /// Its bags are unloaded into the ship first, as if U had been pressed. Wild, dying and dead ones are left as they are.</summary>
        internal static int TakeOff()
        {
            if (!Net.IsHost || StartOfRound.Instance == null) return 0;
            var sor = StartOfRound.Instance;
            int done = 0;
            foreach (var p in Pegasus.All.ToList())
            {
                if (p == null || p.Data == null || p.Data.Wild || p.Dead || p.Dying || p.Net_ == null || !p.Net_.IsSpawned || !p.InShipNow) continue;
                if (p.Rider >= 0) { p.SetRider(-1); Net.SendInfo(p); }
                Cargo.IntoShip(p);
                p.Data.Stamina = p.Stamina; p.Data.Stays = p.Data.Kept = false;
                var at = p.transform.position + Vector3.up * 0.05f;
                var f = Object.Instantiate(Item.spawnPrefab, at, Quaternion.Euler(0f, p.Yaw, 0f), sor.elevatorTransform).GetComponent<Figurine>();
                f.Peg = p.Data.Id; f.pegName = p.Data.Name; f.coat = p.Data.Coat; f.bags = p.Data.Bags;
                f.isInElevator = f.isInShipRoom = true; f.isInFactory = false; f.scrapPersistedThroughRounds = true;
                f.NetworkObject.Spawn();
                p.Net_.Despawn(true);
                Plugin.Log.LogInfo($"{p.Data.Name} was in the ship as it took off, so it's a figurine until the ship lands");
                done++;
            }
            return done;
        }

        static Vector3 shipWas; static float stillSince = -1f;
        internal static float LastWake = -1f; // when figurines last woke up (Time.time), for the test
        internal static bool ShipStill => stillSince >= 0f && Time.time - stillSince >= StillFor;

        /// <summary>Host, every frame: once the ship has landed (the game's own shipHasLanded, set when its landing sequence ends)
        /// and has really stopped moving, each figurine wakes up as its pegasus, where it stands.</summary>
        internal static void Tick()
        {
            var sor = StartOfRound.Instance;
            if (sor == null || sor.elevatorTransform == null) { stillSince = -1f; return; }
            var at = sor.elevatorTransform.position;
            if (stillSince < 0f || (at - shipWas).sqrMagnitude > 0.0001f) { shipWas = at; stillSince = Time.time; }
            if (!Net.IsHost || sor.inShipPhase || !sor.shipHasLanded || sor.shipIsLeaving || !ShipStill) return;
            foreach (var f in All.ToList())
                if (f != null && f.Peg > 0 && f.IsSpawned && !f.deactivated && f.OnTheFloor) Wake(f);
        }

        /// <summary>Lying still on the ship's floor or on the ground outdoors: not held or pocketed, not still falling, not in the
        /// cupboard or on the Company's desk (those make it a child of something else), and not inside the facility.</summary>
        internal bool OnTheFloor => NotOnTheFloor == null;

        /// <summary>Why it isn't lying on the floor, or null if it is.</summary>
        internal string NotOnTheFloor
        {
            get
            {
                var sor = StartOfRound.Instance;
                if (isHeld || isPocketed || isHeldByEnemy || heldByPlayerOnServer || parentObject != null) return "it's held";
                if (fallTime < 1f) return $"it's still falling ({fallTime:0.00})";
                if (Cupboard != null) return null;
                // a figurine made at take-off has no parent (spawning it drops the ship as its parent), and lies on the floor
                if (transform.parent != null && transform.parent != sor.elevatorTransform && transform.parent != sor.propsContainer) return $"it's on {(transform.parent != null ? transform.parent.name : "nothing")}";
                return isInElevator || isInShipRoom || !isInFactory ? null : "it's inside the facility";
            }
        }

        /// <summary>The ship furniture it was put away in (the cupboard), or null. The game makes a placed item a child of the
        /// surface's parentTo object.</summary>
        internal PlaceableObjectsSurface Cupboard =>
            transform.parent == null ? null : FindObjectsOfType<PlaceableObjectsSurface>().FirstOrDefault(c => c.parentTo != null && transform.IsChildOf(c.parentTo.transform));

        /// <summary>Where a figurine in the cupboard wakes: on the ship's floor just in front of it, on the side facing the middle
        /// of the ship room.</summary>
        internal static Vector3 InFrontOf(PlaceableObjectsSurface c, Vector3 fallback)
        {
            var box = new Bounds(c.parentTo.transform.position, Vector3.zero);
            foreach (var col in c.parentTo.GetComponentsInChildren<Collider>()) if (col.enabled && !col.isTrigger) box.Encapsulate(col.bounds);
            var room = StartOfRound.Instance.shipInnerRoomBounds.bounds.center;
            var dir = room - box.center; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return fallback;
            dir.Normalize();
            float reach = Mathf.Abs(dir.x) * box.extents.x + Mathf.Abs(dir.z) * box.extents.z; // from the middle to the side it faces
            var at = box.center + dir * (reach + 1.2f);
            at.y = box.min.y + 1f;
            return Pegasus.Ground(at, 0.5f, 2.5f, out var hit) ? hit.point : fallback;
        }

        static void Wake(Figurine f)
        {
            var d = Store.Get(f.Peg);
            var at = f.transform.position;
            var cup = f.Cupboard;
            if (cup != null) at = InFrontOf(cup, at);
            else if (Pegasus.Ground(at, 0.5f, 1.5f, out var hit)) at.y = hit.point.y;
            var jar = FindObjectsOfType<Jar>().FirstOrDefault(j => j.HomeOf == d.Id && j.Peg <= 0); // the jar it came out of, if it's still about
            f.Peg = 0;
            f.NetworkObject.Despawn(true);
            Net.LetOut(d, at, f.transform.eulerAngles.y, jar);
            LastWake = Time.time;
            Plugin.Log.LogInfo($"The ship has landed, so {d.Name} is itself again");
        }
    }
}
