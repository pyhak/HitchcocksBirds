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

## Alpha package (WORK.md 20.12.2026, after 09050e5)

| Step | Status | Evidence | Commit |
|---|---|---|---|
| 1 Name + package | PASS: `Hitchcock's Birds`, ID `HitchcocksBirds` 0.1.0, `build/HitchcocksBirds-0.1.0-alpha.1.zip` reproducible (SHA-256 identical over 2 builds), trial `--zip` loaded exactly it (`Loaded Mod: HitchcocksBirds (0.1.0)`), old-ID guard | README | cf822b5 |
| 2 R1 last resort | PASS: checked column top → outside cell → vanilla-false defer; runtime Air 9, defer 0 created, resume 6 New | [report](reports/A2-R1-last-resort.md) | (this commit) |
| 3 Performance | PASS: per-volume EarlyRadius (default 80); p95 80→19 ms, 50→16–17 ms, vanilla 14 ms, vanilla+85 awake zombies 37–41 ms; 50 not default until a visual check | [report](reports/A3-perf.md) | 71ce383 |
| 4 R5 + hordes | PARTIAL: Clear at 0–12 blocks with an active quest PASS (7 roof birds shot from outside, `ClearSleepers=True ReturnToNPC=True`); Blood Moon vomit **shots** logged, vomit impact not seen; maxAlive 77–84 vs 8–17 actual spawns; E3.3 marker BLOCKED ×3 (point ≠ volume centre, fix in code); glass entry at normal time and natural wandering horde NOT RUN | [report](reports/A4-A5-runtime.md) | (this commit) |
| Alpha priority: wandering zombies | PASS: profile in log + tooltip; `[HB.SRC]` census; real native horde converted (4 birds, 0 humanoid); biome day/night + street 0 humanoid; `spawnwandering` needs `h`; town Zom ≥ 64 blocks vanilla hordes | [report](reports/A6-wandering-E6.6-eggs.md) | (this commit) |
| E3.3 marker | PASS: marker on the live bird, 59 follow moves | [report](reports/A6-wandering-E6.6-eggs.md) | (this commit) |
| E6.6 scout cry | PASS: one cry, no vanilla screamer, flock 16; direction by ear = owner | [report](reports/A6-wandering-E6.6-eggs.md) | 96f26ae |
| Raw eggs | PASS: Dysentery 75% on the card, dysentery after 4 eggs | [report](reports/A6-wandering-E6.6-eggs.md) | 96f26ae |
| 5 Test profile | PASS: `profiles/all-birds-test.cfg` (all 7 modules) and `profiles/conservative.cfg` (= shipped) in the ZIP; `trial.sh --cfg`; combined run in 4 new worlds, 0 config errors; owner sheet `docs/ALPHA-TEST.md` | [report](reports/A4-A5-runtime.md) | (this commit) |

## E6.5–E6.7 handoff supplement

