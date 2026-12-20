# Hitchcock's Birds 0.1.0-alpha.1 – owner playtest sheet

Local single-player alpha. Not published. Use a **new world** and back up `Saves/` first.

## Install
1. Build the package: `bash tools/package.sh`. This creates `build/HitchcocksBirds-0.1.0-alpha.1.zip` and prints its SHA-256.
2. Unpack it into your user `Mods/` folder, so that the mod sits at `Mods/HitchcocksBirds/`. If an old `Mods/HitchcocksBirdsDiagnostics/` folder exists, delete it.
3. Start the game with EAC off.

## Profiles (copy one over `Mods/HitchcocksBirds/HitchcocksBirds.cfg`)

| File | Modules | For |
|---|---|---|
| `profiles/conservative.cfg` (= shipped cfg) | general only | normal play; only verified parts |
| `profiles/all-birds-test.cfg` | all on: general, arrival, entry, sources, flocks, scouts, bloodmoon | bird-centred test game |

The profile files are in the repo and in the ZIP (`HitchcocksBirds/profiles/`). The game log line `[HB] config … modules=…` shows which modules are active.

**To restore the original setup:**
- Copy `profiles/conservative.cfg` back over the cfg, or delete the cfg; the built-in defaults are the same.
- To remove the mod: delete `Mods/HitchcocksBirds/`. Saves still load; this was tested.

## Known risks in the all-birds profile
- **Which profile runs:** about 20 s after you spawn, a tooltip shows "Hitchcock's Birds: profile …". With `conservative` (the shipped cfg) zombies from biomes and hordes stay vanilla humanoids; use `all-birds` for a bird world.
- **Wandering zombies and hordes:** with `all-birds`, a native horde becomes birds and lone biome zombies are removed (not yet replaced by perched birds: next task). If a humanoid zombie still appears, note the time and place; the log line `[HB.SRC] enemy new … humanoid=True route=…` tells where it came from.
- **Towns:** many birds already sit on the houses near you; they count as enemies, so vanilla hordes rarely start inside a town.
- **Peaceful glass entry** (`entry`): the shared opening code is verified only during Blood Moon. Outside Blood Moon, a bird going through a window has not been seen yet.
- **Blood Moon ranged birds:** radiated, charged and infernal birds shoot vanilla vomit projectiles (shots seen in the log). Melee hits on blocks are verified; the damage of the vomit on blocks is not yet.
- **Raw eggs:** each raw egg eaten has a 75% dysentery risk (boiled eggs and egg dishes unchanged).
- **Flock birds count as vanilla enemies:** while a flock is alive, biome spawns can be fewer. Flocks wait during Blood Moon and while a native horde is alive.
- **Performance:**
  - With about 80 birds on a town tile, the p95 frame time rises by about 4 ms.
  - Values are in `docs/reports/A3-perf.md`; `EarlyRadius = 50` in the cfg lowers the number of pre-placed birds.
- **Multiplayer and dedicated servers:** not supported.

## Manual checklist (tick and note the day/time)

**Clear (trader tier 1 "Clear"):**
- [ ] Take a Clear job from the trader. Before the rally, no birds should be in the target POI.
- [ ] Activate the rally. Birds should appear on outdoor perches (roofs, porch roof, sheds), not inside.
- [ ] From the street (without entering), birds are visible and can be shot.
- [ ] Kill the birds. When few are left, the yellow/red marker should point at a living bird, follow it when it moves, and stay over the POI if no bird is alive.
- [ ] The objective completes. Return to the trader, collect the reward, and note it.

**Fetch+Clear:**
- [ ] Take a Fetch+Clear job. Get the item from the container.
- [ ] Clear the birds as above. Return to the trader and collect the reward.

**Free play (all-birds profile):**
- [ ] A flock of 10–20 birds passes over the countryside and leaves.
- [ ] Heat (forge or noise): a scout bird gives one screamer cry (note the direction), then one flock comes.
- [ ] Blood Moon (player level 2 or higher): birds come in waves and break boarded or glass openings to reach you. After the night they leave.
- [ ] Save, quit and continue: the birds are on the same perches.

When reporting a problem, include the `[HB…]` lines around the moment, from the game log.
