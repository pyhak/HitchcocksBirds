# Alpha step 3 – early population and performance

## Change
- **`EarlyRadius` split from `HoldRadius`** (default 80, cfg key `EarlyRadius`, minimum 12, capped at `HoldRadius`). `Hold` still uses `HoldRadius` 80.
- **Measured per volume:** early population is measured to the **volume** box, not to the POI bounds. On a large RWG tile a player inside the tile is at POI distance 0 from every volume, so before this change all volumes started at once. Now the near volumes start first.
- **`TooClose` (< 12 m) is also per volume.**
- **1:1 total unchanged:** vanilla touch, an active quest and pending slots still go through the same `Decide` checks (Busy/QuestBeforeRally/Touched).
- **New diagnostic:** `[HB.PERF]` reports frame percentiles plus `birds` (live vultures), `enemies` (GameStats.EnemyCount) and `refused` (early requests refused by `AIDirector.CanSpawn`).

## Runs
**Setup:**
- `tools/gui/perf.sh`: new world, same path `tp 250/300/350/400/450, 70, -750` (20 s each).
- 30 s warm-up, then 4 × 30 s windows at the centre of `rwg_tile_countrytown_t`.
- The client is capped at about 75 FPS (13.3 ms) by vsync.

| Run | p50 ms | p95 ms | p99 ms | Live birds | Enemies | Refused |
|---|---|---|---|---|---|---|
| vanilla (`enabled=off`) | 13.4 | 14.3 | 14.8–15.0 | 0 | 6–8 | – |
| mod, EarlyRadius 80 | 17.0–17.3 | 18.7–19.3 | 19.8–21.2 | 82 | 85–87 | 0 |
| mod, EarlyRadius 50 | 13.6–14.7 | 15.8–17.1 | 17.0–19.8 | 41 | 47–49 | 0 |
| vanilla + 80 × zombieJoe (`se`, equal load) | 28.5–35.1 | 36.3–41.3 | 39.4–43.5 | 0 | 83–87 | – |

## Reading
- **Similar entity count:** 82 perched birds cost about 19 ms p95, while 85 awake vanilla zombies cost about 37–41 ms. The mod's extra cost is the number of live entities, not its patches. A sleeping bird on a perch is far cheaper than an active zombie. The comparison is not fully fair: the zombies were awake and attacking a god-mode player.
- **EarlyRadius 50:** halves the pre-placed birds at the tile centre and lowers p95 by about 2–3 ms.
- **Not yet checked:** whether 50 m makes birds appear visibly late (popping in when approaching, arrivals, reload).
- **Defaults:** following WORK.md, 80 stays the default. The all-birds test profile keeps 80 too. `EarlyRadius = 50` is documented in `docs/ALPHA-TEST.md` as the setting to use if FPS matters; change the default after the owner's playtest.
- **Director:** `refused=0` in all runs. Early population never ran into `CanSpawn` on this tile.
