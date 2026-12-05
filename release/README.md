# Pegasus in a Jar

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-4a7fb5?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-4a7fb5?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
[![needs: LethalLib](https://img.shields.io/badge/needs-LethalLib-4a7fb5?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/Evaisa/LethalLib/)
![who needs it: everyone](https://img.shields.io/badge/who%20needs%20it-everyone-4a7fb5?style=flat-square&labelColor=1d1f24)
[![code licence: GPL-3.0](https://img.shields.io/badge/code%20licence-GPL--3.0-4a7fb5?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_PegasusInAJar/blob/HEAD/LICENSE)

**Tame a wild pegasus, keep it in a jar, and fly your scrap back to the ship.**

Walking loot from the main entrance back to the ship, one trip after another, is the slowest and most tedious part of Lethal Company. Pegasus in a Jar turns it into a side quest: find a wild pegasus on the moon, win it over with a carrot (or jump on and hope it doesn't throw you off a cliff), then ride it across the map, soar over the terrain and carry a whole haul home in its saddlebags. Made for Lethal Company v81.

![A player gliding on a pegasus with its wings spread, high above Experimentation](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/gliding-in-game.jpg)

*All the screenshots on this page were taken in the game by automatic tests, and all except this one used an extra light. The credits are at the bottom.*

## Why install it

- **Faster scrap runs.** It moves as fast as a running player, on the ground or in the air, and heavy loads slow it only a quarter as much as they'd slow you.
- **Carry more than four items.** Up to 8 saddlebags, one item each, two-handed scrap included. One key unloads the lot into the ship.
- **Fly over the awkward parts of a moon.** Cliffs, long detours and ship landings far from the main entrance matter less when you can take off and glide.
- **A new reason to visit dangerous moons.** Wild pegasi are likelier on riskier moons, so taming one is a reward for going somewhere scary.
- **A slightly silly side quest for the whole crew.** A failed taming flings the rider high into the air. The landing always hurts, and one throw in ten is deadly. Great for everyone watching.
- **Ride it straight into the ship and take off.** Inside the ship it stays put, and when you leave it shrinks into a little figurine of itself. It's back to its old self as soon as you land. No jar juggling at the end of the day.
- **Something to look after.** It gets hungry, it can be hurt, and if you leave it behind it's gone for good, so it becomes a small, satisfying chore instead of a free win.

## Problems this solves

If any of these sound like your runs, this mod is for you:

- "Carrying scrap back to the ship takes forever" or "the ship is so far from the main entrance"
- "My inventory is full" and "I can only carry four items"
- "Two-handed scrap takes up my hands and slows me down"
- "Heavy scrap makes me too slow to outrun monsters"
- "I forgot my pet on the moon" or "my mount wandered off before we left"
- Looking for a **Lethal Company mount mod**, a **rideable horse**, a **flying mount**, a **pet you can ride**, or a **scrap transport mod** that fits the game's feel

## How it works

1. **Buy a Pegasus jar** (120 credits) and a **carrot** (30 credits) at the terminal. New jars are empty.
2. **Find a wild pegasus.** Any outdoor moon might have one, and riskier moons are likelier to. **Feed it the carrot** to tame it. Or jump on and hope: it might climb up and throw you off. **The landing always hurts, and 10% of throws kill you** (the host can change the chance).
3. **Ride it outdoors (E).** It walks and flies with momentum like a real horse. Hold Jump to rise, and Crouch to sink. Flying uses stamina. When that runs out, it glides down safely.
4. **Give it saddlebags** (60 credits each, up to 8). Each one holds an item of any size, except bodies. Press **B** to put an item in or take one out, and **U** by the ship to unload everything.
5. **Keep it fed.** Riding makes it hungry, and heavy loads make it hungrier. It slowly grazes when nobody is riding it. For a quick meal, land and type `hay` at the terminal (50 credits) to fill the haynet on the outside of the ship.
6. **Bring it home before you leave.** The easy way: **ride it into the ship.** In there it stops wandering, and when the ship takes off it becomes a little figurine until you land again. Or put it in its jar. Pegasi still outdoors go into any empty jar on the ship by themselves. **If you leave it outdoors with no jar, it's gone for good.**

## Screenshots

**Riding one:**

![A player sitting on a pegasus](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/riding-in-game.jpg)

**All 8 saddlebags, loaded up:**

![A player on a pegasus wearing eight saddlebags](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/saddlebags-in-game.jpg)

**The haynet on the outside of the ship, half eaten:**

![A net with some hay left in it, hanging from a bracket on the ship](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/haynet-in-game.jpg)

**A pegasus in its jar** (taken before coats were added):

![A tiny white pegasus flying inside a glass jar with a green lid](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/jar-in-game.jpg)

**A carrot,** for taming wild ones:

![A carrot standing on its tip](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/carrot-in-game.jpg)

## Every pegasus is one of a kind

<details>
<summary>Spoiler: every coat in one picture (part of the fun is finding them yourself)</summary>

![Twelve pegasi with different coats](https://raw.githubusercontent.com/9-7-8/LC_PegasusInAJar/main/docs/wiki-images/coats.jpg)

*Rendered in Blender, not taken in the game. The wings are shrunk, so you can see the coats.*

</details>

- **Its own name and coat:** bay, dapple grey, spotted, pinto, magical and many more. The coats are painted with code adapted from [Procedural Horse Coats](https://github.com/9-7-8/Procedural-Horse-Coats).
- **Easy to find again.** It wanders up to 40 m from its jar and goes back to it every 1 to 3 minutes. By itself, it stays out of water and quicksand, away from deadly places, and off the edge of the map. Scanning shows where your tame ones are, anywhere on the map.
- **Real danger.** Monsters go after the rider, not the pegasus, but hits on the rider hurt it too. It can die for good, but it lands you safely first, and everything it was carrying drops there.
- **Watch the weather:** in a storm, lightning can strike it if you or its bags have metal scrap.

## Settings and other mods

- **Nearly everything has a setting:** speed, flying time, prices, hunger, how often wild ones appear on each moon, and your own bag keys. If you'd rather start with a pegasus, turn on `NewJarsHaveAPegasus` before you buy a jar.
- **[LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/):** every setting is in its in-game menu, with sliders and dropdowns.
- **[Coroner](https://thunderstore.io/c/lethal-company/p/EliteMasterEric/Coroner/):** deaths a pegasus causes (thrown off while taming, falling off, lightning) get their own lines on the performance report.
- **[Company R&D](https://thunderstore.io/c/lethal-company/p/9_7_8/CompanyRnD/):** a pegasus you leave at the Company is still there when you come back.

## Good to know

- **Everyone needs the mod, and the same version.** Settings aren't shared between players, so it's best if they match.
- **It hasn't been played with other people yet** (see Testing below). Pegasi belong to the whole crew, and the [wiki](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/wiki/Playing-Together.md) explains how it's meant to work with friends.
- **Its wings and tail can go through walls.** The rest of its body can't, unless it's stuck on the way home with no rider, or its jar is right next to a wall.
- **Stuck? [The wiki](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/wiki/Home.md) explains everything (spoilers!),** including [problems and fixes](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/wiki/Problems-and-Fixes.md).

**If something breaks,** please [report it on GitHub](https://github.com/9-7-8/LC_PegasusInAJar/issues) and include your `LogOutput.log`. Check it for anything private first.

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_PegasusInAJar/issues/new) and leave us a comment with the link, so we can watch it.

## Credits and licence

The code is GPL-3.0, and it's [on GitHub](https://github.com/9-7-8/LC_PegasusInAJar). The models have their own licences:

- [Pegasus](https://sketchfab.com/3d-models/pegasus-2e52fb6f83d145d09e8e32d57d24b404) by Erina eka syaharani, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), changed
- [Transparent Glass Jar with Green Lid](https://sketchfab.com/3d-models/transparent-glass-jar-with-green-lid-3d-model-0f55d1afad3c4e6bb4537587de2110d9) by Cygnos, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), changed
- [Bag](https://poly.pizza/m/Wq1JPPqHZS) by Quaternius, CC0, changed
- Coat colours adapted from [Procedural Horse Coats](https://github.com/9-7-8/Procedural-Horse-Coats) by 9-7-8, used with permission

CREDITS.md, inside the download, says what was changed. This is an unofficial fan mod, not connected to the game's developer.

## Testing

**Nobody has played it by hand yet, and nobody has played it with other people.** So far it has been through our own automated checks in the game, on Lethal Company v81, with one player (the host): the jar, riding and flying, the saddlebags, food and hay, wild pegasi, hazards, lightning, saving after a crash or quitting, and Company R&D. 0.1.3 fixes an error Coroner logged on every pegasus death; we checked it with a real fall from a pegasus, with Coroner installed: the right line on the report, and no error.

On 2026-12-02 we also ran an automated two-client check over LAN (two copies of the game on one PC, driven by a test program, not people): the second player joined, died and came back in orbit, and both games saw the same pegasus. That catches basic multiplayer errors, but it isn't a multiplayer test. The logs are [on GitHub](https://github.com/9-7-8/LC_PegasusInAJar/tree/main/test-logs).

Not tested yet: how riding feels and sounds, monsters attacking riders, most other moons and modded moons, mods that replace player models, and big modpacks. Details are in [TESTING.md](https://github.com/9-7-8/LC_PegasusInAJar/blob/main/TESTING.md).

<details><summary>Every test run (37)</summary>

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

</details>
