# Settings

> **Spoilers:** this page explains how everything works.

They're in `BepInEx/config/nine78.pegasusinajar.cfg`. With [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) installed (from 0.1.1), they're all in its in-game menu too, with sliders and dropdowns.

- **The host's count for** everything in Wandering, Wild pegasi, and Food and health (except prices and `CrewCanHurtIt`), and for `NewJarsHaveAPegasus` and `PutAwayWhenLeaving`.
- **Each player has their own** `BagKey`, `UnloadKey`, `Volume` and `CrewCanHurtIt`. For the keys, use Unity's names, such as `B`, `U` or `LeftAlt`. `None` turns one off.
- **The rider's count for** their own speed, turning, flying time, rest and height. While nobody is riding, the host's count for rest and height. **Settings aren't shared between players yet**, so it's best if everyone's match.
- **For the prices of jars, saddlebags, carrots and hay,** everyone's should match.

## Jar
| Setting | Default | What it does |
|---|---|---|
| `Price` | 120 | What a jar costs in the store. Restart the game after changing it. |
| `NewJarsHaveAPegasus` | false | New jars come with a tame pegasus inside, instead of being empty. With this on, you don't need to find and tame a wild one. |
| `PutAwayWhenLeaving` | true | When the ship leaves, pegasi that are still outdoors go into empty jars in the ship, one in each. Any without a jar are left behind. A pegasus inside the ship doesn't need a jar: it becomes a little figurine until the ship lands again, with this on or off. It doesn't do anything at the Company if Company R&D is installed, because they stay there. |

## Riding
| Setting | Default | What it does |
|---|---|---|
| `Speed` | 1 | How fast it goes, compared with a running player who isn't carrying anything. It's the same on the ground and in the air. |
| `WeightEffect` | 0.25 | How much weight slows it, compared with how much it slows a player. 0.25 = a quarter as much, so 105 lb leaves it at 80% speed. |
| `SecondsToFullSpeed` | 1.5 | How long it takes to reach full speed. |
| `SecondsToStopOnGround` | 1.5 | How long it takes to stop from full speed on the ground. |
| `SecondsToStopInAir` | 3.5 | How long it takes to stop from full speed in the air, before it hovers. |
| `TurnOnGround` | 120 | How fast it turns on the ground, in degrees a second. |
| `TurnInAir` | 75 | How fast it turns in the air, in degrees a second. |
| `ClimbSpeed` | 0.6 | How fast it rises and sinks, compared with how fast it goes forwards. |
| `FlyingSeconds` | 90 | How long it can stay in the air, including hovering. When it runs out, it glides down. |
| `RestSeconds` | 30 | How long it takes to get all its stamina back on the ground. |
| `MaxHeight` | 60 | How far above the highest outdoor monster point on the moon it can fly (m). |

## Saddlebags
| Setting | Default | What it does |
|---|---|---|
| `SaddlebagPrice` | 60 | What a saddlebag costs in the store. Restart the game after changing it. |
| `BagKey` | B | The key that puts what you're holding in a saddlebag. With empty hands, it takes the last item out. Each player can choose their own. |
| `UnloadKey` | U | The key that unloads every saddlebag into the ship, when the pegasus is close to it. Each player can choose their own. |

## Food and health
| Setting | Default | What it does |
|---|---|---|
| `RidingHunger` | 12 | How much of its food it uses each minute while it's being ridden with no weight (%). It's twice as much at 200 lb, and keeps going up after that. |
| `IdleHunger` | 2 | How much of its food it uses each minute when nobody is riding it and it can't graze: in the air, or at the Company (%). |
| `GrazingPerTrip` | 50 | How much food it would get from grazing for a whole trip, after its normal hunger (%). It grazes when nobody is riding it and it's on the ground, but never at the Company. |
| `HayPrice` | 50 | What it costs to fill the haynet. A full net can feed an empty pegasus completely, or be shared. |
| `CarrotPrice` | 30 | What a carrot costs in the store. Restart the game after changing it. |
| `CarrotFood` | 10 | How much food a carrot gives a tame pegasus (%). It tames a wild one instead. |
| `HealingPerMinute` | 5 | How much health it gets back each minute when it's more than half full (%). |
| `LightningDamage` | 80 | How much health lightning takes when it strikes the pegasus (%). Anyone close by is hurt or killed by it as usual. |
| `CrewCanHurtIt` | false | Hits from other players on its rider hurt it too. |

## Wild pegasi
| Setting | Default | What it does |
|---|---|---|
| `ChanceOnSafestMoons` | 3 | The chance each day that there's a wild pegasus on a moon with the safest risk level, D (%). Moons in between get a chance in between. There's never more than one a day, and never any at the Company. |
| `ChanceOnRiskiestMoons` | 15 | The same, for a moon with the riskiest level, S+++ (%). |
| `MoonChances` | (empty) | Your own chances for some moons, which replace the ones above. For example: Experimentation:10, March:0 |
| `TameChance` | 25 | The chance that jumping on a wild one tames it the first time (%). |
| `TameChanceAfterEachThrow` | 15 | How much that chance goes up each time it throws someone off (%). Jumping off early doesn't change it. |
| `ThrowHeightAtLeast` | 18 | The lowest it climbs before it throws its rider off (m). The fall always hurts, from any height, but only ThrowDeathChance decides whether it kills. |
| `ThrowHeightAtMost` | 34 | The highest it climbs before it throws its rider off (m). |
| `ThrowDeathChance` | 10 | The chance that being thrown off kills the rider (%). The host rolls it once for each throw, so it's the same for everyone. Otherwise the landing hurts like a bad fall (30 to 80 health), but always leaves them alive. 0 = a throw never kills, 100 = it always does. |

## Sounds
| Setting | Default | What it does |
|---|---|---|
| `Volume` | 0.6 | How loud its sounds are. 0 turns them off. Each player can choose their own, and monsters can't hear them. |

## Wandering
| Setting | Default | What it does |
|---|---|---|
| `Distance` | 40 | How far it goes from its jar when nobody is riding it, in any direction (m). |
| `ReturnAfterAtLeast` | 60 | The shortest time before it goes back to its jar (seconds). |
| `ReturnAfterAtMost` | 180 | The longest time before it goes back to its jar (seconds). |
| `WaitAtJar` | 10 | How long it stays by its jar each time it's back (seconds). |
