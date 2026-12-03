# Our six mods together: automated two-client LAN check, 2026-12-03

**This is an automated check, not human play.** Two copies of Lethal Company ran on one PC, connected over LAN
(127.0.0.1), each driven by the Modpack Builder smoke-test plugin (`tools/smoketest` in LC_ModpackBuilder; test profiles only,
never part of a release). It catches basic multiplayer errors before a real two-player session; it doesn't replace one.

## Setup
- Game: Lethal Company v81 (the game's internal version number: 10031), BepInEx 5.4.23.5, LAN mode, no Steam
- Two profile copies (host and client), so each has its own config and log. Mods in the profile:
- 9_7_8-ColliderFix 0.1.2
- 9_7_8-CompanyRnD 0.5.5
- 9_7_8-CrewExpendable 0.1.3
- 9_7_8-LazyMoons 0.1.0
- 9_7_8-PegasusInAJar 0.1.2
- 9_7_8-SuitTailor 0.2.1
- Evaisa-FixPluginTypesSerialization 1.1.4
- Evaisa-HookGenPatcher 0.0.5
- Evaisa-LethalLib 1.2.0
- IAmBatby-LethalLevelLoader 1.7.13
- MonoDetour-MonoDetour 0.7.1900
- MonoDetour-MonoDetour_BepInEx_5 0.7.1900
- notnotnotswipez-MoreCompany 1.14.0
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
13.2 s  OK   reached the main menu (LAN mode)
   13.2 s  OK   Steam is off (LAN mode)
   32.7 s  OK   hosting a LAN lobby on 127.0.0.1, in the ship
   59.8 s  OK   the client joined (players connected: 2)
  105.1 s  OK   landed on 41 Experimentation (interior built: True)
  145.1 s  OK   found a scrap item to collect: Big bolt
  150.2 s  OK   picked up Big bolt
  157.2 s  OK   dropped Big bolt in the ship (in ship: True)
  217.0 s  OK   pulled the lever: ship took off, back in orbit
  232.0 s  OK   both players alive in orbit (host's view)
  234.0 s  OK   the client left
```

### Client steps
```
13.6 s  OK   reached the main menu (LAN mode)
   13.6 s  OK   Steam is off (LAN mode)
   33.8 s  OK   joined the host at 127.0.0.1:7777 (attempts: 1)
   33.8 s  OK   in the ship as player #1
   80.3 s  OK   saw the ship land on 41 Experimentation
  138.4 s  OK   client died on the moon
  143.4 s  OK   host still alive while the client spectates
  191.8 s  OK   ship took off, back in orbit
  206.8 s  OK   client alive again in orbit
```

### Host vs client
```
info      before_leaving.credits: host 60 | client 60
info      before_leaving.enemies: host 3 | client 3
SAME      before_leaving.item_names: host Apparatus x1, Big bolt x3, Body x6, Bottles x1, Broken robot x1, Broken teleporter core x1, clipboard x1, Egg beater x1, Flask x1, Homemade flashbang x1, Key x4, Large axle x1, Letter x2, Lockpicker x1, Shovel x1, Steering wheel x1, Sticky note x1, Walkie-talkie x1 | client Apparatus x1, Big bolt x3, Body x6, Bottles x1, Broken robot x1, Broken teleporter core x1, clipboard x1, Egg beater x1, Flask x1, Homemade flashbang x1, Key x4, Large axle x1, Letter x2, Lockpicker x1, Shovel x1, Steering wheel x1, Sticky note x1, Walkie-talkie x1
SAME      before_leaving.items_total: host 29 | client 29
SAME      before_leaving.moon: host 41 Experimentation | client 41 Experimentation
SAME      before_leaving.players: host 2 | client 2
SAME      before_leaving.scrap_in_ship: host 1 | client 1
SAME      before_leaving.scrap_on_moon: host 17 | client 17
SAME      before_leaving.scrap_on_moon_value: host 551 | client 551
SAME      before_leaving.seed: host 20582782 | client 20582782
info      client_dead.spectating: host - | client host
info      collect.held_by_host: host True | client -
info      collect.in_ship: host True | client -
info      collect.item: host Big bolt | client -
info      collect.scrap_in_ship_seen_by_client: host - | client Big bolt
info      collect.value: host 23 | client -
info      game_version: host 10031 | client 10031
info      landed.credits: host 60 | client 60
info      landed.enemies: host 2 | client 2
SAME      landed.item_names: host Apparatus x1, Big bolt x3, Body x5, Bottles x1, Broken robot x1, Broken teleporter core x1, clipboard x1, Egg beater x1, Flask x1, Homemade flashbang x1, Key x4, Large axle x1, Letter x2, Lockpicker x1, Shovel x1, Steering wheel x1, Sticky note x1, Walkie-talkie x1 | client Apparatus x1, Big bolt x3, Body x5, Bottles x1, Broken robot x1, Broken teleporter core x1, clipboard x1, Egg beater x1, Flask x1, Homemade flashbang x1, Key x4, Large axle x1, Letter x2, Lockpicker x1, Shovel x1, Steering wheel x1, Sticky note x1, Walkie-talkie x1
SAME      landed.items_total: host 28 | client 28
SAME      landed.moon: host 41 Experimentation | client 41 Experimentation
SAME      landed.players: host 2 | client 2
SAME      landed.scrap_in_ship: host 0 | client 0
SAME      landed.scrap_on_moon: host 17 | client 17
SAME      landed.scrap_on_moon_value: host 569 | client 569
SAME      landed.seed: host 20582782 | client 20582782
info      orbit.unspawned_nested_network_objects: host  | client -
info      orbit_end.credits: host 60 | client 60
info      orbit_end.enemies: host 0 | client 0
SAME      orbit_end.item_names: host Big bolt x1, clipboard x1, Sticky note x1 | client Big bolt x1, clipboard x1, Sticky note x1
SAME      orbit_end.items_total: host 3 | client 3
SAME      orbit_end.moon: host 41 Experimentation | client 41 Experimentation
SAME      orbit_end.players: host 2 | client 2
SAME      orbit_end.scrap_in_ship: host 1 | client 1
SAME      orbit_end.scrap_on_moon: host 0 | client 0
SAME      orbit_end.scrap_on_moon_value: host 0 | client 0
SAME      orbit_end.seed: host 20582782 | client 20582782
info      orbit_start.credits: host 60 | client 60
info      orbit_start.enemies: host 0 | client 0
SAME      orbit_start.item_names: host clipboard x1, Sticky note x1 | client clipboard x1, Sticky note x1
SAME      orbit_start.items_total: host 2 | client 2
SAME      orbit_start.moon: host 41 Experimentation | client 41 Experimentation
SAME      orbit_start.players: host 2 | client 2
SAME      orbit_start.scrap_in_ship: host 0 | client 0
SAME      orbit_start.scrap_on_moon: host 0 | client 0
SAME      orbit_start.scrap_on_moon_value: host 0 | client 0
SAME      orbit_start.seed: host 17704941 | client 17704941
```

## Exceptions and errors
Host:
- 1x Exception (first during 'main menu'): `NullReferenceException: Object reference not set to an instance of an object`
- 1x Error (first during 'ship leaving'): `[Netcode-Server Sender=1] [Invalid Destroy][RagdollGrabbableObject(Clone)][NetworkObjectId:226] Destroy a spawned NetworkObject on a non-host client is not valid. Call Destroy or Despawn on the server`

Client:
- 1x Exception (first during 'main menu'): `NullReferenceException: Object reference not set to an instance of an object`
- 1x Error (first during 'ship leaving'): `[Netcode] [Invalid Destroy][RagdollGrabbableObject(Clone)][NetworkObjectId:226] Destroy a spawned NetworkObject on a non-host client is not valid. Call Destroy or Despawn on the server/host instead.`
## Notes
- **Combined run, 2026-12-03:** all six of our own mods together (Company R&D 0.5.5, Crew Expendable 0.1.3, Pegasus in a Jar 0.1.2, Collider Fix 0.1.2, Suit Tailor 0.2.1, LazyMoons 0.1.0) plus their dependencies. No harmonizers, no forks. All six loaded on both sides (LazyMoons as a preloader patcher). Crew Expendable picked up Suit Tailor's suits.
- The NullReferenceException at the main menu and the `[Invalid Destroy] RagdollGrabbableObject` error are the game's own (they're in the vanilla baseline run of 2026-12-02).
- 5x `[MoreCompany] Failed to find transform of type: HAT/CHEST/...` per side: MoreCompany cosmetics on Crew Expendable's dead-crew bodies. Crew Expendable's own single-mod run on 2026-12-02 logged the same 6; it's not new with the other mods.
- Automated, not human play. Her real two-player test is still to do.

## Files
- `host-LogOutput.log`, `client-LogOutput.log`: BepInEx logs. `host-mb-smoke.txt`, `client-mb-smoke.txt`: the driver's steps, facts and errors.
- Logs are scrubbed: the user folder is `%USERPROFILE%`, players are "Host" and "Client".

