# Slingshots (`hbKada`, `hbKadaHunter`, `hbKadaTactical`; Estonian: kada)

Quiet weapons against birds. The first came in alpha.5, Hunter, Tactical and the metal balls in alpha.6. Test reports: [alpha.5](reports/kada-implementation.md), [alpha.6](reports/alpha6-kada.md).

## The three slingshots

| | Slingshot (`hbKada`) | Hunter (`hbKadaHunter`) | Tactical (`hbKadaTactical`) |
| --- | ---: | ---: | ---: |
| Body damage, no draw to full draw | 15 to 25 | 25 to 40 | 40 to 60 |
| Full draw | 1.2 s | 1.0 s | 0.8 s |
| Ball speed, no draw to full draw | 14 to 40 m/s | 19 to 55 m/s | 26 to 75 m/s |
| Durability, quality 1 to 6 | 150 to 300 shots | 350 to 600 | 600 to 1000 |
| Repair | Wood | Repair Kit | Repair Kit |
| Ammo | Small Stone | Small Stone, Iron Ball | Small Stone, Iron Ball, Steel Ball |

| Ball | Damage | Flight | Armor |
| --- | ---: | --- | --- |
| Small Stone (vanilla, unchanged) | x1 | normal drop | normal |
| Iron Ball (`hbAmmoIronBall`) | x1.25 | 15% less drop | normal |
| Steel Ball (`hbAmmoSteelBall`) | x1.5 | 30% less drop | half the target's armor, as the vanilla steel arrow |

Full draw damage at quality 1: Hunter 40 / 50, Tactical 60 / 75 / 90. The game's difficulty and the vanilla head multiplier come on top.

## Quality (alpha.8)

Quality 1 is the table above. Each level adds 7% damage, up to +35% at quality 6 (full draw with a stone: 33.75 / 54 / 81), as on the vanilla bows, and durability. Draw time, ball speed, headshot odds and the lack of mod slots stay the same.

| Quality | 1 | 2 | 3 | 4 | 5 | 6 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Slingshot, Bows level | start | 2 | 4 | 6 | 8 | 10 |
| Hunter, Bows level | 21 | 23 | 26 | 29 | 32 | 35 |
| Tactical, Bows level | 36 | 39 | 43 | 47 | 51 | 55 |

Higher quality costs more. Per level, Hunter: 1 Wood, 1 Forged Iron, 1 Scrap Polymers; Tactical: 1 Forged Steel, 1 Mechanical Parts, 2 Scrap Polymers. The starter slingshot and every slingshot made before alpha.8 are quality 1.

The info window shows full draw damage with a stone, ball speed, draw time and durability (`xml/ui_display.xml`). They are display values; a test keeps them equal to `KadaTypes.cs`.

## In play

