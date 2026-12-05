# Wild pegasi

> **Spoilers:** this page explains how everything works.

**You might see a wild pegasus outdoors.** Tame it, and it's yours.

## Where they are
There's **never more than one a day**, and never any at the Company. They can turn up on any other moon that has outdoor monster points, including modded ones. **Riskier moons are more likely to have one:**

| Risk level | Chance each day |
|---|---|
| D | 3% |
| C | 4.7% |
| B | 6.4% |
| A | 8.1% |
| S | 9.9% |
| S+ | 11.6% |
| S++ | 13.3% |
| S+++ | 15% |
| Anything else | 9% |

The host can change these, and choose the chance for each moon with `MoonChances`. See [Settings](Settings.md).

It starts at one of the moon's outdoor monster points with enough room, away from [hazards](Wandering-and-Scanning.md), and at least 50 m from the ship if there is one. It wanders like a tame one, and goes back to where it started. **Scanning doesn't show wild ones,** so you have to spot it yourself. They don't get hungry, and hits on their riders don't hurt them. If you don't tame it, it's gone when the ship leaves.

## Taming one
**The safe way:** use a [carrot](Item-Carrot.md) close to it. It always works.

**The risky way:** look at it from close by and press E ("Jump on : [E]").
1. **It bucks for about 2.5 seconds.** It has already been decided whether it will be tamed, but you can't tell yet.
2. **If it's tamed,** you hear a snort about a second later, and you're riding it.
3. **If it isn't,** it climbs 18 to 34 m, bucks again for about a second, and **throws you off. The landing always hurts, and 10% of throws kill you.**

The host decides when you jump on whether this throw would kill (the setting `ThrowDeathChance`, 10% by default), so it's the same for everyone. You can't tell which until you land.

| The throw | What happens when you land |
|---|---|
| One of the 10% | You die, from any height |
| Any other | You lose what the game's fall damage would take, at least 30 and at most 80 health, but **never enough to kill you** |

The game's own fall damage for flat ground: about 19 m takes 30 health, about 21 m takes 50, and about 27 m or more takes 80 here. These are worked out from the game's code and one measured fall. Momentum usually carries it 1 or 2 m higher than it meant to go, and you fall further if the ground below is lower.

- **The first try has a 25% chance.** Each time it throws someone off, the next chance goes up by 15%: 40%, 55%, 70%, 85%, then 100%. It counts everyone's tries.
- **You can jump off early:** press E while it's less than about 5 m up. You come off where you are, so there's a small drop. **That doesn't count as a try**, so the chance doesn't go up.
- **After anyone comes off, it needs 15 seconds** before anyone can get on again.
- **If it doesn't get tamed, it flies straight back to where the ride began,** lands there, and stays around that spot. So after being thrown off, look for it where you jumped on.

Once it's tame, it has a [name](Creature-Pegasus.md). **You need an empty [jar](Item-Pegasus-Jar.md) to take it home**, so bring one with you.

## Messages
| Message | Why you see it |
|---|---|
| "Hold on!" | You've just jumped on a wild one. The control tips at the top right say "Jump off while it's low : [E]" |
| "It's too high to jump off now" | It's more than about 5 m up |
| "Give it a moment to calm down" | Someone has just come off it |
| "You need to tame it first" | You tried to put a wild one in a jar, or give it a saddlebag |