| ID | Status | Evidence |
|---|---|---|
| E6.5 tree models ([#2](https://github.com/pyhak/HitchcocksBirds/issues/2)) | PARTIAL | [model audit and trials](reports/E6.5-tree-models.md). Real decoration positions and mesh bounds verified. Final branch geometry and saved-support validation build, BranchSurfaceTests 2/2. Visual placement, support loss, hop and other runtime checks pending. |
| E6.6 spawn budget ([#3](https://github.com/pyhak/HitchcocksBirds/issues/3)) | PARTIAL runtime | [audit and trial](reports/E6.6-spawn-budget.md): raw 87 / active 2, biome spawn and same-ID wake verified, quest role 7 and Clear→Return verified. Town horde target selection blocked twice, live marker pending. |
| E6.7 Blood Moon ([#4](https://github.com/pyhak/HitchcocksBirds/issues/4)) | PARTIAL | [audit](reports/E6.7-blood-moon-audit.md). Historical stage 77/84, party cap 8 confirmed from IL and logs. Party assignment and ranged HP telemetry build. Actual new projectile HP loss, sheltered player threat and cleanup pending Claude runtime. |
| Final offline regression ([#5](https://github.com/pyhak/HitchcocksBirds/issues/5)) | PASS | `bash tools/check.sh`: shell syntax, Python, mod build, C# 129/129. Runtime aggregate gate pending at owner's instruction. |
| Alpha.2 package | PASS (build) | `bash tools/package.sh 0.1.0-alpha.2` twice produced identical SHA-256 `cd00dd36634a1f8bcc370f0a3d862b2457e6ae2bfcb0e5d1759fcc40194c3957`. Seven expected mod files, no game originals. Exact ZIP awaits runtime verification. |

## Co-op alpha (WORK.md 20.12.2026, MP1–MP4 + E5.5 + E10.2)

ZIP: `build/HitchcocksBirds-0.1.0-alpha.2-coop.zip`, SHA-256 `21007a977c8f5ebe10ed4e3b8e2950aa76efdae97b3c4c2c6225ec476d849fe1` (identical over two builds; `bash tools/package.sh --coop 0.1.0-alpha.2`). Normal alpha.2 ZIP unchanged (`cd00dd36…`). Guide: [COOP.md](COOP.md).

| Item | Status | Evidence |
|---|---|---|
| MP1 one ZIP | PASS | cfg = all-birds (7 modules incl. `scouts = on`), clean unzip, all XML parse, DLL without local paths, menu PNG = git blob 6f5f15a5; isolated host trial loaded exactly this ZIP, `[HB] config … profile=all-birds … errors=0` |
| MP2 audit | PASS (static) + fixes | host-only guards confirmed; fixed: tree support no longer depends on host-camera models, client never writes POI file, Guidance cleanup, disconnected raid target, calmed reset. Documented: guest marker, guest quest before rally (stale journal on host), sound sync unverified |
| MP3 COOP.md | PASS | Linux/Windows install, EAC off, host Server tab names from the installed build (Server Enabled/Visibility/EAC Protected/Crossplay/Game Password/Max Players), Join a Game → Friends / Connect to IP, log check, back to normal play |
| MP4 two players | PENDING (owner + friends) | no second client here; checklist in COOP.md / WORK.md MP4 |
| E10.2 main menu | PASS (host) | screenshots: first main menu and return from world show the picture, buttons readable, also on Play Game sub-pages; friend's client PENDING |
| E6.6 scout cry | PASS (SP, earlier) | `scout cry … sound=zombiefemalescoutalert`; host→guest audibility PENDING |
| E5.5 loot bags | PASS (forced roll, host) | `death id=185 original=zombieBusinessMan baseProb=0.04` → `bag=EntityLootContainerRegular`; 4/4 forced bags (Burnt, SteveCrawler, Janitor); snake-origin POI bird baseProb 0; profile file reloaded (`load profiles=74`). Not forced: natural 4% roll, saved-entity death after reload, guest-kill bag visibility PENDING |
| Overcast sky (owner request) | PASS (host) | `Config/biomes.xml`: all 54 biome weathers CloudThickness 85–100, rest vanilla; screenshots day 2 12:21 and day 3 09:10 fully overcast; first minutes of a new world still clear while vanilla weather blends |
| E4.1b outside approach wakes POI birds | PASS (host) | Cause: vanilla keeps POI sleepers passive until their volume is touched (player inside), and a sleeping vulture sees only 14 m in the half-space it faces, aimed at the player's feet. Fix: a player within 18 m makes the bird active; POI birds get 360° / 18 m sleeper sight, line of sight also to head/chest; light/stealth stay vanilla. Runtime: survivor_site_08 from the east street, outside the POI, birds woke and attacked at ~7 m (alarm woke neighbours) |
| Giants (Titan/Behemoth) alpha.3 | PASS (host) except Behemoth attack | One giant per Blood Moon party; size, flight and hitbox measured; Titan ranged and melee attack measured; Behemoth attack and guest view PENDING; [report](reports/giants.md) |
| 49b8507 roof entry + damage 30 | PASS (host) | Daytime roof breach by POI birds at 30/hit; Blood Moon entry 8 through |
| alpha.3 review (0086576, 49b8507, a8fb6f1) | PASS (offline) | Fix: a hidden player is now lost. Vanilla sleeper vultures never tire (`battleFatigueSeconds` = MaxValue). A POI or nature bird without line of sight to the player's head for 12 s drops the target, then Rest/Nature fly it back after 15 s calm. Excluded: Blood Moon, horde/raid/quest birds and entries under way. A crouching player in view keeps the aggro. Fix: utility pole top `woodPillar50UtilityTop`. V3.5 prefabs build poles from woodPillar50 + woodPoleUtilitySupport (81 prefabs) + UtilityTop (14); `telephonePoleV1` is a one-cell model and is never used. Fix: pole name test cached per block type in the perch scan. Host only. Nature/flight state is in memory, so alpha.2 saves load unchanged. Runtime PENDING (owner + friends) |
| alpha.3 honey | PASS (offline) | `Config/gameevents.xml`: stump (`treeStump`, `treeStumpPOI`) event roll 20→65 %; bee roll 50→15.3846 keeps bees at 10 %; still 1 jar. `Config/loot.xml`: medicineCabinet count 2 + unique_items + first force_prob honey p=0.2254 gives 40 % honey and still exactly one vanilla pick. Trees, perks and honey effect unchanged. `tools/test_balance.py` checks the installed XML and simulates the V3.5 spawn rules |
| alpha.3 bird bag antibiotics | PASS (offline) | Only bags dropped by birds (LootProfile lend) get `OverrideLootList` hbBirdZPack*: vanilla groupZpack* once, plus one extra roll for at most one item. Yellow (Reg/Nurse/Lab/Utility/Soldier/Thug) 15 % herbal + 5 % antibiotics; blue (Strong) 20 + 10; red (Boss) 20 + 20. Plague/gold stays vanilla. Drop chance, game stage, loot quality template, killer perks and host authority unchanged. The list is saved with the bag |
| alpha.4 audit (P1–P6) | PASS (offline) | Target timer per (bird, target), gone target dropped, switch to a visible player, calm return interrupted by a visible player, defensive exclusion of wave/raid/quest/flock birds, per-bird state freed on RemoveEntity, one bird per perch across POI and nature, sight check ≤ 4/s, ≤ 2 path searches a frame. C# 145/145. Runtime PENDING; [report](reports/alpha4-audit.md) |
| alpha.5 slingshot | PASS (host), guest play PENDING | Branch `feat/hb-kada`. Item, model, headshots, silent kill, cancel, recipe and starter items seen in the game; guest damage package processed twice gives one hit; [report](reports/kada-implementation.md), [KADA](KADA.md) |
| alpha.5 backpack 63 | PASS (offline); 90-slot build of the same patches PASS (host) | 63 slots, 45 free, death bag 136; [BACKPACK](BACKPACK.md) |
| 7daystodiemods.com GitHub Sync | FILE ON MAIN, first sync PENDING | `.7daystodiemods` in the root of `main` (a03ddf1), nothing else merged; [release notes for maintainers](RELEASE-CHECKLIST.md#automatic-synchronization-with-7daystodiemodscom) |
| Dropped slingshot error (after alpha.6) | FIXED, PASS (host), second player PENDING | `NullReferenceException` in `EntityItem.VisiblityCheck` every tick while a slingshot lay near. Vanilla bow renderers are now hidden, not destroyed; all three slingshots dropped, collected, stored and reloaded with 0 exceptions; [report](reports/kada-drop-fix.md). Released in `v0.1.0-alpha.7-coop` |
| alpha.6 Hunter, Tactical, iron and steel balls | PASS (host), guest play PENDING | Branch `feat/hb-kada-tiers`. Models, ammo wheel, damage, unlocks at bows 21 and 36, forged guest damage cut in the game; [report](reports/alpha6-kada.md), [KADA](KADA.md) |
| Null sorter of sleeping birds (alpha.8) | FIXED, PASS (offline), co-op play PENDING | `ArgumentException: At least one object must implement IComparable` in `EntityVulture.updateTasks` every tick when two players are near a bird that the mod put to sleep: vanilla creates the sorter only in `SetSleeper`. `Perceive.CalmTick` now creates it |
| Slingshot info window and quality 1 to 6 (alpha.8) | PASS (offline and isolated dedicated server), look and guest play PENDING | Damage, durability, recipe cost, 0 mod slots and old items read as quality 1 were measured in the engine; the host's guest damage ceiling uses the weapon's quality; [KADA](KADA.md) |
| E6.5 tree polish | ON HOLD | scale-aware branch filter + settle retry committed (b70baf6); reject counters (db0bc23) |

## Next

1. **Claude runtime handoff:** the owner requested no further Codex game launches. Follow [ALPHA-TEST.md](ALPHA-TEST.md) with the exact alpha.2 ZIP, limit each failed scenario to two attempts and record actual evidence. All Codex-started game and input processes stopped.
2. Complete E6.5 visual tree placement, E6.7 ranged block HP and sheltered-player threat, and the final live marker/scout/egg/horde regression.
3. After any further changes, run the full offline gate, rebuild a reproducible alpha ZIP, update issues and push `feat/hb-roadmap` only.
4. **Owner:** trader Clear and Fetch+Clear with reward, scout cry direction by ear (`docs/ALPHA-TEST.md`).
5. **Later (R7):** dedicated server, animal fights. E10 after the SP base checks.

**Runbook additions:**
- Wandering horde: `spawnwandering h` (without `h` it only prints help). The town gate now uses the active count and `FindTargets` can still defer an event independently.
- Blood Moon: `giveselfxp 20000` first; vanilla does not target a level-1 player.
- `--perf` logs `[HB.PERF]` frame percentiles.
- `--config "key=value;…"` overrides cfg keys.
- `--resume RUN --uninstalled` tests removal.
- If `resume.sh` stops at the main menu, click Play/Continue/Start manually: `c 88 270`, `c 591 19`, `c 583 511`, then `c 480 222`.

## Blockers

- Runtime needs an unlocked desktop (`loginctl show-session <id> -p LockedHint`).
- E3.4 trader-issued quest + reward: trader dialog not automated yet.

Open: E2.3 support-damage runtime check (no automation for targeted block removal); low-perch tuning (E4.5).
