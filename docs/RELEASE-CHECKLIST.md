# Release candidate checklist (E9.3)

Status per item: PASS / FAIL / BLOCKED / PENDING. No publishing or tagging without owner approval.

| Item | Status | Evidence |
|---|---|---|
| Reproducible package + checksums (`tools/package.sh`) | PASS | own files only; XML generated from installed data at build |
| No game originals, decompiled code, logs, saves or secrets in the repo | PASS | `git ls-files` = src, tests, tools, docs, ModInfo.xml, cfg, csproj |
| Offline gate (`tools/check.sh`) | PASS | C# 116/116 (incl. 256-combination module matrix), Python tests, build |
| Gate A – POI identity, perches, persistence (E2.7) | PASS | reports/E2.7.md |
| E3 quest lifecycle (early, rally, Clear) | PASS (partial) | reports/E3.4-E4.5-gate.md, reports/R5-R6-runtime.md; trader-issued quest + reward NOT TESTED (owner playtest) |
| E3.3 last-bird marker following | BLOCKED (2 attempts) | reports/R5-R6-runtime.md: stay-within failed by test teleport; runbook fixed |
| Gate B – perception, alarm, arrival, return | PASS (partial) | reports/E3.4-E4.5-gate.md; peaceful glass entry PENDING (structure entry PASS) |
| E5 sources: biome suppression | PASS | reports/gate-E5-E7-pass1.md |
| E5 sources: wandering/quest/event conversion | BLOCKED | `spawnwandering` produced no horde ×2 (CanSpawn allowed); module stays off |
| E5.4 normal start from cfg | PASS | reports/gate-E5.4-E8.4-pass1.md |
| Gate C – scouts → flock, cleanup | PASS (partial) | reports/gate-E5-E7-pass1.md |
| Gate D – Blood Moon conversion and base attack | PASS | reports/R3-R4-runtime.md: cause was player level ≤1; GS2/35/247 converted; real block HP; wave-end despawn |
| E8.2 dedicated server | BLOCKED | no server install; needs owner OK + second client |
| E8.3 profiling baseline vs mod | PASS (with note) | reports/R5-R6-runtime.md: p95 14.2 → 17.5–18.5 ms, load differs (+70 early birds) |
| E8.4 abrupt exit / restart | PASS | 61/61 Kept; before flush 45 Kept + 2 New; corrupted main → backup, `.corrupt` kept |
| E8.4 disable/re-enable, clean uninstall | PASS | `enabled=off` and `--uninstalled` on a mod save: 0 exceptions |
| EAC | N/A | requires EAC off (Harmony DLL) |
| R1 exterior invariant (town tile + tower, kill -9) | PASS | reports/R3-R4-runtime.md: 102 New, 0 fallback |
| R2 independent modules, per-module fail-closed | PASS | reports/R1-R2.md |
| R4 custom waves wait for Blood Moon / native wave / own budget | PASS (native part offline) | reports/R3-R4-runtime.md |
| Versioned package name / ModInfo version bump | PENDING owner | ModInfo still `HitchcocksBirdsDiagnostics 0.1.0` |
