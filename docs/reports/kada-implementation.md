# alpha.5: slingshot and larger backpack

Game V3.5.0 (b16), Linux client, isolated trial profile, 22.12.2026. One client, single-player host. Player documentation: [KADA.md](../KADA.md), [BACKPACK.md](../BACKPACK.md).

## Implemented

Everything in the K1–K8 work order, including the optional stone lure, plus the 63-slot backpack. No Unity Editor was installed; the original FBX is converted at build time and loaded by the mod.

## Checked offline

- `tools/check.sh`: shell syntax, Python tests, mod build, C# 155/155.
- Headshot table, one roll per stone, shot ledger, draw scaling, network encoding, lure radii (`tests/KadaShotTests.cs`, `tests/KadaRulesTests.cs`).
- Model size, item XML and starter items against the installed game XML (`tools/test_kada.py`).
- Backpack 63 / 45 / 18, largest worn backpack, window cells, death bag, buffs: each patch hits the installed XML exactly (`tools/test_backpack.py`).

- Archery perk: the slingshot carries the vanilla `perkArchery` tag, and exactly one perk raises its damage (`tools/test_kada.py`). Added after the game session, not played.

## Checked in the game

| Check | Result |
| --- | --- |
| Starter items | Slingshot and 20 stones after all vanilla items; not granted again after resume or after death and respawn |
| Model | Original model in first person (rest, draw, release) and in third person; stone visible in the pouch |
| Ammo | One stone per shot |
| Cancel | R and weapon switch both end the draw; no shot, no stone used |
| Headshot, awake normal bird | Lethal, crack to the shooter only, +400 XP shown |
| Headshot, sleeping normal bird | Lethal; a neighbour in the same place stayed asleep and no alarm was logged |
| Partial draw (1.07 s) headshot | No lethal roll, natural damage only |
| Body hit | `head=False`, no roll, 37 damage = 25 x 1.5 (Adventurer damage setting) |
| Titan | Body hits 37 each; one full-draw head hit with a failed roll did 74 natural damage and the bird lived |
| Lure | One sleeping bird woke and flew to a stone impact |
| Recipe | Listed and craftable by hand with 5 Wood, 6 Plant Fibers, 2 Scrap Polymers |
| Durability | Bar falls with use |
| Backpack, 90-slot build (same patches, larger numbers) | Old 48-slot save kept its items; sort, crafting, trader, loot and Take All windows; HUD size 100% and 70%; encumbered slots exactly as calculated; two deaths with a full bag (90 and 138 slots): all 146 stacks were in the death bag and came back |

The owner then set the size to 63. That build has the same patches with smaller numbers and was checked offline only, as asked.

## Checked for multiplayer

No second client was allowed, so **no real guest session was played**. With the trial aid, hits were written to and read back from the vanilla damage package and processed twice, as a repeated guest hit would be: damage was applied once and the second one logged as a duplicate. The mod's own sound package also survives write and read.

## Not verified or blocked

- Real guest: shooting, ammo, seeing the slingshot in the other player's hand, killer and XP, crack heard only by the shooter, disconnect in mid-draw.
- In-game headshots on Feral, Radiated, Screamer, Behemoth, Charged and Infernal birds: flying targets were missed; covered by unit tests only.
- Sounds by ear: only the routing was read from the log.
- Lure on wood and metal: the surface was recognised, a reaction was not observed.
- Repair and breaking after 150 shots.
- Backpack at another aspect ratio: the 4:3 run was stopped in the menu when the size changed. The window keeps its vanilla size.

## Owner playtest

1. Two players: both shoot, kill a bird each, compare XP and who hears the crack.
2. Feel: draw time, arc, rest position in the hand, loudness of draw and snap.
3. Repair with Wood; lure birds with a stone on metal.
4. Open the 63-slot backpack on your own resolution; die once with a full bag.