- Hold the left mouse button to draw, release to shoot. A shorter draw flies slower and hurts less.
- While drawing, the reload key (R) or switching weapon cancels the draw. No ball is used.
- When not drawing, R on the Hunter and the Tactical opens the vanilla ammo wheel. The ball already loaded returns to the bag. The first slingshot has one ammo and no wheel.
- One ball per shot, taken from the bag when the next one is loaded. 1 block damage.
- The vanilla Archery perk (Agility) applies to all three: +10% damage at level 1 up to +50% at level 5, the same for crosshair recovery and loading. Books for bows count too: +10% damage at night (Night Stalker) and 20% less wear (Ranger's Guide). Draw time and the headshot odds below do not change.
- Every new player starts with one plain slingshot and 20 Small Stones, next to all vanilla starting items.

## Crafting

| Item | Unlock | Where | Ingredients |
| --- | --- | --- | --- |
| Slingshot | from the start | by hand | 5 Wood, 6 Plant Fibers, 2 Scrap Polymers |
| Hunter | Bows 21 | Workbench | 10 Wood, 4 Leather, 5 Forged Iron, 10 Scrap Polymers, 3 Mechanical Parts |
| Tactical | Bows 36 | Workbench | 8 Forged Steel, 8 Mechanical Parts, 6 Springs, 20 Scrap Polymers, 8 Leather |
| 10 Iron Balls | from the start | by hand | 2 Forged Iron |
| 8 Steel Balls | Bows 36 | Workbench | 2 Forged Steel |

"Bows" is the vanilla bow crafting skill, raised by the bow magazines: Hunting Bow 11, Iron Crossbow 21, Compound Bow 36. A ball holds as much metal as a vanilla arrowhead of the same kind (2 and 5 iron units).

## Console

`giveself hbKada 1 1 true`, `giveself hbKadaHunter 1 1 true`, `giveself hbKadaTactical 1 1 true`, `giveself resourceRockSmall 1 20 true`, `giveself hbAmmoIronBall 1 50 true`, `giveself hbAmmoSteelBall 1 50 true`

## Headshots at full draw

| Bird | Awake | Asleep before the hit |
| --- | ---: | ---: |
| Normal | 95% | 100% |
| Feral | 80% | 95% |
| Radiated | 60% | 75% |
| Screamer (the scout itself) | 75% | 90% |
| Titan | 10% | 10% |
| Behemoth | 0% | 0% |

The odds are the same for every slingshot and ball. Full draw means the whole draw time of the slingshot in hand.

Charged and Infernal birds take normal damage only. A failed roll keeps normal damage. One roll per stone. A body hit never rolls.

A lethal headshot is one crack (`HB_KRRK`) heard by the shooter alone: no thud, no death cry, and no other bird wakes.

## Stones as lures

A stone that lands on a block draws birds close to that point: metal 8 m, wood 4 m, ground and stone 2 m. A sleeping bird wakes and flies to the sound. It is not told where the shooter is. Birds that already have a target ignore it.

## How it works

| Part | File |
| --- | --- |
| Draw time, damage, speed, allowed balls | `src/Core/KadaTypes.cs` (one row per slingshot and per ball) |
| Items, projectile, recipes, unlocks, texts | `xml/kada_items.xml`, `xml/recipes.xml`, `xml/progression.xml`, `xml/Localization.csv` |
| Weapon action (on the vanilla bow's Catapult action) | `src/Kada/ItemActionHbKada.cs` |
| Flying ball (on the vanilla projectile), its look | `src/Kada/KadaStone.cs`, `src/Kada/KadaBall.cs` |
| Host: draw time, roll, silence, lure | `src/Kada/KadaHost.cs`, `src/Core/KadaShot.cs`, `src/Core/KadaRules.cs` |
| Who hears what | `src/Kada/KadaCues.cs`, `src/Kada/KadaAudio.cs` |
| Model and pose | `src/Kada/KadaModel.cs`, `src/Kada/KadaView.cs`, `art/Kada/Assets/HBKada/KadaPose.cs` |
| Package data from the art sources | `tools/kada.py`, `art/Kada/Integration/starter.py` |

- **Model:** each FBX becomes `Kada/<model>.mesh` with its own pouch position and draw and release offsets at build time and is built in memory by the mod. No Unity Editor or AssetBundle is needed, so one package serves Linux and Windows. The vanilla bow prefab stays underneath as animator and attachment base with its renderers removed.
- **Network:** draw and shot use the vanilla item effects package (its spare integer), damage uses the vanilla damage package, and the shot number travels in the weapon's metadata, the ammo index in two free bits of the spare integer. One small mod package carries the hit sound.
- **Authority:** the host measures the draw itself, reads sleep state before damage, rolls once and raises the strength of the one vanilla damage event. XP, loot, quest credit and killer stay vanilla. A repeated hit of the same stone is ignored.
- **Guest limits:** the host takes the slingshot from the guest's slot as it sees it, accepts a ball only if that slingshot loads it and the guest has it selected, and compares the draw with that slingshot's own draw time. A guest's damage number above what this shot, the guest's perks and buffs, a sneak attack and a head hit can add up to is cut. The host cannot count a guest's bag: ammo stays with the guest's client, as in vanilla.
- **Sound:** all slingshot sounds bypass the game's sound manager, so the AI director hears none of them.

## Trial aid

`tools/trial.sh prototype --production --kada-trial` reads `RUN/kada.txt` in the isolated profile: `aim=head` or `aim=body` starts each stone towards that collider of the nearest bird (hit test, damage and roll stay real), `guest=on` sends each hit through the vanilla damage package twice, as a guest would, `guest=cheat` does the same with 60000 damage, `drop=guest` drops all three loaded slingshots through the vanilla drop package, `items=on` logs the renderers of every slingshot on the ground, `lift=x,y,z` tunes the first-person rest position. Without the environment variable it does nothing.
