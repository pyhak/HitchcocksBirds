# Changelog

Everyone, host and guests, needs the same version. Downloads: [releases](https://github.com/pyhak/HitchcocksBirds/releases).

## 0.1.0-alpha.8 (2026-12-30, not released yet)

### Fixed
- Red `ArgumentException: At least one object must implement IComparable` errors when two or more players were near a sleeping bird. Such a bird also failed to notice players.

### New
- The slingshots' info window shows damage, ball speed, draw time and durability, as for other weapons.
- **Slingshot quality 1 to 6** instead of a "-". Each level adds 7% damage (up to +35%) and durability: Slingshot 150 to 300 shots, Hunter 350 to 600, Tactical 600 to 1000. Quality rises with the bow crafting skill. [Table](docs/KADA.md#quality-alpha8)

### Changed
- Hunter and Tactical of higher quality cost more materials. Quality 1 costs and hits the same as before.
- Slingshots from older versions become quality 1 and keep their wear.

### Not tested yet
- Play with real guests, and the look of the info window in the game.

## 0.1.0-alpha.7 (2026-12-23)

### Fixed
- Dropping a slingshot no longer floods the console with red errors.
- A slingshot on the ground is visible and keeps its loaded ball.

## 0.1.0-alpha.6 (2026-12-21)

### New
- Hunter Slingshot (bow crafting skill 21) and Tactical Slingshot (36).
- Iron Ball (+25% damage) and Steel Ball (+50% damage, less stopped by armor).
- **R** opens the ammo choice on the Hunter and the Tactical; while drawing, it cancels the shot.

## 0.1.0-alpha.5 (2026-12-21)

### New
- The first slingshot, a quiet weapon against birds. New players start with one and 20 Small Stones. The Archery perk makes it stronger.
- A stone's impact lures nearby birds.
- Backpack with 63 slots, 45 of them free of encumbrance.
- Includes the changes of alpha.3 and alpha.4, which had no release of their own, among them giant birds on Blood Moon.

## 0.1.0-alpha.2 (2026-12-20)

First co-op alpha: all bird modules, the menu picture, scout flocks, vanilla loot bags and the overcast sky.
