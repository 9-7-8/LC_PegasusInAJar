# Pegasus in a Jar

A Lethal Company (v81) BepInEx mod: **a pegasus you keep in a jar, and ride outdoors.** Tame a wild one, give it saddlebags, and fly your scrap from the front door to the ship. Keep it fed, and put it back in its jar when you're done.

This README is for developers, modders and reviewers: what the mod does, how it works, every game method it patches, and how it has been tested.

- **Players:** [Thunderstore page](https://thunderstore.io/c/lethal-company/p/9_7_8/PegasusInAJar/). Thunderstore page text: [release/README.md](release/README.md). Changes: [release/CHANGELOG.md](release/CHANGELOG.md).
- **Wiki (spoilers):** [wiki/Home.md](wiki/Home.md).
- **Status:** 0.1.3. Nobody has played it by hand, and it has had no human multiplayer test yet: see [Testing](#testing).

| | |
|---|---|
| GUID | `nine78.pegasusinajar` |
| Assembly | `PegasusInAJar.dll` (namespace `PegasusMod`), netstandard2.1 |
| Hard dependencies | BepInEx 5 (BepInExPack 5.4.2305), [LethalLib](https://thunderstore.io/c/lethal-company/p/Evaisa/LethalLib/) 1.2.0 (`evaisa.lethallib`) |
| Soft dependencies | LethalConfig (`ainavt.lc.lethalconfig`), Coroner (`com.elitemastereric.coroner`), Company R&D (`nine78.companyrnd`) |
| Must every player have it? | Yes. It adds network prefabs (registered through LethalLib) and named messages |
| Asset bundles | None. Models are custom binary files embedded in the DLL; sounds are generated in code |

![A player gliding on a pegasus with its wings spread, high above Experimentation](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/gliding-in-game.jpg)

![A player sitting on a pegasus](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/riding-in-game.jpg)

*Both were taken in the game by automatic tests. The second one used an extra light. The horse is from [Pegasus](https://sketchfab.com/3d-models/pegasus-2e52fb6f83d145d09e8e32d57d24b404) by Erina eka syaharani, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), changed for this mod. See [CREDITS.md](CREDITS.md).*

<details>
<summary>Spoiler: every coat in one picture (part of the fun is finding them yourself)</summary>

![Twelve pegasi with different coats](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/coats.jpg)

*Rendered in Blender, not taken in the game. The wings are shrunk, so you can see the coats. Same model credit as above.*

</details>

## Contents

- [What it does](#what-it-does)
- [Settings](#settings)
- [How it works](#how-it-works)
- [Game methods it patches](#game-methods-it-patches)
- [Building it](#building-it)
- [Testing](#testing)
- [Known limits and compatibility](#known-limits-and-compatibility)
- [Licence and credits](#licence-and-credits)

## What it does

Three store items, one terminal command, one creature and its figurine:

| Thing | How it's added | What it does |
|---|---|---|
| **Pegasus jar** | LethalLib shop item, `Jar.Price` credits | Holds one pegasus (or is empty). Using a full jar outdoors lets the pegasus out 2.5 m ahead; using an empty jar near your tame pegasus puts it back (not while it's ridden, dying, or has anything in its bags). Shows a tiny animated pegasus inside. Only opens outdoors. New jars are empty unless `NewJarsHaveAPegasus` is on |
| **Saddlebag** | LethalLib shop item, `SaddlebagPrice` credits | Used on a tame pegasus, it's fitted (up to 8). Each bag holds one item, two-handed ones included. `BagKey` (default B) packs the held item, or takes the last one out with empty hands; `UnloadKey` (default U) empties every bag onto the ship's floor when the pegasus is within 12 m of the ship |
| **Carrot** | LethalLib shop item, `CarrotPrice` credits | Feeds a tame pegasus `CarrotFood` %, or tames a wild one at once |
| **Hay** | Terminal: `hay` or `buy hay` | Fills the haynet on the outside of the ship for `HayPrice`. The net only appears once the first hay is bought for that ship; then it stays for good (saved as `Pegasus_HaynetUp`), even after the crew is fired. A full net feeds an empty pegasus completely. It's also listed in the store. Hay left in the net disappears when the ship leaves |
| **Pegasus** | Network prefab (`Pegasus_Pegasus`) | The animal itself, outdoors or in the ship |
| **Pegasus figurine** | LethalLib plain item (`Items.RegisterItem`, prefab `Pegasus_Figurine`), never sold | What a tame pegasus becomes when the ship takes off with it inside: a 15 % scale, still copy of it (same coat and bags) on the ship's floor. Not scrap; can be picked up and carried (tagged `PhysicsProp`, 2 lb, held like the jar); saved by the game like any ship item with the pegasus's number as its item data. It wakes up as the pegasus once the ship has landed and stopped moving, but only while it lies on the floor (`Figurine.OnTheFloor`: not held or pocketed, finished falling, a child of nothing, `elevatorTransform` or `propsContainer` (so not on the Company desk; one made at take-off has no parent after spawning), and not inside the facility). One placed in the cupboard (a child of a `PlaceableObjectsSurface.parentTo`) also counts, and wakes on the floor in front of it (`Figurine.InFrontOf`: 1.2 m out from the cupboard's colliders, towards the middle of `shipInnerRoomBounds`) |

- **Wild pegasi.** When the ship lands on a moon (never the Company), the host rolls once: the chance is interpolated by the moon's risk level from `ChanceOnSafestMoons` (D) to `ChanceOnRiskiestMoons` (S+++), unless `MoonChances` overrides that moon. At most one a day. It appears at an outdoor AI node away from the ship and hazards. Jumping on it tames it with `TameChance`, plus `TameChanceAfterEachThrow` for each earlier throw; otherwise it bucks, climbs to between `ThrowHeightAtLeast` and `ThrowHeightAtMost` above the ground and throws the rider. When someone jumps on, the host also rolls `ThrowDeathChance` (10 % by default) and sends the result with the ride (`Pegasus.Deadly`, in the `Pegasus.Info` message). On the rider's own game, `Throw.LandPatch` replaces the game's fall damage for that landing (within 15 s): a deadly throw calls `DamagePlayer` with at least 100 and cause `Gravity` (so Coroner still sees a taming death); otherwise the damage is the game's own for that fall, clamped to 30 to 80 and to at most health - 1, so it always hurts and never kills. A carrot tames it outright. After a try that fails (thrown, or the rider jumped off early or came off any other way), the host sends it straight back to the spot where that ride began (`Wild.GoBack`, using `Pegasus.MountedAt`), and that spot becomes its home to wander around.
- **Riding.** Look at it and press Interact (E). Move keys steer (it turns towards where you push, then goes the way it faces), Jump takes off and climbs, Crouch sinks; E gets off near the ground. For the whole ride, `RideTips` writes the keys into the game's own top-right control tips (`HUDManager.ChangeControlTipMultiple`): "Take off / rise", "Sink / land", "Get off" (or only "Jump off while it's low" on a bucking wild one), then the saddlebag keys, then the held item's own tips as far as the lines go. Keys are read from the player's `Jump`, `Crouch` and `Interact` bindings (`InputAction.GetBindingDisplayString`, keyboard or gamepad by `localPlayerUsingController`), so rebinds show; the "Ride" and "Jump on" hover prompts use the same. The tips are re-applied if something else overwrites them, and handed back to the held item (`SetControlTipsForItem`) or cleared on dismount. Top speed is a running player's (`movementSpeed` x 2.25 x `Speed`), slowed by the rider's carry weight plus the bags' weight, at `WeightEffect` of the player's own slowdown. Acceleration and braking use the `SecondsTo...` settings; it can hover. Flying (hovering included) uses stamina (`FlyingSeconds`); with none left, too hungry, or dying, it glides down. Height is capped at `MaxHeight` above the highest outdoor AI node, and it slows and turns back near the moon's edges.
- **In the ship.** A pegasus whose feet are inside the ship's room (`StartOfRound.shipInnerRoomBounds`, the box the game uses for players and items) stops wandering: no wandering, no going home, no haynet, so it never walks out on its own (`Mind.Parked`). It can still be ridden, from inside the ship too, and it doesn't graze there (no grass), so it gets slowly hungry at `IdleHunger`. If its home is inside the ship and it's left outdoors, its home becomes where it was left.
- **Taking off with it aboard.** A postfix on `StartOfRound.ShipLeave` (every game runs it, including the automatic leave at midnight or when everyone dies) has the host turn every tame, living pegasus inside the ship into a figurine where it stands: its rider is let off, its bags are unloaded onto the ship's floor as if U had been pressed, and a `Figurine` is spawned under `elevatorTransform` (like the game's own ship items) before the pegasus is despawned. Each frame, `Figurine.Tick` (host) wakes every figurine lying on the floor (`OnTheFloor`) with `Net.LetOut` once `shipHasLanded` is true (set at the end of the game's landing sequence), the ship isn't leaving, and `elevatorTransform` hasn't moved for 1 s. The pegasus keeps its number, name, coat, bags, food, health and stamina; the jar it last came out of stays linked. Wild, dying and dead pegasi aren't turned into figurines. Being fired loses figurines with the rest of the ship's items; a team wipe keeps them (they aren't scrap).
- **Wandering.** With no rider, the host moves it: it wanders up to `Distance` from its jar, goes back exactly to it every `ReturnAfterAtLeast` to `ReturnAfterAtMost` seconds and waits there `WaitAtJar` seconds. It avoids water, quicksand, deadly or "send back" triggers, cliff edges and places with no ground below, keeping 1.5 m from them; flood water is re-checked during the day. If its jar is in a hazard, it hovers 2 m above it.
- **Hunger and health.** Food and health run from 0 to 100 %. Riding uses `RidingHunger` per minute (doubling at 200 lb of load), idling in the air or at the Company `IdleHunger`; on the ground with no rider it grazes `GrazingPerTrip` spread over a trip; it walks to the haynet to eat when hungry. At 0 % food nobody can ride it. Damage to its rider also hurts it (hits from other players only with `CrewCanHurtIt`). It heals `HealingPerMinute` while more than half fed. At 0 health it glides down, lands its rider safely and dies for good; its bags and cargo stay where it died.
- **Lightning.** In stormy weather, it can be targeted when its rider holds metal scrap or there is metal scrap in its bags (non-scrap metal in bags is ignored). The game's own warning, timing and strike are used; a strike that lands within 3.5 m of its back takes `LightningDamage` %. A roof or rock above takes the strike instead.
- **Jars landing on items.** The drop ship (`ItemDropship.OpenShipDoorsOnServer`) drops every item from one of only four points, so the fifth lands where the first did. A jar's solid box collider around another item stops that item being picked up. For `Jar.SettleSeconds` after a jar spawns, `Jar.Settle` checks whether another grabbable item rests (or will rest, by its `targetFloorPosition`) inside the jar's box; if so, the jar moves its own `targetFloorPosition` to the nearest clear spot 0.55 to 1.05 m away on the same floor (8 directions, no wall between, ground found with the game's own item-fall mask). Of two overlapping jars only the newer (higher `NetworkObjectId`) moves. Every game does this from the same positions, so nothing is sent.
- **Scan.** For 5 s after a scan, every tame pegasus on the map gets a marker with its name, distance, food and health (wild ones are left out).
- **On-screen text.** Drawn with uGUI and TextMeshPro on a screen-space canvas, in the game's terminal font (copied at runtime from `Terminal.screenText.textComponent.font`; no font is shipped), one orange tint (`Hud.Orange`, the same as Company R&D's), a near-black riding panel with a 2 px orange edge on the right edge of the screen (below the game's control tips, clear of the item slots) holding the stamina bar and the food and health line, square edges, no shadows. Status lines and scan markers are in capitals; messages are in sentence case. Crosshair prompts use the game's own `cursorTip`, and the riding keys the game's own control tips. Until the unreleased version after 0.1.3 this was IMGUI, which drew in Unity's default font.
- **Coats and names.** Each pegasus gets a name from a fixed list and a random coat number; its colours (bay, dapple grey, spotted, pinto, "magical" and others) are derived deterministically from that number. The coats are locked: a number must always look the same, because saves keep only the number.
- **Leaving.** A pegasus left outdoors when the ship leaves is gone for good, with any cargo dropped where it stood. With `PutAwayWhenLeaving` (on by default since the unreleased version after 0.1.3), the host first puts outdoor pegasi into empty jars in the ship (each one's own jar first). Pegasi inside the ship have already become figurines by then. With Company R&D installed, pegasi left at the Company stay there instead (see [Integrations](#integrations)).

## Settings

BepInEx config `BepInEx/config/nine78.pegasusinajar.cfg`, 39 settings. This table is generated from the `Bind` calls in [`Cfg.cs`](src/Pegasus/Cfg.cs). The jar, saddlebag and carrot prices are read once, when the items are registered (restart after changing them); the hay price is read each time hay is bought. Settings are not synced over the network: each game reads its own file. Things the host decides (hunger, health, wild spawns, taming, throws, wandering, hay price) use the host's values; riding physics (`Riding` section) runs on the rider's game and uses theirs; keys and volume are per player.

| Section | Key | Type | Default | Range | What it does |
|---|---|---|---|---|---|
| Jar | `Price` | int | `120` | 0 to 10000 | What a jar costs in the store. Restart the game after changing it. |
| Jar | `NewJarsHaveAPegasus` | bool | `false` |  | New jars come with a tame pegasus inside, instead of being empty. With this on, you don't need to find and tame a wild one. |
| Jar | `PutAwayWhenLeaving` | bool | `true` |  | When the ship leaves, pegasi that are still outdoors go into empty jars in the ship, one in each. Any without a jar are left behind. A pegasus inside the ship doesn't need a jar: it becomes a little figurine until the ship lands again, with this on or off. It doesn't do anything at the Company if Company R&D is installed, because they stay there. |
| Riding | `Speed` | float | `1` | 0.1 to 5 | How fast it goes, compared with a running player who isn't carrying anything. It's the same on the ground and in the air. |
| Riding | `WeightEffect` | float | `0.25` | 0 to 2 | How much weight slows it, compared with how much it slows a player. 0.25 = a quarter as much, so 105 lb leaves it at 80% speed. |
| Riding | `SecondsToFullSpeed` | float | `1.5` | 0.1 to 10 | How long it takes to reach full speed. |
| Riding | `SecondsToStopOnGround` | float | `1.5` | 0.1 to 10 | How long it takes to stop from full speed on the ground. |
| Riding | `SecondsToStopInAir` | float | `3.5` | 0.1 to 20 | How long it takes to stop from full speed in the air, before it hovers. |
| Riding | `TurnOnGround` | float | `120` | 10 to 720 | How fast it turns on the ground, in degrees a second. |
| Riding | `TurnInAir` | float | `75` | 10 to 720 | How fast it turns in the air, in degrees a second. |
| Riding | `ClimbSpeed` | float | `0.6` | 0.1 to 2 | How fast it rises and sinks, compared with how fast it goes forwards. |
| Riding | `FlyingSeconds` | float | `90` | 1 to 3600 | How long it can stay in the air, including hovering. When it runs out, it glides down. |
| Riding | `RestSeconds` | float | `30` | 1 to 3600 | How long it takes to get all its stamina back on the ground. |
| Riding | `MaxHeight` | float | `60` | 5 to 300 | How far above the highest outdoor monster point on the moon it can fly (m). |
| Saddlebags | `SaddlebagPrice` | int | `60` | 0 to 10000 | What a saddlebag costs in the store. Restart the game after changing it. |
| Saddlebags | `BagKey` | Key | `B` |  | The key that puts what you're holding in a saddlebag. With empty hands, it takes the last item out. Each player can choose their own. |
| Saddlebags | `UnloadKey` | Key | `U` |  | The key that unloads every saddlebag into the ship, when the pegasus is close to it. Each player can choose their own. |
| Food and health | `RidingHunger` | float | `12` | 0 to 100 | How much of its food it uses each minute while it's being ridden with no weight (%). It's twice as much at 200 lb, and keeps going up after that. |
| Food and health | `IdleHunger` | float | `2` | 0 to 100 | How much of its food it uses each minute when nobody is riding it and it can't graze: in the air, or at the Company (%). |
| Food and health | `GrazingPerTrip` | float | `50` | 0 to 1000 | How much food it would get from grazing for a whole trip, after its normal hunger (%). It grazes when nobody is riding it and it's on the ground, but never at the Company. |
| Food and health | `HayPrice` | int | `50` | 0 to 10000 | What it costs to fill the haynet. A full net can feed an empty pegasus completely, or be shared. |
| Food and health | `CarrotPrice` | int | `30` | 0 to 10000 | What a carrot costs in the store. Restart the game after changing it. |
| Food and health | `CarrotFood` | float | `10` | 0 to 100 | How much food a carrot gives a tame pegasus (%). It tames a wild one instead. |
| Food and health | `HealingPerMinute` | float | `5` | 0 to 100 | How much health it gets back each minute when it's more than half full (%). |
| Food and health | `LightningDamage` | float | `80` | 0 to 100 | How much health lightning takes when it strikes the pegasus (%). Anyone close by is hurt or killed by it as usual. |
| Food and health | `CrewCanHurtIt` | bool | `false` |  | Hits from other players on its rider hurt it too. |
| Wild pegasi | `ChanceOnSafestMoons` | float | `3` | 0 to 100 | The chance each day that there's a wild pegasus on a moon with the safest risk level, D (%). Moons in between get a chance in between. There's never more than one a day, and never any at the Company. |
| Wild pegasi | `ChanceOnRiskiestMoons` | float | `15` | 0 to 100 | The same, for a moon with the riskiest level, S+++ (%). |
| Wild pegasi | `MoonChances` | string | `""` |  | Your own chances for some moons, which replace the ones above. For example: Experimentation:10, March:0 |
| Wild pegasi | `TameChance` | float | `25` | 0 to 100 | The chance that jumping on a wild one tames it the first time (%). |
| Wild pegasi | `TameChanceAfterEachThrow` | float | `15` | 0 to 100 | How much that chance goes up each time it throws someone off (%). Jumping off early doesn't change it. |
| Wild pegasi | `ThrowHeightAtLeast` | float | `18` | 0 to 100 | The lowest it climbs before it throws its rider off (m). The fall always hurts, from any height, but only ThrowDeathChance decides whether it kills. |
| Wild pegasi | `ThrowHeightAtMost` | float | `34` | 0 to 100 | The highest it climbs before it throws its rider off (m). |
| Wild pegasi | `ThrowDeathChance` | float | `10` | 0 to 100 | The chance that being thrown off kills the rider (%). The host rolls it once for each throw, so it's the same for everyone. Otherwise the landing hurts like a bad fall (30 to 80 health), but always leaves them alive. 0 = a throw never kills, 100 = it always does. |
| Sounds | `Volume` | float | `0.6` | 0 to 1 | How loud its sounds are. 0 turns them off. Each player can choose their own, and monsters can't hear them. |
| Wandering | `Distance` | float | `40` | 2 to 200 | How far it goes from its jar when nobody is riding it, in any direction (m). |
| Wandering | `ReturnAfterAtLeast` | float | `60` | 5 to 3600 | The shortest time before it goes back to its jar (seconds). |
| Wandering | `ReturnAfterAtMost` | float | `180` | 5 to 3600 | The longest time before it goes back to its jar (seconds). |
| Wandering | `WaitAtJar` | float | `10` | 0 to 600 | How long it stays by its jar each time it's back (seconds). |

## How it works

### Authority

The **host** owns every pegasus's data and decides everything that matters: who rides, what's in each jar and each saddlebag, food, health, taming, deaths and saving. **Movement** belongs to whoever is riding (the rider's game simulates it and sends its state); with no rider, the host moves it. Every other game interpolates towards the last state it heard. Clients send requests; the host validates them (distance, who is riding, whether it's wild, dying and so on) before acting.

### Files

Everything is in one namespace, `PegasusMod`; the folders group the files by feature. Each file holds one class (or one part of a `partial` class) with one job.

| File | Job |
|---|---|
| [`Plugin.cs`](src/Pegasus/Plugin.cs) | BepInEx entry point. `Awake` binds settings, registers with LethalConfig and Coroner if present, loads models, registers the network prefabs and shop items, applies every Harmony patch with `PatchAll`, and creates a hidden `DontDestroyOnLoad` runner object with the `Hud` |
| [`Cfg.cs`](src/Pegasus/Cfg.cs) | `Cfg`: every setting (`Plugin.C`) |
| **`Creature/`** | **One pegasus outdoors** |
| [`Pegasus.cs`](src/Pegasus/Creature/Pegasus.cs) | `Pegasus`: its state, starting and ending, the frame update, following the state it hears from others, messages and sounds for what changed, animations and beats |
| [`PegasusBody.cs`](src/Pegasus/Creature/PegasusBody.cs) | `Pegasus` (second part): movement, collision of its whole body against walls, the ground under it, landing, the moon's limits |
| [`Mind.cs`](src/Pegasus/Creature/Mind.cs) | `Mind`: host-side wandering, going home, going to eat, staying out of hazards |
| [`Area.cs`](src/Pegasus/Creature/Area.cs) | `Area`: the moon's limits from its outdoor AI nodes and the ship |
| [`Hazard.cs`](src/Pegasus/Creature/Hazard.cs) | Finding water, quicksand, deadly triggers and edges, and the checks `Mind` uses so it never wanders into them |
| [`Findable.cs`](src/Pegasus/Creature/Findable.cs) | Clears LethalLib's `HideAndDontSave` flag on spawned copies so `FindObjectsOfType` sees them (pegasus, jar and goods prefabs) |
| **`Care/`** | **Food, health, taming and weather** |
| [`Care.cs`](src/Pegasus/Care/Care.cs) | `Care`: hunger, grazing, healing, damage, death, and the patches that pass a rider's hits on to the pegasus |
| [`Haynet.cs`](src/Pegasus/Care/Haynet.cs) | `Haynet`: the net on the hull, the terminal command and store line |
| [`Wild.cs`](src/Pegasus/Care/Wild.cs) | Spawning wild ones, taming, bucking, climbing and throwing, going back to where a failed ride began |
| [`Storm.cs`](src/Pegasus/Care/Storm.cs) | Lightning on pegasi and their bags; `Fox` (the kidnapper fox pulls its target off the pegasus) |
| **`Riding/`** | **The rider's side** |
| [`Riding.cs`](src/Pegasus/Riding/Riding.cs) | Reading input, steering, getting on and off (including finding gentle ground to step off onto), keeping the rider in the seat, the seated pose, interaction prompts |
| [`Cargo.cs`](src/Pegasus/Riding/Cargo.cs) | Saddlebag contents: packing, taking out, unloading into the ship (with scrap credited to the player), dropping everything, weight |
| [`Throw.cs`](src/Pegasus/Riding/Throw.cs) | The landing after a wild one throws you: carries out the host's death roll in place of the game's fall damage |
| **`Items/`** | **Things you buy and carry** |
| [`Jar.cs`](src/Pegasus/Items/Jar.cs) | The jar item (`GrabbableObject`): what's inside, opening and closing, the tiny pegasus, its saved state, moving aside from items it lands on. Borrows the pickle jar's icon and sounds once the game's items exist |
| [`Goods.cs`](src/Pegasus/Items/Goods.cs) | Base class for used-up items, plus `Saddlebag` and `Carrot` |
| [`Figurine.cs`](src/Pegasus/Items/Figurine.cs) | The figurine a pegasus in the ship becomes when the ship takes off (`TakeOff`), and waking it up once the ship has landed and stopped (`Tick`, `Wake`) |
| **`Network/`** | **Messages, saving and the round** |
| [`Net.cs`](src/Pegasus/Network/Net.cs) | `Net`: the named messages, reading and sending them, and asking the host to act |
| [`NetHost.cs`](src/Pegasus/Network/NetHost.cs) | `Net` (second part): the host's request handler, letting out, putting in, `PutAway`, `LeaveBehind` |
| [`PegData.cs`](src/Pegasus/Network/PegData.cs) | One pegasus's saved details |
| [`Store.cs`](src/Pegasus/Network/Store.cs) | The host's list of every pegasus, and saving and loading it |
| [`RoundPatches.cs`](src/Pegasus/Network/RoundPatches.cs) | Lobby, landing, leaving and saving hooks |
| **`Display/`** | **What you see and hear** |
| [`Model.cs`](src/Pegasus/Display/Model.cs) | Loads `pegasus.bytes` and `jar.bytes` (formats described in `tools/export.py` and `tools/export_jar.py`), builds skinned meshes, hangs saddlebags from bones, and applies coats (texture painted on a worker thread, applied on the main thread) |
| [`PegAnim.cs`](src/Pegasus/Display/PegAnim.cs) | Plays and cross-fades the animation clips on one pegasus |
| [`Shapes.cs`](src/Pegasus/Display/Shapes.cs) | Small models made of plain-coloured parts (saddlebag, carrot, haynet) |
| [`Sounds.cs`](src/Pegasus/Display/Sounds.cs) | Every sound is synthesised at start-up from a fixed seed; they play through the game's sound-effects volume and are not audible to enemies |
| [`Hud.cs`](src/Pegasus/Display/Hud.cs) | uGUI + TextMeshPro in the terminal font: stamina bar, food and health line, short messages, scan markers |
| [`RideTips.cs`](src/Pegasus/Display/RideTips.cs) | The riding keys in the game's control tips for the whole ride, with the player's own bindings |
| **`Coats/`** | **The coat painter.** Nothing here uses Unity, so `tools/coat_preview` compiles the same files outside the game |
| [`Coat.cs`](src/Pegasus/Coats/Coat.cs) | One coat from its number: colour, dilution, pattern, markings, and painting the texture |
| [`CoatMap.cs`](src/Pegasus/Coats/CoatMap.cs) | Where each texture pixel is on the body, and which part it's on |
| [`BodyNoise.cs`](src/Pegasus/Coats/BodyNoise.cs) | Noise from a place on the body, so patterns cross the texture's seams |
| **`Compat/`** | **Other mods** |
| [`CompanyStay.cs`](src/Pegasus/Compat/CompanyStay.cs) | Company R&D integration |
| [`CoronerSupport.cs`](src/Pegasus/Compat/CoronerSupport.cs), [`LethalConfigSupport.cs`](src/Pegasus/Compat/LethalConfigSupport.cs) | Soft integrations |
| **`SelfTest/`** | The in-game test driver. **Compiled only in Debug** (see [Building it](#building-it)) |

### Flow

1. **Load** (`Plugin.Awake`): settings, integrations, models, prefabs `Pegasus_Pegasus`, `Pegasus_Jar`, `Pegasus_Saddlebag`, `Pegasus_Carrot` (LethalLib `NetworkPrefabs`), shop items (LethalLib `Items.RegisterShopItem`), Harmony.
2. **Lobby** (`StartOfRound.Awake` prefix): clears the live list; the host loads `Store` from the save file *before* the ship's items load, so jars can be told what's inside. `StartOfRound.Start` postfix: registers the named-message handlers, borrows the pickle jar's icon and sounds, builds this game's haynet (shown only if the host's save says it's up; a client asks the host with `askhay`).
3. **Landing** (`StartOfRound.OnShipLandedMiscEvents` postfix): works out the moon's limits, clears the hazard cache, and the host rolls for a wild pegasus. With Company R&D at the Company, pegasi that stayed there are let out again about 3.5 s after the level loads (after Company R&D has restored its items).
4. **Round:** the rider's game steers; the host runs wandering, hunger, health, taming and the haynet, and handles requests. Clients ask for the details of any pegasus or jar they haven't heard about (`ask`, `askjar`).
5. **Leaving** (`StartOfRound.ShipHasLeft` postfix, and `RoundManager.DespawnPropsAtEndOfRound` prefix so jars still exist): the haynet is emptied; the host runs `PutAway` if enabled, then `LeaveBehind`: at the Company with Company R&D, pegasi are remembered (`Stays`) and jars kept there marked (`Kept`); anywhere else they're removed from `Store`. Riders are dismounted, cargo dropped, and the network objects despawned.
6. **Save** (`GameNetworkManager.SaveGame` prefix, host only): only in orbit (`inShipPhase`), because the game only saves the ship's items then. It prunes `Store` to pegasi in a jar on the ship or kept at the Company, then writes it. A save during a visit is skipped on purpose, so after a crash or quit everything goes back to the last orbit save.
7. **Fired** (`StartOfRound.playersFiredGameOver` prefix, host): pegasi staying at the Company are dropped from the save, unless Company R&D's `Getting fired / KeepScrap` keeps stored items. The haynet stays up (once hay has been bought it stays for good).

### Saving

Three ES3 keys in the current save file, written by the host:

| Key | Value |
|---|---|
| `Pegasus_Pegasi` | JSON list of `PegData`: `Id`, `Name`, `Coat`, `Stamina`, `Food`, `Health`, `Bags`, `Wild`, `Tries`, `Stays`, `Kept`, `X`, `Y`, `Z`, `Yaw` |
| `Pegasus_NextId` | The next pegasus number |
| `Pegasus_HaynetUp` | Whether hay has been bought for this ship, so the haynet is there (bool) |

A jar saves one integer through the game's own item save data: above 0 is the pegasus inside, -1 is empty, and -2 or less is empty but home to pegasus 1, 2, 3...

### Networking

All traffic uses Netcode `CustomMessagingManager` named messages. JSON payloads (`Msg`, serialised with Newtonsoft.Json) unless noted.

| Message | Direction | Delivery | Content |
|---|---|---|---|
| `Pegasus.Act` | client to host (the host calls its handler directly for itself) | reliable sequenced | A request: `ask`, `askjar`, `askhay`, `ride`, `bail`, `thrown`, `hurt`, `load`, `takeout`, `unload`, `fit`, `feed`, `hay`, `off`, `open`, `close` |
| `Pegasus.Info` | host to clients | reliable sequenced | One pegasus's rider, `PegData`, bag contents, items dropped, dying/dead state, taming state |
| `Pegasus.Jar` | host to clients | reliable sequenced | A jar's contents (pegasus number and its `PegData`) |
| `Pegasus.Care` | host to clients | reliable sequenced | Food and health |
| `Pegasus.Hay` | host to clients | reliable sequenced | Binary: how much hay is in the net (float), then whether the net is up (bool; a client treats a message without it, from an older host, as up) |
| `Pegasus.Away` | host to clients | reliable sequenced | How many pegasi `PutAway` put into jars (an int), for the message |
| `Pegasus.State` | mover to host, host to everyone else | **unreliable** sequenced | Binary: network id, position, velocity, yaw, in-air flag, stamina. The host only accepts it from the current rider; NaN or infinite values are dropped |

Riding does not use the game's seated flags (`inSpecialInteractAnimation`, `inVehicleAnimation`): they change how enemies treat the rider and block items and scanning. Only `disableMoveInput` is set, and the `LateUpdate` patches keep the rider in the seat on every game.

### Assets

Embedded resources (`src/Pegasus/Resources`, logical names `Pegasus.*`): `pegasus.bytes` (mesh, skeleton, animation clips), `jar.bytes`, `bag.bytes`, `carrot.bytes`, `haynet.bytes`, `wings.jpg`, `saddlebag_icon.png`, `carrot_icon.png`. There is no Unity project and no asset bundle. Materials are made at run time from the game's own shaders once they're loaded. The jar, saddlebag and carrot borrow the game's own item sounds; the jar also borrows the pickle jar's icon. The pipeline that makes the `.bytes` files is in `tools/` (Blender 4.4): `rig.py` joins the skeletons, `clips.py` makes the animations, `export.py`, `export_jar.py` and `export_goods.py` export; `make_wings.py` paints the wing texture with code.

### Integrations

- **LethalConfig** (soft). Every setting is added with a matching control (ranged numbers as sliders, bools as checkboxes, keys as enum dropdowns, text as input fields) and its description; all are marked "requires restart". Only `LethalConfigSupport.Register` touches LethalConfig types, behind a `Chainloader.PluginInfos` check and `NoInlining`, so the mod loads without it.
- **Coroner** (soft). Registers three causes of death: `DeathPegasusTaming` (gravity death within 15 s of leaving a wild pegasus in the air), `DeathPegasusFellOff` (the same for a tame one) and `DeathPegasusLightning` (blast, electrocution or burning within 3 s and 12 m of a strike on a pegasus). A prefix on `PlayerControllerB.KillPlayer` sets the cause on the dying player's own game. Each key is registered once at startup and the cause Coroner returns is kept and reused (0.1.3; until 0.1.2 each death registered it again, which Coroner logs as an error). The text lines ship in `BepInEx/config/EliteMasterEric-Coroner/Strings_en-us_pegasusinajar.xml` (source: [release/coroner](release/coroner)).
- **[Company R&D](https://github.com/9-7-8/company-rnd)** (soft). At the Company, Company R&D keeps items left there; this mod keeps the pegasi to match (`CompanyStay`): outdoor pegasi are remembered with their position and put back on the next visit, and jars Company R&D keeps are marked `Kept`. It reads Company R&D's `Getting fired / KeepScrap` setting from its config for the fired case. No Company R&D types are referenced.
- **Enemies.** Hits on the rider are detected through `DamagePlayer`, so any enemy works. The kidnapper fox (`BushWolfEnemy`) is checked by the host and pulls its target off the pegasus. Riders stay normal players to the game; while an enemy has a rider in a kill animation (`inAnimationWithEnemy`), the seat is not enforced. None of this has been tested with real enemies.

## Game methods it patches

**24 game methods, 29 patches.** Generated from the built Release DLL (`PegasusInAJar.dll` 0.1.2, plus rows 23 and 24 added by hand after it) with a Mono.Cecil inventory of Harmony attributes, manual `Harmony.Patch` calls and MonoMod `On.`/`IL.` hooks, and checked against the `[HarmonyPatch]` attributes in the source. All are Harmony attribute patches applied by one `Harmony.PatchAll` in `Plugin.Awake`. There are **no transpilers, no manual patches and no MonoMod hooks**. `PlayerControllerB` is in `GameNetcodeStuff`; the other types are in the global namespace of `Assembly-CSharp`. The Coroner prefix is applied whether or not Coroner is installed, but returns at once without it.

| # | Game method | Patch | Can skip the original? | Patch method | Why |
|---|---|---|---|---|---|
| 1 | `PlayerControllerB::DamagePlayerFromOtherClientClientRpc` | Prefix | No | `Care/HurtPatches.Before` | Marks that the damage now being applied came from another player (sets a flag) |
| 1 | `PlayerControllerB::DamagePlayerFromOtherClientClientRpc` | Finalizer | No | `Care/HurtPatches.After` | Clears that flag even if the RPC throws; passes the exception through unchanged |
| 2 | `PlayerControllerB::DamagePlayer` | Prefix | No | `Care/HurtPatches.Damage` | Records the local player's health and the pegasus they're riding before the hit |
| 2 | `PlayerControllerB::DamagePlayer` | Postfix | No | `Care/HurtPatches.Damaged` | If the rider really lost health (or died), asks the host to hurt the pegasus by the same amount; hits from other players only with `CrewCanHurtIt` |
| 3 | `Terminal::ParsePlayerSentence` | Prefix | Yes (returns bool) | `Haynet/TerminalPatches.Buy` | `HarmonyPriority.High`. If the typed text is exactly `hay` or `buy hay` (and no confirmation is pending), returns its own node and **skips the original**; otherwise runs the original |
| 4 | `Terminal::TextPostProcess` | Prefix | No | `Haynet/TerminalPatches.List` | Adds the hay line after `[buyableItemsList]` on the store page |
| 5 | `StartOfRound::playersFiredGameOver` | Prefix | No | `CompanyStay/FiredPatch.Prefix` | Host: when the crew is fired, forgets pegasi staying at the Company unless Company R&D keeps stored items, then saves |
| 6 | `PlayerControllerB::KillPlayer` | Prefix | No | `CoronerSupport/Patches.Before` | Only when Coroner is installed: sets a pegasus cause of death on the local player's game (taming throw, falling off, lightning) |
| 7 | `HUDManager::PingScan_performed` | Prefix | No | `Hud/ScanPatch.Prefix` | Remembers `playerPingingScan` before the scan input is handled |
| 7 | `HUDManager::PingScan_performed` | Postfix | No | `Hud/ScanPatch.Postfix` | If a scan really started, shows the pegasus markers for 5 s |
| 8 | `StartOfRound::Awake` | Prefix | No | `RoundPatches.Early` | Clears the live list; host loads the saved pegasi before the ship's items (and jars) load |
| 9 | `StartOfRound::Start` | Postfix | No | `RoundPatches.Begin` | Registers the named-message handlers, borrows the pickle jar's icon and sounds, builds the haynet |
| 10 | `StartOfRound::OnShipLandedMiscEvents` | Postfix | No | `RoundPatches.Landed` | Works out the moon's limits, forgets cached hazards, host rolls for a wild pegasus |
| 11 | `StartOfRound::ShipHasLeft` | Postfix | No | `RoundPatches.Left` | Empties the haynet; host puts away or leaves behind pegasi still outdoors |
| 12 | `RoundManager::DespawnPropsAtEndOfRound` | Prefix | No | `RoundPatches.Cleared` | Same leave-behind pass, before the game despawns what was left outside, so jars still exist to check |
| 13 | `GameNetworkManager::SaveGame` | Prefix | No | `RoundPatches.Saving` | Host, in orbit only: prunes and writes the saved pegasi (`Pegasus_Pegasi`, `Pegasus_NextId`) and whether the haynet is up (`Pegasus_HaynetUp`) |
| 14 | `PlayerControllerB::LateUpdate` | Prefix | No | `Riding/Patches.KeepOn` | Puts every rider in their seat before the game places the camera; for the local rider, zeroes fall value and external forces |
| 14 | `PlayerControllerB::LateUpdate` | Postfix | No | `Riding/Patches.SitDown` | After the game's animation: seated pose (legs around the pegasus, hips facing forward, only chest and head follow the look) |
| 15 | `PlayerControllerB::Jump_performed` | Prefix | Yes (returns bool) | `Riding/Patches.NoJump` | **Skips the original** for the local rider (Jump climbs instead) |
| 16 | `PlayerControllerB::Crouch_performed` | Prefix | Yes (returns bool) | `Riding/Patches.NoCrouch` | **Skips the original** for the local rider (Crouch sinks instead) |
| 17 | `PlayerControllerB::Interact_performed` | Prefix | Yes (returns bool) | `Riding/Patches.Interact` | **Skips the original** when E is used to get on, get off, or jump off a wild one; otherwise runs it |
| 18 | `PlayerControllerB::SetHoverTipAndCurrentInteractTrigger` | Postfix | No | `Riding/Patches.ShowTip` | If the game shows no tip, shows the pegasus prompts (ride, jump on, saddlebag keys) |
| 19 | `PlayerControllerB::TeleportPlayer` | Prefix | No | `Riding/Patches.Teleported` | Something else moved the local rider (teleporter etc.): dismounts them |
| 20 | `StormyWeather::Update` | Prefix | No | `Storm/Patches.Before` | Remembers the metal object the storm is aiming at (the game forgets it as it strikes) |
| 20 | `StormyWeather::Update` | Postfix | No | `Storm/Patches.After` | Host: drops the target if it's non-scrap metal packed in a saddlebag |
| 21 | `StormyWeather::PlayThunderEffects` | Postfix | No | `Storm/Patches.Strike` | Host: after a real targeted strike, hurts the pegasus if the strike landed within 3.5 m of its back |
| 22 | `StormyWeather::SetStaticElectricityWarning` | Postfix | No | `Storm/Patches.Warn` | Shows a warning to the rider and anyone within 30 m when the static warning is on an item hidden in a bag |
| 23 | `StartOfRound::ShipLeave` | Postfix | No | `RoundPatches.TakingOff` | Host: the ship is starting to take off, so every tame pegasus inside it becomes a figurine (`Figurine.TakeOff`) |
| 24 | `PlayerControllerB::PlayerHitGroundEffects` | Prefix | No | `Throw/LandPatch.Prefix` | Local player only, and only on the first landing within 15 s of a wild pegasus throwing them: clears `takingFallDamage` so the game adds no fall damage of its own, then applies the host's roll (kill, or 30 to 80 damage that leaves them alive) through `DamagePlayer` |

Not patches, but game methods it calls or overrides: `GrabbableObject.Update` (overridden by `Jar` to move aside from items it landed on), `GrabbableObject.GetItemDataToSave` / `LoadItemSaveData` (overridden by `Jar` and `Figurine` to save which pegasus), `HUDManager.ChangeControlTipMultiple` / `ClearControlTips` and `GrabbableObject.SetControlTipsForItem` (the riding tips).

## Building it

- Requirements: .NET SDK (the project targets netstandard2.1), Lethal Company installed (references come from `Lethal Company_Data/Managed`, publicised by `BepInEx.AssemblyPublicizer.MSBuild`), and a Thunderstore Mod Manager profile with BepInEx and LethalLib (the `Profile` property, `HomeBase-dev` by default). LethalConfig and Coroner are compile-time references for the soft integrations: set `LethalConfigDll` and `CoronerDll` (environment or `-p:`) if the default profile paths don't exist. Paths in [`Pegasus.csproj`](src/Pegasus/Pegasus.csproj) will need changing on another computer.
- `dotnet build -c Release src/Pegasus` builds what ships. Release builds exclude the `SelfTest/` folder and every `#if DEBUG` block, so they contain no test code.
- `dotnet build -c Debug src/Pegasus` builds it with the self-test, which `tools/selftest.sh` uses.
- The build never copies itself into a mod manager profile. `tools/selftest.sh` copies a Debug build into the dedicated test profile, and refuses to run while the game is open.
- `python -I tools/package_release.py` builds Release, decompiles the whole DLL with `ilspycmd` and refuses to package if any test-code pattern (`SelfTest`, `--pegasus-`, the test-only helpers) is found, checks the version matches `Plugin.cs` and the changelog, checks the coats are locked, then writes `release/PegasusInAJar-<version>.zip` (manifest, icon, README, CHANGELOG, LICENSE, CREDITS, the DLL and the Coroner strings) and scans it for private names. It never uploads anything and never overwrites an existing package. `--check <dll>` runs only the test-code check.
- `tools/check_patches.ps1` checks that every game method the mod patches still exists in the game's `Assembly-CSharp.dll`.
- The models' original downloads aren't in this repo. To rebuild the animations, get them from the links in [CREDITS.md](CREDITS.md), then use Blender 4.4 with `--background --factory-startup --disable-autoexec` (never turn on scripts in the downloaded files). `tools/coat_preview` paints coats without the game.

## Testing

**Nobody has played it by hand yet, and nobody has played it with other people: human multiplayer play hasn't been done.** So far it has been through our automated checks in the game, on Lethal Company v81, on one Windows PC, mostly with one player (the host), plus automated two-client LAN checks. They're our own checks, not proof that it works in a real game with friends. The full set ran on the 0.1.0 code. 0.1.1 added LethalConfig and Coroner support; two of the checks and a smoke test were run for it. 0.1.2 is the same code as 0.1.1 without the test code (now only in Debug builds). 0.1.3 fixes Coroner support (each death line is registered once; before, every pegasus death made Coroner log a duplicate-key error); its release DLL was run in a smoke test with a real pegasus fall death, before and after the fix.

**Help test it with two players:** [how to test](https://9-7-8.github.io/LC_PegasusInAJar/test-logs/HOW-TO-TEST.html) gives the mods to install, who does what, and where to send the logs.

### How a test run works

1. `tools/check_patches.ps1` checks that every game method the mod changes exists.
2. `sh tools/selftest.sh` builds the mod in Debug (only Debug builds have the self-test; release builds have no test code), copies it into a test profile in the mod manager that has only this mod and LethalLib (with `rnd`, the Company R&D build too), and starts the game through Steam with `--pegasus-selftest`. It won't start if the game is already open, or with less than 5.5 GB of memory free.
3. The mod's own test driver (`src/Pegasus/SelfTest*.cs`) hosts a LAN game on a throwaway save, lands, and does things a player would: opens the jar, mounts, rides and flies, loads and unloads the saddlebags, feeds it, lets it wander, and so on. It measures what happened (positions, speeds, slopes, health, items) and takes pictures.
4. It writes every check, passed or failed, to `BepInEx/Pegasus-selftest.txt` in the profile, and quits. The script prints that file.
5. `sh tools/reload_test.sh` is four launches in a row, with Company R&D: during a visit to the Company, the first one makes the game really crash, and the second loads the save and checks the pegasi. The third really quits, and the fourth checks again.

The smoke test for 0.1.1 is a separate automated run: start the game, reach the main menu, start a new save, land on Experimentation, die, let the ship take off, and be alive again in orbit (6 steps). It then reads the log for errors and exceptions.

| Test | Checks |
|---|---|
| Everything, with Company R&D: Experimentation and the Company, then another moon and back | 91 |
| The basics, without Company R&D | 55 |
| Coats, sitting, walls, saddlebags, food, hay, wild ones, health, dying, lightning and sounds | 134 |
| Staying out of hazards: made-up ones on Assurance, and real ones on March and Adamance | 40 |
| Really leaving with `PutAwayWhenLeaving` on while riding, then being fired | 20 |
| A real crash, and quitting, at the Company with Company R&D, then loading the save (four launches) | 41 |

Some of what was measured:

- **Sitting:** whichever way the rider looked, even straight behind, their hips faced exactly the same way as the pegasus, and their camera wasn't changed. Before, looking back turned the whole rider backwards.
- **Saddlebags:** it really picked up items, and loaded and unloaded the bags. Scrap was counted once. Company R&D kept an item from the bags of a pegasus left at the Company.
- **Throwing:** it threw its rider from 35.9 m, and the game's own fall damage makes that deadly. Dying was turned off for the test.
- **Lightning:** the game's own lightning hit the pegasus in the open. Under a roof, it hit the roof instead.
- **Hazards:** in 210 seconds of wandering, it was never in a hazard or over nothing. Without the new checks, many of the places on the ground it could have chosen were in hazards (143 of 297 near water on March).
- **Getting off on steep ground:** a player put straight on a steep slope slid 6.7 m or more in 1.5 seconds. Getting off there put them on gentler ground, and they didn't slide.

### Automated two-client LAN checks

[test-logs/](test-logs): two copies of the game on one PC, connected over LAN and driven by a test plugin that lives only in test profiles. The host lands, brings a piece of scrap to the ship and takes off; the client joins, dies on the moon and is alive again in orbit. Each folder has a `summary.md` and both sides' logs. They catch basic multiplayer errors; **they are not human play, and don't count as a multiplayer test.**

- [2026-12-02-automated-2client-lan](test-logs/2026-12-02-automated-2client-lan): Pegasus in a Jar 0.1.1. Result: PASS (one `NullReferenceException` on each side, at the main menu).
- [2026-12-02-automated-2client-lan-combined-pack](test-logs/2026-12-02-automated-2client-lan-combined-pack): all our mods and forks together, with Pegasus in a Jar 0.1.1. Result: PROBLEMS; the client never joined, so the run didn't complete.

### Not tested

- the unreleased changes after 0.1.3 (a pegasus staying put in the ship, the figurine on take-off and waking on landing, the throw death roll, the restyled on-screen text): the self-test checks for them are written but haven't been run in the game yet
- playing with other people
- how riding feels, and how the sounds sound (nobody has played it by hand yet)
- monsters attacking or grabbing riders
- most other moons, modded moons, and real flooding
- mods that replace player models
- being fired with pegasi at the Company, or quitting or crashing anywhere else
- the haynet with mods that change the ship, and unusual items in the bags
- big modpacks
- the Coroner death lines for being thrown off while taming and for lightning (falling off a tame one was tested with a helper that sets up the fall; the wild throw and lightning use the same code but haven't happened with Coroner installed)
- the LethalConfig menu itself, opened and changed by hand

### Every test run

Copied from [TESTING.md](TESTING.md), which also has a summary by version. Every run was with one player, the host. Launches that never started (not enough memory) aren't listed. The crash and quit test is four launches; where the records give them together, they're one row.

<details>
<summary>Every test run (39)</summary>

| Date | Mod version | Game | Players | Other mods installed | What was done | Result |
|---|---|---|---|---|---|---|
| 2026-11-29 | First version (before 0.1.0) | v81 | 1 | None (LethalLib only) | Self-test: jar, riding, wandering | 41/45: new items count as indoors, grazing lowered its head, it hovered instead of walking; fixed |
| 2026-11-29 | First version | v81 | 1 | None | Self-test | 46/46 |
| 2026-11-29 | First version | v81 | 1 | None | Self-test, with higher wings and the seat further back | 47/47 |
| 2026-11-29 | First version | v81 | 1 | Company R&D | Self-test, then the Company: a pegasus left there while the ship went to another moon | 77/77 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Self-test with putting away and saving | 82/84: the rider landed 5.1 m away after getting off, and it never walked in 110 s; fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Self-test | 84/84, but the rider still moved 1.9 m after getting off; looked into |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Self-test, logging the rider after getting off | 53/53 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Not recorded | Getting off beside a steep slope | 55/56: the slope was too short to make the player slide; test changed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Not recorded | Getting off beside a steep slope at least 2.5 m long | 56/56: a player slid 7.21 m on 56 degrees; getting off there put them on 35 degrees, and they didn't slide |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Self-test with every fix | 87/87 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Crash and quit test, first launch | 8/9: the test put the jar's resting place in the ship, and stopped before the crash; test fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Crash and quit test, first launch | Failed before the crash: the pegasus outdoors had wandered off and didn't go into its jar; test fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Crash and quit test, first launch | 10/10, but it stopped before the crash; test fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Crash and quit test, all four launches | All passed: pegasi came back after a real crash and after quitting |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Really leaving with `PutAwayWhenLeaving` on while riding, then being fired | 20/20 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Features: coats, sitting, whole-body collision | 26/26 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Features, with everything new | 95/98: all 3 failures were in the test; a throw couldn't kill, so throws go higher now |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Features | 104/108: lightning hurt it when the strike hit a rock above, and throws measured height wrongly; both fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Features, with a roof test | 109/110: the roof check was under a rock, so it proved nothing; test fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Features | 111/111 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Everything with Company R&D, with saddlebags, food and hay | 90/92: both failures were in the test; fixed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Everything with Company R&D | 91/91 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | Leaving and being fired | 20/20 |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | Company R&D | Crash and quit test, all four launches (three used an in-between build) | All passed |
| 2026-11-29 | Before 0.1.0 | v81 | 1 | None | The basics | 55/55 |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | None | Hazards: made-up ones on Assurance, real ones on March and Adamance | 40/40 |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | None | Features | 111/111 |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | Company R&D | Everything with Company R&D | 91/91 |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | None | Leaving and being fired | 20/20 |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | Company R&D | Crash and quit test, all four launches | 10 + 10 + 11 + 10, all passed |
| 2026-11-29 | 0.1.0 code, before the rider fix | v81 | 1 | None | The basics | 55/55 |
| 2026-11-29 | 0.1.0 | v81 | 1 | None | Features, with new checks that riders face forward | 134/134 |
| 2026-12-01 | 0.1.1 | v81 | 1 | None | Features | 134/134 |
| 2026-12-01 | 0.1.1 | v81 | 1 | None | The basics | 55/55 |
| 2026-12-01 | 0.1.1 | v81 | 1 | LethalConfig, Coroner, Company R&D 0.5.4, Crew Expendable 0.1.2, Collider Fix 0.1.1, Firing & Team Wipe Patcher 0.1.1 | Smoke test: menu, new save, land on Experimentation, die, take off, back in orbit; LethalConfig and Coroner | 6/6 steps, 0 errors, 0 exceptions; 38 settings registered with LethalConfig; Coroner loaded the death lines |
| 2026-12-04 | 0.1.2 (before the fix) | v81 | 1 | Coroner 2.4.2, MoreCompany 1.14.0, VoodooEnemy 2.1.0, VileVendingMachine 1.1.2, Blame Finder 0.1.1 | Smoke test (menu, new save, land on Experimentation, die, take off, back in orbit) with a test-only helper, `tools/coroner_probe`, that turns the smoke test's death into a fall just after coming off a pegasus in the air, so the mod's own Coroner code runs as in play | 6/6 steps, but **1 error**: Coroner's "Tried to register duplicate Cause of Death key (DeathPegasusFellOff)!" at the death. The report line itself was right (`DeathPegasusFellOff`, "Fell off a pegasus and fell to their death.") |
| 2026-12-04 | 0.1.3 | v81 | 1 | Coroner 2.4.2, MoreCompany 1.14.0, VoodooEnemy 2.1.0, VileVendingMachine 1.1.2, Blame Finder 0.1.1, VoodooEnemy v81 Patch | Same | 6/6 steps, **0 errors**, 0 exceptions. Coroner recorded `DeathPegasusFellOff` ("Took the scenic route down."); no duplicate-key error |
| 2026-12-04 | Unreleased (after 0.1.3) | v81 | 1 | None | Features self-test with new checks: the haynet hidden until hay is bought, the riding keys in the game's control tips the whole ride, a wild one going back to where the ride began after a jump-off and after a 31 m throw, and two jars and a shovel dropped at one point the way the drop ship does | 146/146. Tips read "Take off / rise : [Space] \| Sink / land : [Control] \| Get off : [E]"; it was back 6.6 s after the throw; each jar moved about 0.56 m off the shovel |
| 2026-12-04 | Unreleased (after 0.1.3) | v81 | 2 (two copies on one PC, LAN, automated) | None (Blame Finder rode along) | Two-client LAN smoke test | **Stopped early:** the run was ended when the PC ran low on memory, while the ship was landing. Before that: the client joined, and its log says "The host says the haynet is not up yet" (a joining player asks the host whether the net is up). Only the game's own start-up error |

</details>

## Known limits and compatibility

- Its wings can go through walls. The rest of its body can't, unless it's stuck on the way home with no rider, or its jar is right next to a wall. Its tail can too.
- Outdoors only: a jar only opens on a moon after landing, outside the facility and the ship, and not while you're riding.
- Leaving one behind anywhere but the Company (with Company R&D) loses it for good, unless `PutAwayWhenLeaving` is on and there's an empty jar in the ship.
- Saving happens only in orbit (by design, matching the game). A crash or quit during a visit rolls pegasi back to the last orbit save.
- Settings are not synced; give every player the same config.
- Bodies don't fit in saddlebags. Unusual modded items in bags haven't been tested.
- The haynet is placed at a fixed point on the vanilla ship's hull (`Haynet.At`); mods that change the ship's shape may put it in the wrong place (untested).
- Mods that replace player models: the seated pose needs the vanilla thigh, shin and foot bones; a model without them isn't posed (untested).
- `Terminal.ParsePlayerSentence` is patched at high priority and returns its own node only for exactly `hay` or `buy hay` (and not while the terminal is waiting for another confirmation); everything else falls through to the game and other terminal mods.
- The rider's `Jump_performed`, `Crouch_performed` and `Interact_performed` are skipped while riding; other mods that hook those inputs won't see them then.

## Licence and credits

The code is GPL-3.0, see [LICENSE](LICENSE). The horse and jar models aren't, and the saddlebag is CC0; see [CREDITS.md](CREDITS.md):

- "Pegasus" by Erina eka syaharani, CC BY 4.0, changed (skeletons joined, at most 4 bones per vertex, new body texture layout, new animations).
- "Transparent Glass Jar with Green Lid - 3D Model" by Cygnos, CC BY 4.0, resized with new materials.
- "Bag" by Quaternius, CC0.
- Coat colours adapted from [Procedural Horse Coats](https://github.com/9-7-8/Procedural-Horse-Coats).
- Carrot, haynet, wing texture and sounds are made with code for this mod.

Nothing from the game is included. This is an unofficial fan mod, not connected to the game's developer.
