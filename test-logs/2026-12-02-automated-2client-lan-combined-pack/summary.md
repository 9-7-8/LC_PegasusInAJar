# Combined pack: all our mods and forks: automated two-client LAN check, 2026-12-02

**This is an automated check, not human play.** Two copies of Lethal Company ran on one PC, connected over LAN
(127.0.0.1), each driven by the Modpack Builder smoke-test plugin (`tools/smoketest` in LC_ModpackBuilder; test profiles only,
never part of a release). It catches basic multiplayer errors before a real two-player session; it doesn't replace one.

## Setup
- Game: Lethal Company v81 (the game's internal version number: 10031), BepInEx 5.4.23.5, LAN mode, no Steam
- Two profile copies (host and client), so each has its own config and log. Mods in the profile:
- 9_7_8-ColliderFix 0.1.1
- 9_7_8-CompanyRnD 0.5.4
- 9_7_8-CrewExpendable 0.1.2
- 9_7_8-CustomSounds_v81_Fork 81.1.0
- 9_7_8-Diversity_v81_Patch 81.1.0
- 9_7_8-Firing_And_Team_Wipe_Patcher 0.1.1
- 9_7_8-Kill_Enemies_Harmonizer 0.1.0
- 9_7_8-LCSoundTool_v81_Fork 81.1.0
- 9_7_8-LazyMoons 0.1.0
- 9_7_8-LethalExpansionCore_v81_Fork 81.0.0
- 9_7_8-LethalExpansion_v81_Fork 81.0.0
- 9_7_8-PegasusInAJar 0.1.1
- 9_7_8-SuitTailor 0.2.1
- 9_7_8-loaforcsSoundAPI_LethalCompany_v81_Fork 81.1.0
- AinaVT-LethalConfig 1.4.6
- ButteryStancakes-EnemySoundFixes 1.5.10
- Crazybloglog-Horrifying_Bracken 2.0.0
- Evaisa-FixPluginTypesSerialization 1.1.4
- Evaisa-HookGenPatcher 0.0.5
- Evaisa-LethalLib 1.2.0
- Hardy-LCMaxSoundsFix 1.2.0
- HoffmanTV-angry_british_bug 1.6.0
- IAmBatby-LethalLevelLoader 1.7.13
- IntegrityChaos-Diversity 3.1.0
- IntegrityChaos-GraphicsAPI 1.0.0
- IntegrityChaos-LCCutscene 2.0.1
- LethalResonance-LETHALRESONANCE 4.7.8
- MonoDetour-MonoDetour 0.7.1900
- MonoDetour-MonoDetour_BepInEx_5 0.7.1900
- MoonriseProject-Springfield 1.0.2
- Rune580-LethalCompany_InputUtils 0.7.14
- ViViKo-AllTheScrap 1.0.1
- WhiteSpike-Interactive_Terminal_API 1.3.3
- goblinfiend-PlushiesPlus 3.6.0
- loaforc-loaforcsSoundAPI 2.0.13
- notnotnotswipez-MoreCompany 1.14.0
- Plus `ModpackBuilderSmokeTest` (the driver, test profiles only).

## What was checked
- Host: hosts a LAN lobby, waits for the client, lands, moves to the nearest scrap item, picks it up, carries it to the ship, drops it, pulls the lever.
- Client: joins 127.0.0.1:7777, follows along, dies on the moon (spectates), is alive again in orbit, leaves.
- Both record the same facts at the same moments (moon, map seed, players, scrap count and value on the moon, scrap in the ship,
  items, enemies, credits, mod objects where counted) and every error and exception their game logged.

## Result: PROBLEMS (see below)
- Host: INCOMPLETE (no client), 140158 exceptions, 0 errors
- Client: RUNNING, 
- Host and client facts that differ: 0

### Host steps
```
16.1 s  OK   reached the main menu (LAN mode)
   16.1 s  OK   Steam is off (LAN mode)
   39.8 s  OK   hosting a LAN lobby on 127.0.0.1, in the ship
  463.8 s  FAIL the client joined (players connected: 1)
```

### Client steps
```

```

### Host vs client
```
info      game_version: host 10031 | client -
```

## Exceptions and errors
Host:
- 423x Exception (first during 'waiting for the client'): `ArgumentException: An item with the same key has already been added. Key: 1`
- 1x Exception (first during 'main menu'): `NullReferenceException: Object reference not set to an instance of an object`
- 1x Exception (first during 'waiting for the client'): `InvalidOperationException: Nullable object must have a value.`

Client:
- none
## Notes
- **This was the combined pack**: all our mods and forks together (Pack Launcher's "all our mods" profile, 37 packages including popular mods that use each fork), not this mod alone. The same files are in each of our repos.
- **Result: the client could not join.** The host threw `InvalidOperationException: Nullable object must have a value` (Netcode, `HostCheckForGlobalObjectIdHashOverride`) at every join attempt and refused the client.
- **The cause is the Diversity v81 Patch**, not this mod. Its released 81.1.0 doesn't handle Diversity's never-spawned ship posters. Diversity alone shows the same failure, and every other mod's own session let the client join. The fix is in LC_ModForks/Diversity (source, not released yet).
- The combined pack hasn't been run again with the fix yet.
- The host log was too big for GitHub, so repeated identical entries were cut after 5 copies (counts at the end of the file). The client log stops where its game was closed.

## Files
- `host-LogOutput.log`, `client-LogOutput.log`: BepInEx logs. `host-mb-smoke.txt`, `client-mb-smoke.txt`: the driver's steps, facts and errors.
- Logs are scrubbed: the user folder is `%USERPROFILE%`, players are "Host" and "Client".
- Too big for GitHub, so repeated identical entries were cut after 5 copies (counts at the end of the file): host-LogOutput.log: 159606 KB -> 188 KB, 140298 entries dropped
