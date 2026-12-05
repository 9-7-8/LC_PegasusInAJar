# Pegasus jar

> **Spoilers:** this page explains how everything works.

![A pegasus with its wings up, flying inside a glass jar with a green lid](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/jar-in-game.jpg)

*Taken in the game (v81) with an extra light, before coats were added. The horse is from [Pegasus](https://sketchfab.com/3d-models/pegasus-2e52fb6f83d145d09e8e32d57d24b404) by Erina eka syaharani, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The jar is [Transparent Glass Jar with Green Lid - 3D Model](https://sketchfab.com/3d-models/transparent-glass-jar-with-green-lid-3d-model-0f55d1afad3c4e6bb4537587de2110d9) by Cygnos, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Both have been changed for this mod. See [CREDITS.md](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/CREDITS.md) for the changes.*

**What it does:** it holds one pegasus. Use it outdoors to let the pegasus out, and use it again to put one back.

| | |
|---|---|
| Price | 120 credits |
| Where to get it | The ship's store. New ones are empty, unless `NewJarsHaveAPegasus` is on |
| Weight | 2 lb |
| Is it scrap? | No. It isn't worth anything to the Company |
| Upgrades | None |
| Uses | No limit, and no battery |
| What the game saves with it | Which pegasus is inside, or which one calls it home |

The prompt while you hold it is "Open / catch : [LMB]".

## Using it
- **Letting it out:** use a full jar (left click). You have to be outdoors, with the ship landed and not leaving. It appears about 2.5 m in front of you, or next to you if something's in the way. You drop the jar there.
- **Putting it back:** hold an empty jar within 6 m of a tame pegasus that nobody is riding, then use it. **Empty its [saddlebags](Item-Saddlebag.md) first.** They stay on, even in the jar. If there are several, it takes the nearest. Any empty jar will do.
- **Where you can carry it:** anywhere, including inside the facility. You can't open it inside the facility or in the ship.
- **Scanning a jar** shows the name of the pegasus inside, or that it's empty.
- **What's remembered:** its name, its coat number, its stamina, food and health, and how many saddlebags it has. **It doesn't get hungry in its jar**, and it doesn't heal. Its [colours](Coats.md) come from its coat number, which never changes.
- **It doesn't land on other items:** the ship's drop ship drops everything from only four spots, so a jar can come down right where another item did. If it does, the jar moves itself a little to the side, so the other item isn't stuck inside it. This only happens in the first few seconds after it appears.
- **One of each:** the same pegasus can't be in two jars, or in a jar and outdoors. If that would happen, the jar becomes empty.

## Home
When it's out, its home is where its jar is. If you put the jar down somewhere else outdoors, home moves there. If you carry the jar, or take it into the ship or the facility, home stays at its last outdoor spot.

**To keep your pegasus near the front door, put its jar down there.**

## If you leave a pegasus outdoors
An empty jar in the ship can save it when you leave: `PutAwayWhenLeaving` is on by default, and the host can turn it off. Or ride it into the ship before you leave: there it becomes a [figurine](Item-Pegasus-Figurine.md) instead, and needs no jar. See [What you keep and lose](What-You-Keep-and-Lose.md).

## Messages
| Message | Why you see it |
|---|---|
| "You can only open it outdoors, on a moon" | You're in the ship or the facility, or the ship hasn't landed or is leaving |
| "There's no pegasus close enough" | Your jar is empty, and there's no pegasus without a rider near you |
| "You need to tame it first" | The nearest one is [wild](Wild-Pegasi.md) |
| "Empty its saddlebags first" | There's something in its bags |
| "Get off first" | You tried to use it while riding |
| "Put away in an empty jar on the ship" | At least one pegasus was outdoors when the ship left. It was put in an empty jar because `PutAwayWhenLeaving` is on |

Scan it to see the name of the pegasus inside and "In its jar", or just "Jar" and "Empty".
