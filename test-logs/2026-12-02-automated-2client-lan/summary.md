# Pegasus in a Jar 0.1.1: automated two-client LAN check, 2026-12-02

**This is an automated check, not human play.** Two copies of Lethal Company ran on one PC, connected over LAN
(127.0.0.1), each driven by the Modpack Builder smoke-test plugin (`tools/smoketest` in LC_ModpackBuilder; test profiles only,
never part of a release). It catches basic multiplayer errors before a real two-player session; it doesn't replace one.

## Setup
- Game: Lethal Company v81 (the game's internal version number: 81), BepInEx 5.4.23.5, LAN mode, no Steam
- Two profile copies (host and client), so each has its own config and log. Mods in the profile:
- 9_7_8-PegasusInAJar 0.1.1
- Evaisa-HookGenPatcher 0.0.5
- Evaisa-LethalLib 1.2.0
- MonoDetour-MonoDetour 0.7.1900
- MonoDetour-MonoDetour_BepInEx_5 0.7.1900
- Plus `ModpackBuilderSmokeTest` (the driver, test profiles only).

## What was checked
- Host: hosts a LAN lobby, waits for the client, lands, moves to the nearest scrap item, picks it up, carries it to the ship, drops it, pulls the lever.
- Client: joins 127.0.0.1:7777, follows along, dies on the moon (spectates), is alive again in orbit, leaves.
- Both record the same facts at the same moments (moon, map seed, players, scrap count and value on the moon, scrap in the ship,
  items, enemies, credits, mod objects where counted) and every error and exception their game logged.

## Result: PASS
- Host: DONE, 1 exceptions, 1 errors
- Client: DONE, 1 exceptions, 1 errors
- Host and client facts that differ: 0

### Host steps
```
13.5 s  OK   reached the main menu (LAN mode)
   13.5 s  OK   Steam is off (LAN mode)
   31.9 s  OK   hosting a LAN lobby on 127.0.0.1, in the ship
   60.2 s  OK   the client joined (players connected: 2)
  107.0 s  OK   landed on 41 Experimentation (interior built: True)
  147.0 s  OK   found a scrap item to collect: Flask
  152.1 s  OK   picked up Flask
  159.1 s  OK   dropped Flask in the ship (in ship: True)
  219.0 s  OK   pulled the lever: ship took off, back in orbit
  234.0 s  OK   both players alive in orbit (host's view)
  236.0 s  OK   the client left
```

### Client steps
```
15.1 s  OK   reached the main menu (LAN mode)
   15.1 s  OK   Steam is off (LAN mode)
   33.4 s  OK   joined the host at 127.0.0.1:7777 (attempts: 1)
   33.4 s  OK   in the ship as player #1
   82.8 s  OK   saw the ship land on 41 Experimentation
  140.8 s  OK   client died on the moon
  145.9 s  OK   host still alive while the client spectates
  194.3 s  OK   ship took off, back in orbit
  209.3 s  OK   client alive again in orbit
```

### Host vs client
```
info      before_leaving.credits: host 60 | client 60
info      before_leaving.enemies: host 0 | client 0
SAME      before_leaving.item_names: host Apparatus x1, Big bolt x1, Body x1, clipboard x1, Flask x1, Key x4, Large axle x3, Metal sheet x1, Steering wheel x1, Sticky note x1, V-type engine x2 | client Apparatus x1, Big bolt x1, Body x1, clipboard x1, Flask x1, Key x4, Large axle x3, Metal sheet x1, Steering wheel x1, Sticky note x1, V-type engine x2
SAME      before_leaving.items_total: host 17 | client 17
SAME      before_leaving.moon: host 41 Experimentation | client 41 Experimentation
SAME      before_leaving.objects[Pegasus]: host 1 | client 1
SAME      before_leaving.players: host 2 | client 2
SAME      before_leaving.scrap_in_ship: host 1 | client 1
SAME      before_leaving.scrap_on_moon: host 10 | client 10
SAME      before_leaving.scrap_on_moon_value: host 395 | client 395
SAME      before_leaving.seed: host 12225669 | client 12225669
info      client_dead.spectating: host - | client host
info      collect.held_by_host: host True | client -
info      collect.in_ship: host True | client -
info      collect.item: host Flask | client -
info      collect.scrap_in_ship_seen_by_client: host - | client Flask
info      collect.value: host 29 | client -
info      game_version: host 81 | client 81
info      landed.credits: host 60 | client 60
info      landed.enemies: host 0 | client 0
SAME      landed.item_names: host Apparatus x1, Big bolt x1, clipboard x1, Flask x1, Key x4, Large axle x3, Metal sheet x1, Steering wheel x1, Sticky note x1, V-type engine x2 | client Apparatus x1, Big bolt x1, clipboard x1, Flask x1, Key x4, Large axle x3, Metal sheet x1, Steering wheel x1, Sticky note x1, V-type engine x2
SAME      landed.items_total: host 16 | client 16
SAME      landed.moon: host 41 Experimentation | client 41 Experimentation
SAME      landed.objects[Pegasus]: host 1 | client 1
SAME      landed.players: host 2 | client 2
SAME      landed.scrap_in_ship: host 0 | client 0
SAME      landed.scrap_on_moon: host 10 | client 10
SAME      landed.scrap_on_moon_value: host 419 | client 419
SAME      landed.seed: host 12225669 | client 12225669
info      orbit_end.credits: host 60 | client 60
info      orbit_end.enemies: host 0 | client 0
SAME      orbit_end.item_names: host clipboard x1, Flask x1, Sticky note x1 | client clipboard x1, Flask x1, Sticky note x1
SAME      orbit_end.items_total: host 3 | client 3
SAME      orbit_end.moon: host 41 Experimentation | client 41 Experimentation
SAME      orbit_end.objects[Pegasus]: host 1 | client 1
SAME      orbit_end.players: host 2 | client 2
SAME      orbit_end.scrap_in_ship: host 1 | client 1
SAME      orbit_end.scrap_on_moon: host 0 | client 0
SAME      orbit_end.scrap_on_moon_value: host 0 | client 0
SAME      orbit_end.seed: host 12225669 | client 12225669
info      orbit_start.credits: host 60 | client 60
info      orbit_start.enemies: host 0 | client 0
SAME      orbit_start.item_names: host clipboard x1, Sticky note x1 | client clipboard x1, Sticky note x1
SAME      orbit_start.items_total: host 2 | client 2
SAME      orbit_start.moon: host 41 Experimentation | client 41 Experimentation
SAME      orbit_start.objects[Pegasus]: host 1 | client 1
SAME      orbit_start.players: host 2 | client 2
SAME      orbit_start.scrap_in_ship: host 0 | client 0
SAME      orbit_start.scrap_on_moon: host 0 | client 0
SAME      orbit_start.scrap_on_moon_value: host 0 | client 0
SAME      orbit_start.seed: host 12001316 | client 12001316
```

## Exceptions and errors
Host:
- 1x Exception (first during 'main menu'): `NullReferenceException: Object reference not set to an instance of an object`
- 1x Error (first during 'ship leaving'): `[Netcode-Server Sender=1] [Invalid Destroy][RagdollGrabbableObject(Clone)][NetworkObjectId:95] Destroy a spawned NetworkObject on a non-host client is not valid. Call Destroy or Despawn on the server/`

Client:
- 1x Exception (first during 'main menu'): `NullReferenceException: Object reference not set to an instance of an object`
- 1x Error (first during 'ship leaving'): `[Netcode] [Invalid Destroy][RagdollGrabbableObject(Clone)][NetworkObjectId:95] Destroy a spawned NetworkObject on a non-host client is not valid. Call Destroy or Despawn on the server/host instead.`
## Notes
- The two errors above showed up in every session on 2026-12-02, including the Collider Fix one, where the profile had only BepInEx and Collider Fix. So they're most likely the game's own, not this mod's:
  - `IngamePlayerSettings.waitToLoadSettings` NullReferenceException at the main menu (the game starting in LAN mode without Steam).
  - `[Invalid Destroy] RagdollGrabbableObject`: the client's dead body was left on the moon, and the ship's take-off cleans it up on the client too.

## Files
- `host-LogOutput.log`, `client-LogOutput.log`: BepInEx logs. `host-mb-smoke.txt`, `client-mb-smoke.txt`: the driver's steps, facts and errors.
- Logs are scrubbed: the user folder is `%USERPROFILE%`, players are "Host" and "Client".

