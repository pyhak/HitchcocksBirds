# Alpha step 2 – R1 last-resort path

**Before:** `Spawner.Fallback` used `World.GetHeight` unchecked. After an exception it kept the original (interior) spawn point.

**Now:**
1. **Reachable from:**
   - no POI context or a bad spawn index (`scope`);
   - any exception in `Choose`;
   - `alloc=Air` finding no outside cell.
2. **Order:**
   1. The checked top of the spawn point's own column (`Core.AirSpot.ColumnTop`). The column must be loaded, the height must be in `1..252`, the support must not be air (a destroyed roof leaves a stale height), and the bird must fit (flyable).
   2. Any checked outside cell of the volume (`AirSpot.Find`).
   3. Otherwise **defer**: the transpiler (`SpawnIL.Defer`) makes vanilla `SleeperVolume.Spawn` return `false` before anything is created. This is the same path vanilla uses for a walk-type exclusion. The respawn-map entry and `numSpawned` stay unchanged, so the slot is neither lost nor duplicated. The volume retries after 5 s.
3. The original interior point is never used. Exceptions while choosing a position lead to defer.

## Evidence
- **Offline:** `AirSpotTests.ColumnTopRejectsDoubt` covers unloaded column, height 0, height at world top, support air (destroyed roof), and no headroom. C# 117/117.
- **Runtime** (trial-only `--force-spawn`, env `HB_FORCE_SPAWN`; the shipped cfg cannot set it):
  - **`air`:** 9 × `alloc=Air`, 0 fallbacks, birds created.
  - **`defer`:** 0 entities created (`added` 0, `Zom` 0, 0 exceptions), with `defer spawn … slot kept` logged throttled.
  - **Same save resumed without force:** 6 × `alloc=New`, 0 defers. The deferred slots spawned normally.
- The column-top fallback itself (step 2.1) was not reached at runtime. A natural trigger needs an exception or a missing POI context; it is covered only offline.
