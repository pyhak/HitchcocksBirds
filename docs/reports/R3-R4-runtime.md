# R1/R3/R4 runtime pass (20.12.2026, b16, trial profile, Pregen06k01)

## R3 – Blood Moon
**Root cause of the earlier "no enemies at GS 2":** vanilla `AIDirectorBloodMoonParty.IsPlayerATarget` returns false while the player's `Progression.Level <= 1`. A fresh trial character at level 1 is never a Blood Moon target. This is not a mod issue. From now on every runbook gives XP first (`giveselfxp`). `buff god` does not stop party spawns (verified).

**Vanilla** (mod loaded with `enabled=off`, no patches; `settime D 21 58`):

| Stage | Group | maxAlive | Example classes |
|---|---|---|---|
| level 2 (GS 2) | feralHordeStageGS2 | 1 | zombieBusinessMan (the player died) |
| GS 31 / GS 74 | feralHordeStageGS31/74 | 15 / 28 | Joe, Steve, Soldier, Lab, Burnt … |
| GS 501 | feralHordeStageGS501 | 159 | Radiated, Feral, Charged, Infernal variants |

**Mod, only `bloodmoon` on** (`modules=general,bloodmoon`, no flock):

| Stage | Group | Created |
|---|---|---|
| GS 2 | GS2, maxAlive 1 | 1 × animalZombieVulture |
| GS 35 | GS35, maxAlive 16 | 8 × animalZombieVulture |
| GS 247 | GS247, maxAlive 81 | 4 × Radiated, 3 × base, 1 × hbVultureFeral (tier from the original) |

- Vanilla timing and party budget are unchanged. Every party spawn is converted (`[HB.E5.3] bloodmoon convert`).
- The XP jumps differed between the runs, so the stages are close but not identical.
- **Base attack with the player in house_burnt_01:** 43 hits, all on real blocks with HP:
  - `woodFenceSheet hp=100->80->60->40->20->air dmg=20`, then `through … now=air hits=5`; 22 birds got `inside`.
  - The opening is always `air` before a bird passes. No whole wall was passed.
- **Wave end:** Blood Moon birds keep vanilla behaviour (vanilla keeps its horde zombies too). Once no player sees a bird and the nearest player is at least 40 m away, the bird is despawned (`wave over, despawned`). With the player 450 m away, `Zom` dropped from 54 to 2. One bird was removed by the mod, the rest by vanilla chunk unload.

## R4 – budget and waves
- **Vanilla:** `AIDirector.CanSpawn(m)` = `EnemyCount < MaxSpawnedZombies(64) × m`, with m=1 for biome, wandering and scout hordes and m=1.9 for Blood Moon. Every bird is an enemy and counts.
- **POI birds** replace sleepers 1:1, so their share equals vanilla (the town tile gave `Zom` 72, the same as vanilla sleepers there).
- **Custom waves** have their own budget, `flock_entity_cap` 40 (counted only over wave birds). The global limit is not raised.
- **Timed wave:** 16 birds, `Zom` 25, cleanup after 302 s. A new wave during Blood Moon: `timed wave postponed reason=BloodMoon` (verified). Live fighting birds are never removed.
- **Native wandering or scout hordes:** while their birds live, a custom wave waits (`reason=NativeWave`). This is offline-tested only, because `spawnwandering` produced no horde in two attempts even though `CanSpawn` allowed it (Zom 25 < 64). **BLOCKED** (needs the vanilla wandering schedule at night; cause not found within two tries).

## R1 – town tile + tower (`--production`)
- `rwg_tile_countrytown_t` plus `utility_celltower_03`: 102 × `alloc=New`, 0 × Air, 0 fallbacks, 0 humanoids. The scan is ready in time; the tower volume waited 3 times with `defer … reason=scan`, then got perches.
- **kill -9 and resume:** `source=main`, 45 Kept, 2 New (not yet flushed before the kill), 0 fallbacks.
- The `alloc=Air` path (unplaceable slot) did not occur at runtime. It is covered only by unit tests.
