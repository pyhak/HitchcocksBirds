# Blood Moon giants — first co-op candidate

Base 28d979b, game target V3.5.0 b16. This changes game XML and the DLL. Build a fresh package for every player. Keep alpha.2 for rollback and use a separate test world.

## Rules

When Blood Moon conversion is enabled, the first eligible zombie conversion per vanilla party instance can become one giant. The host uses partySpawner.partyLevel. The factory marks the allowance used after creation. Multiple waves for the same party share it. A recreated party (including a restart) has its own allowance. No extra spawn, player-level roll or extra bag roll. The two classes extend the radiated vulture and inherit its ranged attack and XP. Normal POI sleepers, scouts, biome spawns and wandering birds are unchanged.

| Setting | Default party GS | Class | Scale relative to ordinary vulture | HP |
|---|---:|---|---:|---:|
| TitanStage | 80 | hbVultureTitan | 3x | 600 |
| BehemothStage | 250 | hbVultureBehemoth | 5x | 1500 |

Behemoth has priority. Zero disables a variant. Add both settings with value 0 to disable both. No scripted traversal through one-cell windows for giants. The game still controls ordinary movement and attacks. Runtime collision, actual size, aim and synchronicity need verification.

## Review and validation

The preceding street visibility change checks sleeping POI birds at 18 m with a head or chest sightline and a light-dependent disturbance check. Its reported 7 m street wake is one observation. Spectators could activate the passive gate, which previously measured feet instead of heads. Both are adjusted here. This does not change gunshot detection.

Python generator suite 8/8 on synthetic XML. The current review workspace has no game assemblies or C# compiler. Local agent should run bash tools/check.sh once, inspect generated SizeScale and health, then bash tools/package.sh --coop 0.1.0-alpha.3. Keep the existing alpha.2 ZIP intact. No public release.

Claude runtime pass: use isolated trial profiles. Check an ordinary street approach, a wall, dark stealth and spectator only. At player level 2+ trigger a Blood Moon with TitanStage=1 and BehemothStage=0, then a different party with BehemothStage=1. Verify [HB.E6.7] giant, one per party, model size vs standard, ground clearance, hit registration on body and wings, projectile origin, kill/loot and cleanup. Restore defaults before sharing. Check host and guest see the same size, appearance and damage. If unsafe, disable via both stage keys and record the failing case.
