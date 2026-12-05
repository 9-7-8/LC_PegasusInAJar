# Food and the haynet

> **Spoilers:** this page explains how everything works.

![A haynet with some hay left in it, hanging from the ship](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/haynet-in-game.jpg)

*Taken in the game (v81) with an extra light. The haynet was made with code for this mod.*

A tame pegasus gets hungry. **At 0% food, nobody can ride it.** You can see its food while you're riding it, or when you scan.

## What changes its food
| What it's doing | Food |
|---|---|
| Being ridden, with no weight | Loses 12% a minute |
| Being ridden, with 200 lb (what its rider is carrying, plus its [saddlebags](Item-Saddlebag.md)) | Loses 24% a minute. More weight uses even more |
| On the ground by itself, not at the Company | Gains 50% over a whole trip. That's about 12 minutes, from landing to midnight |
| Flying by itself, or out of its jar at the Company | Loses 2% a minute |
| In its jar, or staying at the Company while you're away | Nothing changes |
| Wild | Nothing changes |

It grazes all the time it's on the ground by itself, even if its head isn't down. It can't graze at the Company.

## When it's hungry
- Its rider is warned when it's at 25% and 10%.
- **At 0% in the air, it glides down.** You can still steer, but you can't go up. Once it lands, you have to get off.
- You can get back on when it has at least 2%.
- **It can't get stranded:** you can still empty its bags and put it in its jar. Carry it to the ship, then open the jar near the haynet. A [carrot](Item-Carrot.md) helps too.

## The haynet
**It's free, and it's put up the first time you buy hay for your ship.** Until then there's no haynet. After that it stays, and it's saved with the ship. If you're fired, it comes down until you buy hay again. It's on the outside of the ship, on the side without the catwalk, round the corner from the door. It works at the Company too.

1. **Land, then type `hay` or `buy hay` at the terminal.** It costs 50 credits, and goes straight into the net (the first time, the net is put up and filled). The store's list shows it too.
2. **A hungry pegasus goes to it by itself.** It has to be below 90% food, within 30 m, and not being ridden. The net also has to be within its 40 m wandering distance from its jar. **Put its jar down near the net.**
3. **It eats in about 1 second,** and only eats as much as it needs.

- **A full net can feed an empty pegasus completely.** Several can share it, or one can eat some now and more later. You can see how much is left.
- **If there's still some hay, refilling the net costs the same.** It's cheapest to wait until your pegasus is hungry.
- **It won't go** if the place where it would stand is in water or another hazard.
- **Going home comes first.** If it's time to go back to its jar, it does that before eating.
- **Any hay left disappears when the ship leaves.** You can't buy any until you land.

## Messages
| Message | Why you see it |
|---|---|
| "It's getting hungry (25% left)" | You're riding it, and it has 25% left |
| "It's very hungry (10% left)" | You're riding it, and it has 10% left |
| "It's too hungry to be ridden" | It's at 0%, or you tried to get on when it had less than 2% |
