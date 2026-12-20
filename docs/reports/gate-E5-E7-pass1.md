# Runtime pass 1 for E5–E7 (gates C/D partial)

One session: `newgame.sh --general --sources --flocks --scouts --bloodmoon --arrival --entry` (trial profile, b16). Raw logs stay outside the repo.

| Check | Result |
|---|---|
| E5.4 config load | PASS: `[HB] config source=file+env … errors=0`. The shipped cfg was found via `Mod.Path`. |
| Generated XML (E5.2/E7.2) accepted | PASS (indirect): no XML/patch errors at load. `hbVulture*` spawns not observed (GS 2). |
| E5.3 routes installed | PASS: `ready routes=9 creators=5` |
| E5.3 biome suppression | PASS: night `zombieDarlene` suppressed through the vanilla none path. No humanoid zombie appeared near the player. |
| E5.3 wandering (`spawnwandering`) | NOT OBSERVED: the command printed nothing and no route spawn happened in the window |
| E6.3 scout | PASS: `spawnscouts` → scout bird circled for 20 s → `scout called flock size=15` |
| E6.1/E6.2 flock | PARTIAL: wave of 15 spawned 70–110 m behind the player, outside POIs. Despawned safely after 302 s (`wave=1 ended`). Crossing not seen on screen. |
| E7.1 Blood Moon | NOT OBSERVED: Blood Moon started (party of 1, GS 2), but vanilla spawned no enemies at all (`Zom: 1`), even after removing god mode and dm. So the conversion was not exercised. Cause still open: start area, GS 2 party, or the cap below. |
| Invariants | violations=0, fallbacks=0, no HB warnings or errors |

**Finding (balance/E9):** during the wave the engine counted the 15 flock birds as zombies (`Zom: 16`). While they were alive, other director spawns (biome and Blood Moon) may be held back by vanilla caps. Options for later: exclude wild-flock birds from enemy caps, or keep the flock cap low during Blood Moon. No change yet; this needs a measured comparison.

**Next runtime items:** Blood Moon on a later day/higher GS without the flock active; wandering horde trigger; E3.3 bird-follow marker; E4.4 glass entry; E7.3 structure attack; E5.4 normal start without trial env and clean uninstall.
