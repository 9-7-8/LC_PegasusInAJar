# Changelog

## Unreleased

- **New: ride it into the ship and take it with you.** In the ship, a pegasus stops wandering, so it never walks back out on its own. You can still ride it. When the ship takes off with a tame pegasus inside, it becomes a little figurine of itself on the ship's floor (same coat and saddlebags; anything in the bags is unloaded into the ship first). Once the ship has landed and stopped moving, it's itself again. No jar needed. The figurine is saved with the ship, kept if the whole crew dies, and lost if you're fired.
- **Changed: being thrown off doesn't always kill you.** A failed taming still climbs high enough to hurt, but only 10% of throws are deadly (new setting `ThrowDeathChance`). Otherwise the landing takes 30 to 80 health and always leaves you alive. The host rolls it once per throw, so every player sees the same result.
- **Changed: `PutAwayWhenLeaving` is on by default.** Pegasi still outdoors when the ship leaves go into empty jars on the ship. A settings file from an older version keeps the value it already has.
- **Changed: the pegasus's on-screen text now looks like the rest of Lethal Company.** The stamina bar, food and health line, messages and scan markers use the game's own terminal font and orange, instead of a plain default font.
- **Changed: the haynet only appears once you've bought hay.** Until the first hay is bought for your ship, there's no net on the outside of the ship. After that it stays, saved with the ship, and comes down only if the crew is fired.
- **Changed: the riding keys are always on screen.** For the whole ride, the game's own control tips (top right) show "Take off / rise", "Sink / land" and "Get off", plus the saddlebag keys, with your own keys if you've changed them (or your controller's buttons). Before, a hint showed for only 12 seconds after getting on. The "Ride" and "Jump on" prompts show your own Interact key too.
- **Fixed: a wild pegasus seemed to disappear after a failed taming ride.** It now flies straight back to where the ride began, lands there and stays around that spot.
- **Fixed: items stuck inside a jar from the drop ship.** The drop ship drops everything from only four spots, so a jar could land right on another item, which then couldn't be picked up. A jar that lands on another item now moves a little to the side.

## 0.1.3

- **Fixed: a Coroner error on every pegasus death.** With Coroner installed, each death a pegasus caused (thrown off while taming, falling off, lightning) made Coroner log "Tried to register duplicate Cause of Death key" as an error. The line on the performance report was already right; now there's no error. Nothing changes without Coroner.

## 0.1.2

- Test code is no longer included in the release build. No changes to how the mod plays.

## 0.1.1

- **New: LethalConfig support.** With LethalConfig installed, every setting shows in its in-game menu with the right control (sliders, dropdowns, checkboxes) and its description. Nothing changes without it, and no setting was renamed, so your settings file keeps working.
- **New: Coroner support.** With Coroner installed, deaths a pegasus causes get their own lines on the performance report: thrown off while taming one, falling off a tame one, and lightning that strikes it. Nothing changes without Coroner.

## 0.1.0

First release, made for Lethal Company v81:

- A pegasus you keep in a jar, and ride and fly outdoors
- Wild pegasi to tame with a carrot, or by jumping on and hoping
- Up to 8 saddlebags, and one key to unload them all into the ship
- Hunger, grazing, and hay for the haynet on the outside of the ship
- Health, dying, and lightning
- A different coat for every pegasus
- It stays out of water and other hazards by itself
- With Company R&D, pegasi left at the Company stay there
- Settings for nearly everything

Multiplayer hasn't been tested yet. The store page lists what else hasn't.
