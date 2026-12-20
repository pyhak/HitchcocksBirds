# Progress ledger (ROADMAP E2–E9)

Branch `feat/hb-roadmap` from main 7660bec. Plan and acceptance criteria: [ROADMAP.md](ROADMAP.md). Rules: [WORK.md](WORK.md). E1 summary: [E1-seis.md](E1-seis.md).

**Resume here:** read this file top to bottom, run `git status`, `git log -3`, `bash tools/check.sh`, then take the first task in *Next*.

## Baseline

- Game: 7 Days To Die V3.5.0 (b16), Linux native client, Unity Mono, HarmonyX (`Mods/0_TFP_Harmony`). EAC off in trial profile.
- Build: `bash tools/build.sh` (Wine-Mono `mcs.exe` run in the game's Mono via `tools/mono.py`; defaults in `tools/env.sh`, override `GAME_DIR`/`MCS_EXE`). Output: temporary `build/package.*` with `ModInfo.xml` + `HitchcocksBirds.Diagnostics.dll`.
- Offline gate: `bash tools/check.sh` = shell syntax, Python log tests, mod build, C# unit tests (`tests/*.cs` + `src/Core/**`, runner `tests/T.cs`; filter: `bash tools/check.sh --fast Name`). Pure logic goes to `src/Core` (no UnityEngine/game types) so it is testable offline.
- Runtime: `bash tools/trial.sh prototype [--early|--quest] [--flock] [--resume RUN]` in the isolated stage (`docs/E1a.md`). GUI automation and runbook: `tools/gui/README.md`. Stop only the client you started: `pkill -f '^\./7DaysToDie.x86_64'` (in menus use `kill -9` on that PID; a leftover client makes the next trial fail with 'Startup unverified') and your own `ydotoold` PID.
- General path: opt-in `HB_GENERAL=1` (`trial.sh prototype --general`), code in `src/General`, pure logic in `src/Core`.
- E1 fixture (house_burnt_01, flags `--early/--quest/--flock`) is preserved unchanged as regression path.

## Ledger

| ID | Status | Evidence | Commit |
|---|---|---|---|
| E2.1 | PASS | check.sh: syntax OK, Python 22/22, build OK, C# 2/2 | 15e1966 |
| E2.2 | PASS (gate A) | [report](reports/E2.2.md); C# 11/11 | 8a1c030 |
| E2.3 | PASS (gate A; support damage pending) | [report](reports/E2.3.md); C# 25/25 | 149f596 |
| E2.4 | PASS (gate A; tuning open) | [report](reports/E2.4.md); C# 34/34 | 192292b |
| E2.5 | PASS (gate A) | [report](reports/E2.5.md); C# 35/35 | 89a1863 |
| E2.6 | PASS (gate A) | [report](reports/E2.6.md); C# 40/40; reload + restart in game | 27dbbd1 |
| E2.7 | PASS | [report](reports/E2.7.md); 7 POIs, restart/reload/reset/kill; negative class id bug fixed (76ec92f) | 3e84f8a |
| E3.1 | PASS (static) | [report](reports/E3.1.md); event/authority matrix | 0d71be1 |
| E3.2 | PASS (offline), PENDING-RUNTIME | [report](reports/E3.2.md); C# 50/50 | 9d6e99d |
| E3.3 | PASS (offline), PENDING-RUNTIME | [report](reports/E3.3.md); C# 54/54 | 0ebd0b2 |
| E3.4 | BLOCKED (runtime) | session screen locked (no visible game window for GUI automation); aim log for general birds added; [plan](reports/E3.4-plan.md) | 6e2a8f3 |
| E4.1 | PASS (offline), PENDING-RUNTIME | [report](reports/E4.1.md); C# 58/58 | 1d6cf8e |
| E4.2 | PASS (offline), PENDING-RUNTIME | [report](reports/E4.2.md); C# 62/62 | 9956985 |
| E4.3 | PASS (offline), PENDING-RUNTIME, opt-in `--arrival` | [report](reports/E4.3.md); C# 68/68 | 70f1376 |
| E4.4 | PASS (offline), PENDING-RUNTIME, opt-in `--entry` | [report](reports/E4.4.md); C# 72/72 | 5d02f21 |
| E3.4 + E4.5 (pass 1) | PARTIAL: quest/early/rally/clear/alarm/return PASS; E3.3 follow, trader reward, entry not exercised; 2 fixes | [report](reports/E3.4-E4.5-gate.md) | cf5360f |
| E5.1 | PASS (offline) | [report](reports/E5.1.md); `SourceMatrix`, C# 75/75 | 96e1f15 |
| E5.2 | PASS (offline), PENDING-RUNTIME | [report](reports/E5.2.md); tiers + generated XML, C# 79/79 | 7fb4bac |
| E5.3 | PASS (offline), BLOCKED-RUNTIME (desktop locked), opt-in `--sources` | [report](reports/E5.3.md) | adcac61 |
| E5.4 | PASS (offline), PENDING-RUNTIME | [report](reports/E5.4.md); `HitchcocksBirds.cfg`, C# 86/86 | eddc10b |
| E6.1 | PASS (offline, pure) | [report](reports/E6.1.md); scheduler + spawn point, C# 90/90 | 7bdef0e |
| E6.2 | PASS (offline), PENDING-RUNTIME, opt-in `flocks` | [report](reports/E6.2.md); C# 94/94 | ee3dbea |
| E6.3 | PASS (offline), PENDING-RUNTIME, opt-in `scouts` | [report](reports/E6.3.md); C# 98/98 | 53c1f64 |
| E6.4 | BLOCKED-RUNTIME (desktop locked); batched with E5 gate | – | – |
| E7.1 | PASS (offline), PENDING-RUNTIME, opt-in `bloodmoon` | [report](reports/E7.1.md); stage mix from vanilla data | a28b2bf |
| E7.2 | PASS (offline), PENDING-RUNTIME | [report](reports/E7.2.md); generated hand items | a87074e |
| E7.3 | PASS (offline), PENDING-RUNTIME | [report](reports/E7.3.md); C# 101/101 | 367ea84 |
| Gate E5–E7 pass 1 | PARTIAL: config, biome suppress, scout→flock, flock cleanup PASS; Blood Moon/wandering not observed | [report](reports/gate-E5-E7-pass1.md) | 106e6f7 |
| E8.1 | PASS (offline) | [report](reports/E8.1.md); flocks no longer primary-player, C# 104/104 | 638c05d |
| E8.2 | BLOCKED | no dedicated server installed (Steam app 294420); installing/downloading needs owner OK; plus a second client | – |
| E8.3 | PENDING-RUNTIME | profiling needs a game session (baseline vs mod, same seed) | – |
| E8.4 | PASS (offline); kill -9 restart PASS | [report](reports/E8.4.md), [runtime](reports/gate-E5.4-E8.4-pass1.md) | 48ede29 |
| E5.4 runtime | PASS normal start (`--production`); regression in E3.2 scan gate fixed | [report](reports/gate-E5.4-E8.4-pass1.md) | 1bcd97d |
| E9.1 | DEFERRED (optional bonus) | animal conflicts; start only after the core gates pass | – |
| E9.2 | PENDING-RUNTIME | balance playtest needs the runtime backlog first | – |
| E9.3 | RC docs PASS; checklist has PENDING/BLOCKED items | README, [checklist](RELEASE-CHECKLIST.md), `tools/package.sh` (deterministic SHA-256) | (this commit) |

## Follow-up 20.12.2026 (WORK.md R1–R6)

| R | Status | Evidence | Commit |
|---|---|---|---|
| R1 | runtime PASS: town tile + tower 102 New/0 fallback, kill -9 → 45 Kept | [runtime](reports/R3-R4-runtime.md) | 4bc9863+ |
| R2 | PASS (offline) | [report](reports/R1-R2.md); matrix 256 combos | 4bc9863 |
| R3 | PASS: root cause level≤1; vanilla GS2/31/74/501 vs bird GS2/35/247; real block HP; wave-end cleanup | [runtime](reports/R3-R4-runtime.md) | (this commit) |
| R4 | PASS except native wandering (BLOCKED: spawnwandering no horde ×2) | [runtime](reports/R3-R4-runtime.md) | b79d74c+ |
| R5 | PARTIAL: quest flow + real block HP PASS; E3.3 marker BLOCKED (2 attempts, test teleport broke stay-within); trader reward NOT TESTED; peaceful glass PENDING | [runtime](reports/R5-R6-runtime.md) | (this commit) |
| R6 | PASS: p95 perf (load note), enabled=off, uninstall, kill before flush, corrupted file | [runtime](reports/R5-R6-runtime.md) | (this commit) |

## Next

All offline work packages up to E9.3 are done. What remains is runtime work (unlocked desktop, trial profile) and owner decisions:

1. Runtime backlog, one session at a time, from `docs/RELEASE-CHECKLIST.md`:
   - E3.3 marker on a live last bird: leave one bird alive on a fresh quest POI.
   - E4.4/E7.3 entry: put the player behind a 2-high window, then use a closed hut during Blood Moon.
   - Blood Moon at a higher GS without an active flock: `settime 7 21 58`, compare with `stage_mix.py`.
   - `spawnwandering` or quest conversions.
   - E8.3 baseline vs mod with the same seed.
   - `enabled = off` and clean uninstall.
2. Finding to measure (E9.2): wild-flock birds count as zombies in the vanilla caps (`Zom:`), which may hold back Blood Moon or biome spawns while a flock is alive.
3. Owner: E8.2 dedicated server install (Steam app 294420) and a second client; the final mod name/version in ModInfo; release/tag approval; whether to do the optional E9.1.

Runbook: `bash tools/gui/newgame.sh --production` (shipped cfg) or `--general [--arrival --entry --sources --flocks --scouts --bloodmoon]`. Commands: `spawnscouts`, `spawnwandering`, `settime 7 21 58`. Use `debuff god` and `dm` off when director spawns are needed.

## Blockers

- Runtime needs an unlocked desktop (`loginctl show-session <id> -p LockedHint`).
- E3.4 trader-issued quest + reward: trader dialog not automated yet.

Open: E2.3 support-damage runtime check (no automation for targeted block removal); low-perch tuning (E4.5).
