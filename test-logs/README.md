# Test logs

Logs from multiplayer checks of this mod on Lethal Company v81, one folder per session.

- **`<date>-automated-2client-lan/`**: an **automated two-client LAN check**. Two copies of the game ran on one PC, connected over
  LAN (127.0.0.1) and driven by a test plugin (the smoke test in [LC_ModpackBuilder](https://github.com/9-7-8/LC_ModpackBuilder/tree/main/tools/smoketest),
  used only in test profiles, never part of a release). The host lands, picks up a piece of scrap and brings it to the ship, then takes off.
  The client joins, dies on the moon, and is alive again in orbit. Both sides record what they see and every error their game logged.
  These checks catch basic multiplayer errors. **They are not human play, and don't count as a multiplayer test.**
- **`<date>-human-2player/`**: a session played by people with two clients. These folders are added when such a session is played.

Each folder has `summary.md` (setup, mod versions, what was checked, result, exceptions), both sides' BepInEx `LogOutput.log` and the
test plugin's `mb-smoke.txt`. The logs are scrubbed: the user folder reads `%USERPROFILE%`, and the players are "Host" and "Client".
