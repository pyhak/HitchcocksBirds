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

## Runtime pass (Claude, isolated trial, 21.12.2026)

Package `0.1.0-alpha.3-coop` (with 49b8507 and a8fb6f1). Trial overrides only via `HB_CONFIG="TitanStage=1;BehemothStage=0"`. The shipped cfg keeps the defaults (80 / 250, commented).

| Check | Result |
|---|---|
| Build | `tools/check.sh`: Python OK and C# 140/140. Fixed a profile-test failure: the test profile set `TitanStage`/`BehemothStage` actively and the shipped cfg did not, so all three cfgs now carry them as commented defaults. Generated `hbVultureTitan` SizeScale 2.1 / HP 600 and `hbVultureBehemoth` SizeScale 3.5 / HP 1500 (vulture 0.7 × 3 / × 5). |
| One giant per party | PASS. Blood Moon at party gs 247 created `[HB.E6.7] giant=hbVultureTitan` once. The other 7 wave slots were normal tiers in both runs. |
| Size and flight | PASS. Titan and Behemoth (spawned in daylight with `spawnentityat`) fly and circle normally. Side by side with a normal vulture they are clearly larger. No ground or roof clipping was seen. |
| Hitbox | PASS. Pistol hits registered: Titan was killed in 2 shots and Behemoth in 3–4 (`killed by pyhak`). |
| Attack | Titan PASS: in the Blood Moon it shot vomit (block HP loss on asphalt and wall blocks) and made melee hits on the sheltered player inside Owens Residence (god mode, so no HP loss). Behemoth: no attack was seen during 25 s outside the Blood Moon. It circled high (~28 m) with no target. PENDING: Behemoth in a real party at gs ≥ 250. |
| Wave end | 1 bird was despawned by `wave over` within 40 s. The Titan stayed by the player and kept fighting, which matches R3 (birds within 40 m or in view are kept). |
| Host/guest same size | PENDING (MP4 with friends). |

49b8507 checks on the same run:

| Check | Result |
|---|---|
| Roof entry (daytime, POI birds) | PASS. survivor_site_08: the birds woke from the street. Player sheltered under their roof. Two birds planned `structure=` on a corrugated roof plate and broke it at `dmg=30` per hit (44→14→air, 100→70→40→10→air), then went `through` and `inside`. A third went through a 1-HP deco opening. |
| Blood Moon structure/window entry | PASS. 8 `through` in about 2 minutes at Owens Residence. Siege hit damage varied by block (32–204). |
| Giants and entry | Giants skip the scripted one-cell entry by design. The Titan's vanilla vomit still damages blocks. |

Screenshots are outside the repo, in `~/dev/hb-shots/alpha3-giants/`: titan, behemoth, giant-vs-normal, titan-bloodmoon and roof-entry.
