# Problems and fixes

> **Spoilers:** this page explains how everything works.

## Riding
| What's wrong | What to try |
|---|---|
| There's no "Ride : [E]" prompt | Get closer (about 4.5 m) and look at its body. Nothing else you can use can be in the way, and nobody can be riding it. The ship has to be landed and not leaving. It also needs to have been out for a moment, so your game knows about it. It can't be ridden while it's too hungry, dying or dead. For a wild one, the prompt is "Jump on : [E]", and it doesn't show for 15 seconds after someone comes off |
| "Land first" | You're too high to get off. Hold Crouch to go down |
| It won't take off | It needs more than 10% stamina. Let it rest on the ground |
| It's sinking and won't rise | It's out of stamina or food, or it's dying. It will glide down safely |
| It won't let you ride | It needs at least 2% food. See [Food and the haynet](Food-and-Haynet.md) |
| It won't turn round | There isn't room. Push the other way to back out |
| It's slow | You and its saddlebags are carrying a lot. See [Riding and flying](Riding-and-Flying.md) |
| It turns back by itself | It's at the edge of where it can go, or at the height limit |
| The keys aren't what you expect | Moving, Jump and Crouch use your game's own keys, and getting on and off uses Interact. The control tips at the top right show your own keys the whole time you ride. Looking at a pegasus shows "Ride : [E]" with your Interact key |
| Its wings or tail go into a wall | They don't stop at walls, but the rest of its body does |
| A bag key does nothing | Look straight at the pegasus from close by, or ride it. Another mod may use the same key, so try changing `BagKey` or `UnloadKey` |
| There's no haynet | It only appears once you've bought hay for your ship (type `hay` at the terminal). After being fired, it's gone until you buy hay again |
| It won't go to the haynet | It only goes if it's below 90% food, nobody is riding it, and it's within 30 m. The net also has to be within 40 m of its jar |

## Your jar or pegasus
| What's wrong | What to try |
|---|---|
| You can't open the jar | See the messages on [Pegasus jar](Item-Pegasus-Jar.md) |
| Your new jar is empty | New jars are empty now. [Tame a wild one](Wild-Pegasi.md), or the host can turn on `NewJarsHaveAPegasus` before you buy a jar |
| You can't find your pegasus | Scan. If there's no label, it isn't out. If you left it on a moon, it's gone. See [What you keep and lose](What-You-Keep-and-Lose.md) |
| A jar turned empty, and the log says "is already somewhere else, so this jar is empty" | The same pegasus was already outdoors or in another jar. There can only be one, so this jar was emptied. The pegasus isn't lost |
| A figurine vanished, and the log says "is already somewhere else, so its figurine goes" | The same pegasus was already outdoors, in a jar or another figurine. There can only be one, so this figurine went. The pegasus isn't lost |

## Changing your mods
**Back up your save first.** It's in `%USERPROFILE%\AppData\LocalLow\ZeekerssRBLX\Lethal Company`. If you use Company R&D, copy its `CompanyRnD` folder there too.
- **Adding this mod to a save you already have:** nothing needs setting up. You'll start with no pegasi. *Not confirmed.*
- **Updating it:** everyone should update together. Until version 1.0, an update could change how pegasi are saved.
- **Removing it:** the jars won't load properly without it. Other mods' items in that save might change too. *Not confirmed, so make a backup first.*

## Log messages
These are in `BepInEx/LogOutput.log`.
| Message | What it means |
|---|---|
| "Riders won't look like they're sitting, because some of their leg bones weren't found. These were:" | That player's body model isn't built like the game's own, so they'll look like they're standing on the pegasus. Riding still works. A mod that replaces player models could cause this |
| "Riders' bodies will face where they're looking, because this player's hips can't be turned by themselves" | That player's body model isn't built like the game's own, so their whole body turns to where they're looking. They can look like they're riding backwards. Riding still works. A mod that replaces player models could cause this |
| "Couldn't load the saved pegasi" | The host couldn't read some or all of the saved details. Pegasi in jars may get new names and coats. **Stop playing and restore your backup** |
| "Couldn't save the pegasi" | Changes to your pegasi may not be in the save |
| "Couldn't load whether the haynet is up" or "Couldn't save whether the haynet is up" | The haynet may be missing until hay is bought again. Nothing else is lost |
| "There's nowhere in the ship to unload the saddlebags" | The mod couldn't find a clear place on the ship's floor, so nothing was unloaded. Move some items, or take them out of the bags with the other key. A mod that changes the ship could cause this |
| "Couldn't read a message" | Players' versions may not match |

## Reporting a problem
[Open an issue](https://github.com/9-7-8/LC_PegasusInAJar/issues/new). Say what happened, how to make it happen again, how many players there were and your mod versions, and add your `LogOutput.log`. **Check the log for anything private first**, like your Windows username.

## Warnings about LethalConfig or Coroner
These only appear if one of those mods is installed but has changed in a way this version doesn't expect. The pegasus works the same either way.

- `Couldn't add the settings to LethalConfig: ...`: the settings aren't in LethalConfig's menu. They still work from the settings file.
- `Couldn't set up Coroner's death lines: ...` or `Couldn't tell Coroner how a player died: ...`: the report shows Coroner's usual line instead of a pegasus one.
- `Coroner already has a death line with this name (another copy of this mod?), so its deaths won't get ours: ...`: another mod (or a second copy of this one) already uses that line's name, so those deaths show its line instead.
