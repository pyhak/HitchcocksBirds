# R5/R6 runtime pass (20.12.2026, b16, trial profile)

## R5 – quest and glass
- **Quest flow** (`givequest tier1_clear`, house_burnt_01):
  - The rally starts the quest, and the volumes reset to `generation=2`.
  - Early population starts once the player is 12 m or more from the POI: `decision … Allow distance=28` led to 8 placed birds.
  - New diagnostic: `[HB.E3.2] decision poi=… volume=… <Allow|TooClose|QuestBeforeRally|Busy|Empty|…>`, logged only when the decision changes. Before rally the log shows `QuestBeforeRally`; at the rally, 0 m away, it shows `TooClose`.
  - Kills with `fire.sh`: 8/8 `died id=… slot=…`, and every slot was released.
- **E3.3 marker on the last live bird: BLOCKED after the 2nd attempt.**
  - My test step teleported the player 28 m outside the POI to trigger early population. `ObjectivePOIStayWithin` failed, and the quest went to `Failed` before the last bird.
  - Next runbook: after the rally, stay inside the stay-within radius. The birds then spawn through the vanilla touch inside the house, or from the side yard (262,39,−876), which has line of sight to the porch roof. Kill all but one bird and look for `[HB.E3.3] reveal`.
- **Trader-issued Clear and Fetch+Clear with reward:** NOT TESTED. The trader dialog is not automated, and that remains for the owner's playtest.
- **Glass/structure HP (real blocks):** from the R3 session (Blood Moon structure entry):
  - `hit … block=woodFenceSheet hp=100->80->60->40->20->air dmg=20`, then `through … now=air hits=5`.
  - The opening is air before every pass; no bird went through a whole wall.
  - Peaceful glass entry (`entry` alone, a 2-high glass window) was not staged and remains PENDING. The opening code and the HP log are the same as for the structure entry.
- **Fix:** the incomplete-scan log for unloaded RWG tiles came every 2 s. It is now once a minute per POI (the retry itself is unchanged).

## R6 – SP alpha gate
**Performance** (same build and seed, new game, player at the town tile centre, 4 × 30 s windows, `--perf` → `[HB.PERF]`):

| Run | p50 ms | p95 ms | p99 ms | Entities |
|---|---|---|---|---|
| vanilla (`enabled=off`) | 13.3 | 14.2 | 14.7–14.8 | 7 |
| mod (`--production`) | 15.9–16.4 | 17.5–18.5 | 18.6–20.0 | 77–78 |

- **The load is not equal:** vanilla spawns sleepers only on touch, while the mod's E3.2 early population puts about 70 birds on the visible town tile. The extra ~3.5–4 ms p95 (about 0.05 ms per live bird) is therefore mostly the cost of the population, not of the patches.
- The p95 stays under 20 ms (≥ 50 FPS).
- Single stalls of 350 ms (mod) and 97 ms (vanilla) happened in both runs while chunks loaded.
- **Owner decision:** keep the early radius as is, or narrow it.
- **`enabled=off` on a mod save:** loads, `[HB] config … enabled=off (no patches)`, 0 exceptions.
- **Clean uninstall** (`trial.sh … --resume RUN --uninstalled`: Mods holds only 0_TFP_Harmony): the mod save loads with 0 `[HB` lines, 0 exceptions, and vanilla humanoid sleepers in town. The leftover `HitchcocksBirds-perches.txt*` in the save folder is ignored by vanilla.
- **Abrupt exit before flush:** kill -9 (R1 session), then `source=main`, 45 Kept + 2 New. The 2 unflushed slots got new perches; no humanoid, no interior spot.
- **Corrupted main file (cut to 300 bytes):** `load source=backup,main-rejected:truncated slots=69`, 60 Kept, 11 New. The bad file was kept as `.corrupt`.
