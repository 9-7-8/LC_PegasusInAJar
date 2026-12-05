# Testing Pegasus in a Jar

These are our own automated checks in the game (a self-test driver that only exists in Debug builds), plus hand play only where a row says so. Every run was with **one player**, the host. Multiplayer hasn't been played by people yet. How a run works is in the [README](README.md#testing).

## Summary

| Date | Version | Other mods installed | Result |
|---|---|---|---|
| 2026-11-29 | First version | None, then Company R&D | 4 runs: 41/45, then 46/46, 47/47, and a pass with Company R&D. Fixed: new items count as indoors until picked up, so it didn't treat its jar as home; grazing lowered its head; it hovered instead of walking |
| 2026-11-29 | While features were added | None, or Company R&D | Many runs. Failures found and fixed include: the rider landing 5.1 m away after getting off, riders sliding off steep slopes, a throw that couldn't kill, and a lightning check under a rock that proved nothing |
| 2026-11-29 | Final 0.1.0 code, before the rider fix | None, or Company R&D | Every test passed: hazards 40/40, features 111/111, with Company R&D 91/91, leaving and being fired 20/20, crash and quit 10 + 10 + 11 + 10, without Company R&D 55/55 |
| 2026-11-29 | 0.1.0 (rider fix) | None | Riders faced backwards when they looked behind them. Fixed, then features 134/134. The other tests weren't run again: the fix only changes which way riders face |
| 2026-12-01 | 0.1.1 | None | Features 134/134, without Company R&D 55/55 |
| 2026-12-01 | 0.1.1 | LethalConfig, Coroner, Company R&D 0.5.4, Crew Expendable 0.1.2, Collider Fix 0.1.1, Firing & Team Wipe Patcher 0.1.1 | Smoke test: 6 of 6 steps, 0 errors, 0 exceptions. All 38 settings were registered with LethalConfig, and Coroner loaded the pegasus death lines |
| 2026-12-02 | 0.1.1 | None (two copies on one PC, LAN, automated) | Two-client LAN smoke test: pass, 0 host/client differences |
| 2026-12-02 | 0.1.1 | All our mods and forks (37 packages) | Two-client LAN: the client couldn't join because of the Diversity v81 Patch 81.1.0 (fixed in 81.1.1), not this mod |
| 2026-12-03 | 0.1.2 | Company R&D 0.5.5, Crew Expendable 0.1.3, Collider Fix 0.1.2, Suit Tailor 0.2.1, LazyMoons 0.1.0 | Two-client LAN smoke test: pass, 0 host/client differences |
| 2026-12-04 | 0.1.2, then 0.1.3 | Coroner, MoreCompany, VoodooEnemy, VileVendingMachine, Blame Finder | A pegasus fall death with Coroner: 0.1.2 logged Coroner's duplicate-key error on the death; 0.1.3 logged none. Both gave the right report line |
| 2026-12-04 | Unreleased (after 0.1.3) | None | Features 146/146, with new checks for the haynet, the riding tips, wild ones going back, and jars landing on items |

## Every test run (42)

Launches that never started (not enough memory) aren't listed. The crash and quit test is four launches; where the records give them together, they're one row.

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
| 2026-12-02 | 0.1.1 | v81 | 2 (two copies on one PC, LAN, automated) | None | Two-client LAN smoke test: host lands, collects scrap, takes off; client joins, dies, is alive again in orbit (`test-logs/2026-12-02-automated-2client-lan/`) | Pass, 0 host/client differences; only the game's own 2 errors |
| 2026-12-02 | 0.1.1 | v81 | 2 (two copies on one PC, LAN, automated) | All our mods and forks plus popular mods using the forks (37 packages) | Same, combined pack (`test-logs/2026-12-02-automated-2client-lan-combined-pack/`) | Client couldn't join: Diversity v81 Patch 81.1.0's unspawned posters (fixed in 81.1.1). Not this mod |
| 2026-12-03 | 0.1.2 | v81 | 2 (two copies on one PC, LAN, automated) | Company R&D 0.5.5, Crew Expendable 0.1.3, Collider Fix 0.1.2, Suit Tailor 0.2.1, LazyMoons 0.1.0, MoreCompany | Same, our six mods together (`test-logs/2026-12-03-automated-2client-lan-our-six-mods/`) | Pass, 0 host/client differences |
| 2026-12-04 | 0.1.2 (before the fix) | v81 | 1 | Coroner 2.4.2, MoreCompany 1.14.0, VoodooEnemy 2.1.0, VileVendingMachine 1.1.2, Blame Finder 0.1.1 | Smoke test (menu, new save, land on Experimentation, die, take off, back in orbit) with a test-only helper, `tools/coroner_probe`, that turns the smoke test's death into a fall just after coming off a pegasus in the air, so the mod's own Coroner code runs as in play (`test-logs/2026-12-04-coroner-before-0.1.2/`) | 6/6 steps, but **1 error**: Coroner's "Tried to register duplicate Cause of Death key (DeathPegasusFellOff)!" at the death. The report line itself was right (`DeathPegasusFellOff`, "Fell off a pegasus and fell to their death.") |
| 2026-12-04 | 0.1.3 | v81 | 1 | Coroner 2.4.2, MoreCompany 1.14.0, VoodooEnemy 2.1.0, VileVendingMachine 1.1.2, Blame Finder 0.1.1, VoodooEnemy v81 Patch | Same (`test-logs/2026-12-04-coroner-after-0.1.3/`) | 6/6 steps, **0 errors**, 0 exceptions. Coroner recorded `DeathPegasusFellOff` ("Took the scenic route down."); no duplicate-key error |
| 2026-12-04 | Unreleased (after 0.1.3) | v81 | 1 | None | Features self-test with new checks: the haynet hidden until hay is bought, the riding keys in the game's control tips the whole ride, a wild one going back to where the ride began after a jump-off and after a 31 m throw, and two jars and a shovel dropped at one point the way the drop ship does (`test-logs/2026-12-04-features-haynet-tips-return-jar/`) | 146/146. Tips read "Take off / rise : [Space] \| Sink / land : [Control] \| Get off : [E]"; it was back 6.6 s after the throw; each jar moved about 0.56 m off the shovel |
| 2026-12-04 | Unreleased (after 0.1.3) | v81 | 2 (two copies on one PC, LAN, automated) | None (Blame Finder rode along) | Two-client LAN smoke test (`test-logs/2026-12-04-lan-2client-stopped-low-memory/`) | **Stopped early:** the run was ended when the PC ran low on memory, while the ship was landing. Before that: the client joined, and its log says "The host says the haynet is not up yet" (a joining player asks the host whether the net is up). Only the game's own start-up error |
