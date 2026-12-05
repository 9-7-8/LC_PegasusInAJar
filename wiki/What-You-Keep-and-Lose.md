# What you keep and lose

> **Spoilers:** this page explains how everything works.

**In short: your pegasus is safe in its jar on the ship, or standing inside the ship** (it becomes a [figurine](Item-Pegasus-Figurine.md) while you're away), or at the Company if you have [Company R&D](Staying-at-the-Company.md).

## When the ship leaves
| Where it is | Most moons, or the Company without Company R&D | The Company with Company R&D |
|---|---|---|
| In its jar, on the ship | You keep it | You keep it |
| Standing inside the ship | You keep it, as a figurine until the ship lands again | The same |
| In its jar, left outside the ship | **Gone for good** | Both stay there |
| Outdoors, with its jar outside too | **Both gone for good** | Both stay there |
| Outdoors, with its empty jar on the ship | It goes into the jar (`PutAwayWhenLeaving`, on by default). If the host has turned that off, **the pegasus is gone for good**. You keep the jar | It stays there. You keep the jar |
| You're riding it, outdoors | **The pegasus is gone for good**, unless there's an empty jar in the ship and `PutAwayWhenLeaving` is on (it is by default) | It stays there |
| You're riding it, inside the ship | You come off, and it becomes a figurine | The same |

There's no warning when the ship leaves without it.

- **Its saddlebags go with it.** Empty ones stay on in its jar. If it's left behind, they're lost.
- **Anything in its bags is dropped outdoors as the ship leaves, so it's lost,** even if the pegasus is put away automatically. At the Company with Company R&D, it's kept on the ground there, like anything else you leave. We tested that with one player and one item: it was still there after a trip to another moon, and there was only one of it. **Anywhere else, unload before you go.**
- **Hay left in the haynet always disappears.** The haynet itself stays for good once you've bought hay, even if you're fired.
- **A wild pegasus is gone** when the ship leaves, and so is a dead one.

## Putting pegasi away when you leave
**`PutAwayWhenLeaving` means fewer get left behind.** It's on by default (since the version after 0.1.3; before, it was off), and the host can turn it off. A settings file made by an older version keeps its old value. See [Settings](Settings.md). With it on, pegasi that are still outdoors when the ship leaves go into **empty jars in the ship**, one in each:
- A pegasus's own empty jar comes first. Then the pegasi nearest the ship get any other empty jars.
- The jar has to be **in the ship itself**. One outside doesn't count.
- Any without a jar are left behind as usual.
- It also works if someone is riding the pegasus. The rider comes off, and isn't brought back to the ship.
- Everyone sees "Put away in an empty jar on the ship" when it happens.
- At the Company with Company R&D, it doesn't do anything, because pegasi stay there. Without Company R&D, it works there too.

**We tested this by really leaving Experimentation** with one player, on v81, without Company R&D. Three pegasi were outdoors, and one was being ridden. There were two empty jars in the ship. One pegasus went into its own jar, the ridden one went into the spare, and the furthest one was left behind. The two in jars kept their names and coats. Afterwards, the rider could move again.

## Riding it into the ship
**In the ship, a pegasus stops wandering**, so it never walks out by itself. You can still ride it, from inside the ship too. There's no grass in the ship, so it doesn't graze there: it gets slowly hungry.

**If the ship takes off with it inside, it becomes a little figurine of itself** on the ship's floor, with its own coat and saddlebags. You can pick it up and carry it; it only wakes while it's lying on the ship's floor, on the ground outdoors or in the cupboard (then it wakes in front of the cupboard), so one being held waits until it's put down. Anything in its bags is unloaded onto the ship's floor first, as if you'd pressed U. **Once the ship has landed and stopped moving, it's itself again**, where the figurine lies, with the same name, food and health. This works without any jar, and with `PutAwayWhenLeaving` on or off. It's the same at the Company. Only tame pegasi do this; a wild, dying or dead one is left behind.

The figurine is kept and saved like the ship's other items. If the whole crew dies, it's kept (it isn't scrap). **If you're fired, it's lost** with everything else on the ship.

## What else can happen
| What happens | Your pegasus |
|---|---|
| It dies | **It's gone for good.** Its saddlebags and everything in them drop where it died. See [Health and danger](Health-and-Danger.md) |
| You die while riding it | You come off. It wanders, then goes back to its jar |
| You die while carrying it in its jar | The game decides what happens to the jar. *Not confirmed* |
| The whole crew dies | One outdoors is lost (unless `PutAwayWhenLeaving` puts it away), except at the Company with Company R&D. One inside the ship becomes a figurine, which is kept. The game decides what happens to jars. *Not confirmed* |
| You meet the quota | Nothing changes |
| You're fired, with jars or figurines on the ship | **Those jars, figurines and their pegasi are lost.** Tested with one player, without Company R&D |
| You're fired, with pegasi at the Company | Company R&D's `KeepScrap` setting decides (you keep them by default). *Not confirmed* |
| You quit in orbit, after the game has saved | You keep any in jars on the ship, and any staying at the Company |
| You quit or crash at the Company, with Company R&D 0.5.3 or later | **Everything goes back to the last save in orbit,** including pegasi and jars. See below |
| You quit or crash at the Company, with Company R&D 0.5.2 or earlier | Jars left there can be lost or doubled. *Not confirmed* |
| You quit or crash on another moon, or at the Company without Company R&D | Everything should go back to the last save in orbit. *Not confirmed* |
| You delete the save | All of them are deleted with it |

**We tested quitting and crashing at the Company** with one player, on v81. We used a Company R&D build between 0.5.2 and 0.5.3. One pegasus was in its jar in the ship, and another was outdoors at the Company by its empty jar. We swapped them over, then crashed the game and loaded the save again. Then we did it all again, but quit using the same code as the game's menu. Both times, **each pegasus was back where it was, with the same name and coat, and only one of each**. Both jars came back too.

*Not confirmed* means it depends on the game itself, and hasn't been tried.

## What it remembers
Its **name, coat number, stamina, food, health and number of saddlebags**. Its stamina, food and health don't change while it's in its jar or staying at the Company.
