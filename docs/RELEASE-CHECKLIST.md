# Release candidate checklist (E9.3)

Status per item: PASS / FAIL / BLOCKED / PENDING. No publishing or tagging without owner approval.

| Item | Status | Evidence |
|---|---|---|
| Reproducible package + checksums (`tools/package.sh`) | PASS | own files only; XML generated from installed data at build |
| No game originals, decompiled code, logs, saves or secrets in the repo | PASS | `git ls-files` = src, tests, tools, docs, ModInfo.xml, cfg, csproj |
| Offline gate (`tools/check.sh`) | PASS | C# 129/129 (incl. 256-combination module matrix), Python tests, build |
| Gate A – POI identity, perches, persistence (E2.7) | PASS | reports/E2.7.md |
| E3 quest lifecycle (early, rally, Clear) | PASS (partial) | reports/E3.4-E4.5-gate.md, reports/R5-R6-runtime.md; trader-issued quest + reward NOT TESTED (owner playtest) |
| E3.3 last-bird marker following | PASS | reports/A6-wandering-E6.6-eggs.md: marker on the live bird, 59 follow moves |
| Gate B – perception, alarm, arrival, return | PASS (partial) | reports/E3.4-E4.5-gate.md; peaceful glass entry PENDING (structure entry PASS) |
| E5 sources: biome conversion | PASS (conversion) | reports/E6.5-nature-pass1.md, reports/E6.6-spawn-budget.md |
| E6.5 solid tree-branch perches | PARTIAL | reports/E6.5-tree-models.md, final visual and saved-support test pending |
| E6.6 active population budget | PARTIAL | reports/E6.6-spawn-budget.md, raw 87 vs active 2, quest role and Clear verified, town horde target selection deferred twice |
| E6.7 Blood Moon cap | PASS (cause) | reports/E6.7-blood-moon-audit.md, party cap 8 at stage 77/84 |
| E5 sources: wandering horde conversion | PASS | reports/A6-wandering-E6.6-eggs.md: `spawnwandering h`, 4 horde zombies → birds, 0 humanoid; quest/event/territorial not triggered |
| E5.4 normal start from cfg | PASS | reports/gate-E5.4-E8.4-pass1.md |
| Gate C – scouts → flock, cleanup | PASS (partial) | reports/gate-E5-E7-pass1.md |
| Gate D – Blood Moon conversion and base attack | PASS | reports/R3-R4-runtime.md: cause was player level ≤1; GS2/35/247 converted; real block HP; wave-end despawn |
| Blood Moon ranged birds | PARTIAL | reports/E6.7-blood-moon-audit.md, shots logged earlier, new real projectile HP telemetry pending runtime |
| Clear with active quest from outside (0–12 blocks) | PASS | reports/A4-A5-runtime.md: 7 roof birds shot from outside, ClearSleepers=True |
| All-birds test profile in package | PASS | profiles/all-birds-test.cfg, 4 new worlds, config errors=0 |
| Natural wandering horde as birds | PASS (console-started native horde) | reports/A6-wandering-E6.6-eggs.md; owner saw humanoids most likely with the conservative cfg (sources off) |
| E6.6 scout cry | PASS (direction by ear = owner) | reports/A6-wandering-E6.6-eggs.md |
| Raw eggs 75% dysentery | PASS | reports/A6-wandering-E6.6-eggs.md |
| E8.2 dedicated server | BLOCKED | no server install; needs owner OK + second client |
| E8.3 profiling baseline vs mod | PASS (with note) | reports/R5-R6-runtime.md: p95 14.2 → 17.5–18.5 ms, load differs (+70 early birds) |
| E8.4 abrupt exit / restart | PASS | 61/61 Kept; before flush 45 Kept + 2 New; corrupted main → backup, `.corrupt` kept |
| E8.4 disable/re-enable, clean uninstall | PASS | `enabled=off` and `--uninstalled` on a mod save: 0 exceptions |
| EAC | N/A | requires EAC off (Harmony DLL) |
| R1 exterior invariant (town tile + tower, kill -9) | PASS | reports/R3-R4-runtime.md: 102 New, 0 fallback |
| R2 independent modules, per-module fail-closed | PASS | reports/R1-R2.md |
| R4 custom waves wait for Blood Moon / native wave / own budget | PASS (native part offline) | reports/R3-R4-runtime.md |
| Versioned package name / ModInfo version bump | PASS | `HitchcocksBirds 0.1.0`, `HitchcocksBirds-0.1.0-alpha.2.zip` (PROGRESS.md for SHA-256) |

## Automatic synchronization with 7daystodiemods.com

The mod page on [7daystodiemods.com](https://7daystodiemods.com) is set up to synchronize automatically with this repository through the site's GitHub Sync.

- The file `.7daystodiemods` in the root of the public `main` branch holds the site's code for this mod. Do not edit, rename or delete it, and keep it when `main` is merged or rewritten.
- Treat everything published on GitHub as public on the mod site too: check the package, SHA-256 and release text before publishing a release.
- After each release, open the mod page and check the version, the text and that the download is the `…-coop.zip`. Our releases are marked as pre-releases; whether the site picks those up has not been confirmed yet.
