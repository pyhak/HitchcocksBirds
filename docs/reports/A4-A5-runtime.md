# Alpha steps 4–5: R5, hordes, all-birds profile (20.12.2026)

All runs: isolated trial profile, package loaded from the ZIP with `trial.sh --production --quest --zip … --cfg profiles/all-birds-test.cfg`.
Config log: `modules=general,arrival,entry,sources,flocks,scouts,bloodmoon errors=0`. Four new worlds (navezgane-like trial seed), house_burnt_01 (Owens Residence) Clear quest each time.

## Clear with an active quest, 0–12 blocks, from outside (PASS)
- `givequest tier1_clear`, rally at the box (246 39 -857), player moved to the side yard 262 39 -876 (inside the POI, stay-within kept).
- Per-volume decisions: volumes 1, 2, 5, 6, 8, 9 Allow, volume 0 TooClose; 7 birds created on roof perches (porch roof, main roof, rear shed),
  same perch layout in all 4 worlds (e.g. v1 (251.4,49.1,-873.6), v8 (251.4,42.5,-880.5), v9 (244.4,42.8,-886.4)).
- All 7 shot from the side yard, the front (255 39 -897) and the backyard (247 39 -845) without entering the house (`tools/gui/fire.sh`).
- The last volume (v0, trigger volume) spawned by vanilla touch when the player went through the house; its bird sat on the back roof.
- Killing it: `ClearSleepers=True ReturnToNPC=True`, quest InProgress (next objective: return). Trader return and reward = owner checklist.

## E3.3 last-bird marker (BLOCKED after 3 attempts, fix pending runtime)
- Vanilla calls `ObjectiveClearSleepers` add with the point (250.5,45.5,-862.0) for the last volume, which is **not** the volume centre.
- Attempt 1: centre match within 0.1 m → never matched, no log. Attempt 2: nearest volume within 6 m via `GetPrefabFromWorldPos` →
  `volumes=none` (that call matches only the exact prefab corner). Attempt 3: `GetPrefabFromWorldPosInside` at the point → a neighbouring
  prefab (1 volume, 88 m). Marker stayed on the vanilla point; the vanilla marker itself was visible (screenshot, 15.9 m).
- Fix in the code now: the quest's own POI prefab first, then the point; volume = nearest box within 6 m with a live slotted bird, or the only
  volume that still has one. Re-entrancy guard for our own remove/add. Runtime check moved to the next combined run.

## Blood Moon ranged attacks (PARTIAL)
- GS 64 / 232 / 255 (`giveselfxp`), player inside house_burnt_01.
- `[HB.ATK] shot … class=animalZombieVultureRadiated projectile=ammoProjectileVultureVomit`: **real projectile shots logged** (27 in one minute).
- Melee on blocks with real HP: `meleeHandAnimalZombieVultureRadiated block=woodShapes:cube hp=500->488` (window trim, cubes, a door);
  entry plans `through … glass=(241,39,-876) now=air hits=1`.
- **Vomit impact not seen** in `ItemActionAttack.Hit` (no `hit:ammoProjectileVultureVomit` in the per-minute counts): the projectile
  impact uses another path, or missed. Spitting damage on blocks remains unproven.
- maxAlive vs actual: GS255 `maxAlive=84 numToSpawn=368`, but only 8 SpawnZombie in 200 s; GS232 `maxAlive=77`, 17 in 240 s
  (birds: animalZombieVulture 2, …Radiated 7, hbVultureFeral 8). Zom stayed ~55–69 with early-population birds counted.
  maxAlive is a cap; actual spawns are limited by the director (Zom near 64·1.9 with early birds).
- `[HB.ATK]` is now rate-limited per minute (40 detail lines) with a never-dropped `[HB.ATK] minute …` count line.

## Not done here
- Peaceful glass entry with real glass at normal time: not run (needs a staged hut with glass).
- Natural night wandering horde: not observed; becomes the alpha priority task (WORK.md, wandering zombies).
- Quest/event sources: not observed.

## Package
`build/HitchcocksBirds-0.1.0-alpha.1.zip` SHA-256 `c2fc86e2288dd15c8014a9293971f14748ce0262ab5bebe2160ab4d02ca69791` (rebuilt after the Guidance fix; reproducible from this commit).

## newgame.sh
Start screens (news, Discord, EULA) come in any order: each is handled twice; the EULA drag runs only when the EULA is detected from pixels.
