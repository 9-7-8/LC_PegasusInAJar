# Riding and flying

> **Spoilers:** this page explains how everything works.

![A player sitting on a pegasus](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/riding-in-game.jpg)

*Taken in the game (v81) by an automatic test, with an extra light. The horse is from [Pegasus](https://sketchfab.com/3d-models/pegasus-2e52fb6f83d145d09e8e32d57d24b404) by Erina eka syaharani, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), changed for this mod. See [CREDITS.md](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/CREDITS.md) for the changes.*

![A pegasus flying, with one wing raised](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/flying.jpg)

*Rendered in Blender, not taken in the game. The horse is from [Pegasus](https://sketchfab.com/3d-models/pegasus-2e52fb6f83d145d09e8e32d57d24b404) by Erina eka syaharani, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), changed for this mod.*

## Controls
| Key | What it does |
|---|---|
| E | Get on. Near the ground, get off |
| Your movement keys | Go that way, from where you're looking |
| Jump (hold) | Take off, then rise |
| Crouch (hold) | Sink, and land |
| B and U | Use its [saddlebags](Item-Saddlebag.md) |

**The whole time you ride, the game's own control tips (top right of the screen) show the keys:** "Take off / rise : [Space]", "Sink / land : [Control]" and "Get off : [E]", then the [saddlebag](Item-Saddlebag.md) keys when they'd do something. Whatever you're holding keeps its tips under those, as far as there's room, and gets them all back when you get off.

Jump, Crouch, moving and getting on and off use your game's own keys (Interact for getting on and off), and the tips and prompts show the keys you've set, or your controller's buttons. The ones above are the game's defaults. You can get off within about 3 m of the ground. It puts you beside the pegasus, on ground that's gentle enough to stand on if there is any. If it's all steep there, you get the gentlest side, so you might slide. If there's no space beside it, you get off where it's standing. Your crewmates can ride your pegasus too, one at a time.

**How you look to others:** you sit facing the same way as the pegasus, with a leg on each side. Your chest and head turn towards where you're looking. Your head turns up to 75 degrees, and your chest turns a bit less. Your own view can still go all the way round.

## Speed and weight
It goes as fast as **a running player who isn't carrying anything**, on the ground and in the air. Everything the rider carries, and everything in its [saddlebags](Item-Saddlebag.md), slows it, but only a quarter as much as it would slow the player:

speed = running speed / (1 + 0.25 x pounds / 105)

| Weight | Pegasus | Player, from weight alone |
|---|---|---|
| 0 lb | 100% | 100% |
| 105 lb | 80% | 50% |
| 200 lb | 68% | 34% |
| 300 lb | 58% | 26% |

It rises and sinks at 60% of that speed.

## Momentum
- **Starting:** about 1.5 seconds to full speed with nothing carried.
- **Stopping:** from full speed, about 1.5 seconds on the ground, or 3.5 seconds in the air. Let go of the keys in the air and it drifts to a stop, then hovers. Slower starts mean quicker stops.
- **Turning:** it turns up to 120 degrees a second on the ground, and 75 in the air. It keeps moving the old way at first, so it swings wide. To turn right round, it slows down.
- **Tight spaces:** its head and body don't go into walls. If there isn't room to turn, push the other way and it will back out slowly.
- **Edges:** if it walks off one, it starts flying.

## Stamina
- A full bar lasts 90 seconds in the air, **including hovering**. Running on the ground doesn't use any.
- It takes 30 seconds on the ground to refill an empty bar.
- It needs more than 10% to take off.
- **When it runs out, it glides down** at about 4 m a second. You can still steer, and it never drops you. (A [wild one](Wild-Pegasi.md) can.)
- The bar also shows its food, its health and how many bags are full. **At 0% food, it glides down the same way, and you have to get off.** See [Food and the haynet](Food-and-Haynet.md).

## Safety and limits
- Riding doesn't count as falling, so landing doesn't hurt.
- **The game doesn't treat you as seated,** so it doesn't protect you from monsters, and you can still use items. Hits on you hurt the pegasus too: see [Health and danger](Health-and-Danger.md). If something grabs you, you come off.
- You also come off if you die, go inside the facility, get teleported, or your pegasus dies or runs out of food (it lands first).
- **How far it can go:** 35 m past the moon's outermost outdoor monster points (or the ship, if that's further), and 60 m above the highest of them. Past that, it gets pushed back. On a moon without those points, it's about 235 m from the ship in each direction, and about 260 m up.
