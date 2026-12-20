# Alpha priority: wandering zombies; E3.3 marker; E6.6 scout cry; raw eggs (20.12.2026)

Two new worlds, isolated trial profile, ZIP `HitchcocksBirds-0.1.0-alpha.1.zip` (last: `42818213375f9b07c16bc3cee142b384d7a1a8063a2855e194e9905d4222593f`), cfg `profiles/all-birds-test.cfg`.

## Which profile runs (PASS)
- Config log: `[HB] config source=file enabled=on profile=all-birds modules=general,arrival,entry,sources,flocks,scouts,bloodmoon … errors=0`.
- In game, 20 s after spawn, a tooltip: "Hitchcock's Birds: profile all-birds (general,arrival,…)" (screenshot). The first version
  without the delay was replaced by vanilla's starter-note tooltip.
- `profile=` is `conservative` for the shipped cfg, `all-birds` for the test profile, `custom` otherwise, `off` when disabled.
  **Likely cause of the owner's humanoid zombies:** the shipped cfg (conservative) leaves `sources` off.

## Census of new enemies (`[HB.SRC]`, logging only)
- Every non-bird enemy added to the world: class, `humanoid`, route (the vanilla creation route on the stack, or
  `async:<spawnerSource>` for chunk-async creation), `new` vs `save` (id seen in `Chunk.OnLoad`), position.
- Per-minute counts `[HB.SRC] minute new:<route>:<class>=n`, never dropped.

## Wandering horde (PASS, real native horde)
- Root cause of the earlier "no horde ×2": `spawnwandering` without an argument prints only its help. The command is
  `spawnwandering h` (horde) / `b` (bandits).
- In town (Zom 86): `Spawn Horde, find targets, wait 12 hours` (vanilla: one player, 30% chance) and then "spawner finished"
  with **no spawn**: `AIDirector.CanSpawn` refuses while EnemyCount ≥ 64. Early-population birds count as enemies, so in a town
  tile vanilla wandering hordes and biome spawns cannot start. This is the vanilla cap working, not a leak; noted as a gameplay effect.
- In the wilderness (1100,-100, Zom 7): `Spawned wandering horde (group FwanderingHordeStageGS1, zombie [type=EntityVulture …])` ×4,
  `[HB.E5.3] wanderinghorde convert class=zombieBusinessMan|zombieSteve|zombieBoe|zombieFemaleFat bird=animalZombieVulture`.
  No `[HB.SRC] enemy new … humanoid=True`. The custom flock gate counts these birds as a native wave (R4), so no double flock.

## Biome singles, streets (PASS for suppression)
- Wilderness day (2.5 min) and night (`settime 1 22 30`, 3 min), town street (2.5 min): `Biome:Suppress=11`,
  0 new humanoid zombies. The only new enemy: `animalSnake` (animal, kept). Biome singles are still suppressed, not birds: that is E6.5.
- Territorial (`EntitySpawner`) and quest/event sources: not triggered in these runs.

## E3.3 last-bird marker (PASS)
- Fix: the quest's POI = the smallest prefab with sleeper volumes whose box holds the quest POI position; the vanilla lookups returned a
  neighbouring prefab (one volume, 88 m).
- `[HB.E3.3] add point=(250.5,45.5,-862.0) bird=(245.5,43.8,-865.5)`: the marker moved from the vanilla point to the live bird
  (screenshot: marker on the crosshair over the bird, 19.0 m).
- The bird flew at the player: 59 `follow to=…` moves, marker followed. The bird then moved out of reach; ClearSleepers=True after the
  last kill is already shown in reports/A4-A5-runtime.md.

## E6.6 scout cry (PASS, direction = owner check)
- `spawnscouts` in the wilderness: `scout id=254 … warn=20s`, `scout cry id=254 sound=zombiefemalescoutalert at=(1100,67,-60)` once,
  then `scout called flock size=16`. No vanilla screamer (0 humanoid in the census). The sound is the game's own sound node; no files packaged.
  Its own try: a sound failure logs `scout cry failed (spawn kept)` and cannot let the vanilla screamer through.
- Not checked: the sound's direction by ear.

## Raw eggs (PASS)
- `foodEgg` eat group: `.DiseaseRoll` **set** 75 (no `$MetabolismResist`, nothing added to another risk), one RandomRoll 1..100,
  vanilla `buffDysenteryCatchFood`. Generated in `Config/items.xml` only if the egg has no disease roll of its own.
- In game: the item card shows **Dysentery 75%**; after eating 4 eggs the dysentery icon was on the HUD (40 min).
- Recipes: the patch is on the eat action (`onSelfPrimaryActionEnd`), so crafting with eggs does not roll. Boiled eggs and egg dishes unchanged.
