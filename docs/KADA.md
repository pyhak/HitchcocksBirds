# Slingshot (`hbKada`, Estonian: kada)

A quiet early weapon against birds. Added in alpha.5. Test report: [reports/kada-implementation.md](reports/kada-implementation.md).

## In play

- Hold the left mouse button to draw, release to shoot. Full draw takes 1.2 s. A shorter draw flies slower and hurts less.
- Reload key (R) or switching weapon cancels the draw. No stone is used.
- Ammo is the ordinary Small Stone. One stone per shot, taken from the bag when the next stone is loaded.
- Body damage 15 to 25 by draw. Stone speed 14 to 40 m/s, visible drop. 1 block damage. 150 shots, then repair with Wood.
- The vanilla Archery perk (Agility) applies: +10% damage at level 1 up to +50% at level 5, the same for crosshair recovery and loading the next stone. Block damage grows from 1 to 2 at level 5. Books for bows count too: +10% damage at night (Night Stalker) and 20% less wear (Ranger's Guide). Draw time and the headshot odds below do not change.
- Every new player starts with one slingshot and 20 Small Stones, next to all vanilla starting items.
- Recipe from the start, by hand: 5 Wood, 6 Plant Fibers, 2 Scrap Polymers.
- Existing world: creative menu, or in the console (F1) `giveself hbKada 1 1 true` and `giveself resourceRockSmall 1 20 true`.

## Headshots at full draw

| Bird | Awake | Asleep before the hit |
| --- | ---: | ---: |
| Normal | 95% | 100% |
| Feral | 80% | 95% |
| Radiated | 60% | 75% |
| Screamer (the scout itself) | 75% | 90% |
| Titan | 10% | 10% |
| Behemoth | 0% | 0% |

Charged and Infernal birds take normal damage only. A failed roll keeps normal damage. One roll per stone. A body hit never rolls.

A lethal headshot is one crack (`HB_KRRK`) heard by the shooter alone: no thud, no death cry, and no other bird wakes.

## Stones as lures

A stone that lands on a block draws birds close to that point: metal 8 m, wood 4 m, ground and stone 2 m. A sleeping bird wakes and flies to the sound. It is not told where the shooter is. Birds that already have a target ignore it.

## How it works

| Part | File |
| --- | --- |
| Item, projectile, recipe, texts | `xml/kada_items.xml`, `xml/recipes.xml`, `xml/Localization.csv` |
| Weapon action (on the vanilla bow's Catapult action) | `src/Kada/ItemActionHbKada.cs` |
| Flying stone (on the vanilla projectile) | `src/Kada/KadaStone.cs` |
| Host: draw time, roll, silence, lure | `src/Kada/KadaHost.cs`, `src/Core/KadaShot.cs`, `src/Core/KadaRules.cs` |
| Who hears what | `src/Kada/KadaCues.cs`, `src/Kada/KadaAudio.cs` |
| Model and pose | `src/Kada/KadaModel.cs`, `src/Kada/KadaView.cs`, `art/Kada/Assets/HBKada/KadaPose.cs` |
| Package data from the art sources | `tools/kada.py`, `art/Kada/Integration/starter.py` |

- **Model:** the FBX becomes `Kada/HB_Kada.mesh` at build time and is built in memory by the mod. No Unity Editor or AssetBundle is needed, so one package serves Linux and Windows. The vanilla bow prefab stays underneath as animator and attachment base with its renderers removed.
- **Network:** draw and shot use the vanilla item effects package (its spare integer), damage uses the vanilla damage package, and the shot number travels in the weapon's metadata. One small mod package carries the hit sound.
- **Authority:** the host measures the draw itself, reads sleep state before damage, rolls once and raises the strength of the one vanilla damage event. XP, loot, quest credit and killer stay vanilla. A repeated hit of the same stone is ignored.
- **Sound:** all slingshot sounds bypass the game's sound manager, so the AI director hears none of them.

## Trial aid

`tools/trial.sh prototype --production --kada-trial` reads `RUN/kada.txt` in the isolated profile: `aim=head` or `aim=body` starts each stone towards that collider of the nearest bird (hit test, damage and roll stay real), `guest=on` sends each hit through the vanilla damage package twice, as a guest would, `lift=x,y,z` tunes the first-person rest position. Without the environment variable it does nothing.
