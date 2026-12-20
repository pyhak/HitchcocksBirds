# Runtime pass: production start (E5.4) and abrupt exit (E8.4)

Session in a trial profile with `trial.sh prototype --production`. That mode is new: it sets no module variables, so the shipped `HitchcocksBirds.cfg` decides.

| Check | Result |
|---|---|
| Normal start without module flags | PASS: `[HB] config source=file enabled=on modules=general off=arrival,entry,sources,flocks,scouts,bloodmoon errors=0`, `[HB.E2.5] ready` |
| **Regression found and fixed** | The early-population scan gate from cf5360f made E3.2 wait for a perch scan. That scan only advanced inside vanilla `UpdateSpawn`, so nothing happened before a touch (first production session: 0 scans, 0 requests). Fix: `Spawner.FrameTick` (scan + persistence, once per frame) is also driven from the E3.2 volume tick. After the fix: 11 scans, 47 early requests, 61 birds. |
| Abrupt exit (`kill -9` after the 5 s flush) → resume | PASS: `load source=main slots=61 contexts=8`, 61/61 `alloc=Kept`, violations=0, fallbacks=0 |
| Frame sample with 61 birds + 8 POI contexts | FPS ≈ 75 at heap 1.9 GB, Zom 65 / Ent 67. This is a sample, not the E8.3 baseline comparison. |

**Still open:** `enabled = off` / re-enable needs a package variant with an edited cfg (next pass); clean uninstall; the E8.3 baseline vs mod comparison with the same seed.
