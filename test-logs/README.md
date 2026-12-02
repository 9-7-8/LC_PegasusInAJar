# Test logs: Pegasus in a Jar

**How to test:** [HOW-TO-TEST.html](https://9-7-8.github.io/LC_PegasusInAJar/test-logs/HOW-TO-TEST.html).

Logs from test sessions, one folder per session: `<date>-human-2player/` for people playing,
`<date>-automated-2client-lan/` for our automated runs. Names, Steam IDs and IP addresses are removed before they're published.

## Automated two-client LAN checks
`<date>-automated-2client-lan/` folders hold **our own automated checks**: two copies of the game on one PC, connected over LAN
(127.0.0.1) and driven by a test plugin (the smoke test in [LC_ModpackBuilder](https://github.com/9-7-8/LC_ModpackBuilder/tree/main/tools/smoketest),
only in test profiles, never part of a release). The host lands, picks up a piece of scrap and brings it to the ship, then takes off;
the client joins, dies on the moon and is alive again in orbit. Both sides record what they see and every error their game logged.
They catch basic multiplayer errors. **They are not human play, and don't count as a multiplayer test.** Human sessions get
`<date>-human-2player/` folders.

Each folder has `summary.md` (setup, mod versions, what was checked, result, exceptions), both sides' BepInEx `LogOutput.log` and the
test plugin's `mb-smoke.txt`. The user folder reads `%USERPROFILE%`, and the players are "Host" and "Client".
