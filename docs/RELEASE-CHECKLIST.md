# Release candidate checklist (E9.3)

Status per item: PASS / FAIL / BLOCKED / PENDING. No publishing or tagging without owner approval.

| Item | Status | Evidence |
|---|---|---|
| Reproducible package + checksums (`tools/package.sh`) | PASS | own files only; XML generated from installed data at build |
| No game originals, decompiled code, logs, saves or secrets in the repo | PASS | `git ls-files` = src, tests, tools, docs, ModInfo.xml, cfg, csproj |
| Offline gate (`tools/check.sh`) | PASS | C# 107/107, Python tests, build |
| Gate A – POI identity, perches, persistence (E2.7) | PASS | reports/E2.7.md |
| E3 quest lifecycle (early, rally, Clear) | PASS (partial) | reports/E3.4-E4.5-gate.md; trader reward NOT TESTED |
| E3.3 last-bird marker following | PENDING | not exercised with a live bird |
| Gate B – perception, alarm, arrival, return | PASS (partial) | reports/E3.4-E4.5-gate.md; entry not exercised |
| E5 sources: biome suppression | PASS | reports/gate-E5-E7-pass1.md |
| E5 sources: wandering/quest/event conversion | PENDING | not observed |
| E5.4 normal start from cfg | PASS | reports/gate-E5.4-E8.4-pass1.md |
| Gate C – scouts → flock, cleanup | PASS (partial) | reports/gate-E5-E7-pass1.md |
| Gate D – Blood Moon conversion and base attack | PENDING | vanilla spawned no enemies in the GS 2 sample |
| E8.2 dedicated server | BLOCKED | no server install; needs owner OK + second client |
| E8.3 profiling baseline vs mod | PENDING | one FPS sample only |
| E8.4 abrupt exit / restart | PASS | 61/61 Kept after kill -9 |
| E8.4 disable/re-enable, clean uninstall | PENDING | |
| EAC | N/A | requires EAC off (Harmony DLL) |
| Versioned package name / ModInfo version bump | PENDING owner | ModInfo still `HitchcocksBirdsDiagnostics 0.1.0` |
