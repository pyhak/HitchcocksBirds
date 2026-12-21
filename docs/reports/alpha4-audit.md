# alpha.4 audit (from 0303dd9)

This is a code audit with offline checks only. No game, GUI automation or dedicated server was started. No balance changes and no new features. The alpha.3 coop ZIP is unchanged.

## 1. Bugs found and fixed

| # | Finding (confirmed in code) | Fix | Commit |
|---|---|---|---|
| P1 | `Arrive.Track`: `hiddenSince` was keyed by bird only. A bird that switched target inherited the hiding time from the previous player, so it could lose a player it had just started chasing almost at once. | `Core.TargetTrack` stores the timer per (bird, target). A new target or a sighting restarts it. There are 5 regression tests. | 9277210 |
| P1 | A dead or disconnected target (a player who left the server) was only skipped. The bird kept a target that no longer existed, which blocked the calm return. | Target not alive or not the same entity in the world → `lost reason=gone` and the target is cleared at once. | 9277210 |
| P1/P5 | One player hidden, another visible: the bird released the hidden player and only found the visible one after vanilla perception ran again. | On a loss, the nearest other player the bird sees within 18 m becomes the target (`switch`). | 9277210 |
| P1 | A calm return flight did not react to a new visible player. During a flight `Arrive` skips vanilla `updateTasks`, so there was no perception at all. | `return` and `nature-return` look for a visible player once a second within 18 m (line of sight). If one is found, they end with `spotted` and give the target back to vanilla AI. | 9277210 |
| P2 | `Track` relied only on "POI slot or nature bird". | `Arrive.Returns` also excludes the vanilla `IsBloodMoon`/`IsHordeZombie` flags and the BloodMoonBirds, NativeWaveBirds and QuestBirds sets (defence in depth). | 9277210 |
| P3 | `Arrive.flights`, `calmSince`, `nextCheck`, `nextTrack`, the track timer, `Entry.states`, `Perceive.calmed`, `Sources.BloodMoonBirds` and `NativeWaveBirds` were not freed when a bird left the world by despawn, chunk unload or outside a wave. A bird unloaded in mid-flight left a flight holding a dead entity reference. | `SpawnBudget.Removed` (`World.RemoveEntity` postfix) clears all of them for every reason. | c992b92 |
| P3 | `Track` and `Rest` wrote a throttle entry for every vulture, including horde birds that never return, so the dictionaries grew with every bird ever seen in the session. | `Track` exits without writing for an untargeted bird. `Rest` checks the slot before writing. | 9277210 |
| P3 | `LootProfile.profiles` was never cleared for despawned birds (for example after a volume reset). | Cleared only on `Despawned`. Unloaded birds keep their saved profile, and dead ones were already removed in `Dying`. | c992b92 |
| P4 | A POI bird and a nature bird could pick the same pole or cell. The nature check only compared nature birds with each other. | A nature bird skips a cell where another bird stands (one 1.6 m bounds query per accepted candidate). A POI slot that takes a cell a nature bird rests on gets it: the nature bird circles and settles elsewhere later, unless a player sees that perch (then `yield skipped`). | 8552a27 |
| P6 | `Perceive.Look` (up to 2 raycasts per near player plus `SetSleeperSight`) ran on every AI tick for every non-passive sleeping POI bird. | Runs at most every 0.25 s per bird and only with a player within 18 m. | c992b92 |
| P6 | Many birds that calm down at once could each start a `FlightPath.Find` in the same frame. | Global budget of 2 path searches a frame, shared by `Rest` and the nature return. The rest retry within a second. | 9277210, 8552a27 |

## 2. Checked and in order

- **Host authority.** Every new path runs only on the host:
  - `Arrive.Tasks` and `Perceive` check `IsRemote`;
  - `LootProfile` checks `Host()`;
  - `Spawner` runs in the server's sleeper volume;
  - `DropBagServer` and `LootBagOpened` return when not on the server.
- **Clear quest birds (P2).** POI birds of an active Clear quest are slotted, so the calm return applies to them, as `Rest` already did since alpha.1. They stay alive and in their slot, so the vanilla Clear count and the `Guidance` last-bird marker (it follows the entity) are unchanged. They sleep again on their perch, where the player finds them. No softlock path was found.
- **QuestEvent birds** (`Sources.QuestBirds`) are not slotted and not nature birds. They never return.
- **Scouts and their flocks** (`Flocks.member`): never return. Flocks prunes its own members.
- **Wandering horde and scout horde** (`NativeWaveBirds`): never return.
- **Blood Moon and giants:**
  - raid birds (`BloodMoonBirds`) never return;
  - while the Blood Moon is active, `Track` does nothing;
  - giants skip scripted entry, and after the wave they keep R3 (despawn when 40 m away and not in view).
- **Player dies during a chase.** The target is dropped (`gone`), then the bird does the calm return after 15 s.
- **Guest disconnects during a chase.** The same.
- **Two players in different POIs.** Perception, notice and track are per bird and per player. Nothing is shared between POIs.
- **Chunk unload and reload.** Transient state is freed. On reload:
  - POI birds come back through the saved slots (E2.6);
  - nature sleepers are restored (`Restore`);
  - a bird saved awake in mid-air flies back after 15 s calm.
- **World saved during a flight.** The bird is saved awake at its flight position. After loading, `Rest` sends it back.
- **alpha.2 and alpha.3 saves.**
  - Flight, track, nature and entry state live in memory only.
  - New entity classes, loot lists and groups are additions only.
  - Bags dropped in alpha.3 carry an `hbBirdZPack*` `OverrideLootList`, which still exists in alpha.4.
- **Loot bag drop happens once.**
  - `dropItemOnDeath` runs once per death.
  - `Dying` takes the profile and removes it.
  - `DropBagServer` runs only on the server.
  - The lend/return of `lootDrops` happens synchronously on the main thread.
- **Antibiotics are not rolled twice.**
  - A bag's loot is generated once (`LootBagOpened` returns when `Touched` or not empty).
  - `unique_items` allows at most one medicine group per bag.
  - The bag's list is set once, at drop.
- **Giants: size and HP.**
  - `SizeScale` and `HealthMax` come from the mod's `entityclasses.xml`, which every player has from the same ZIP.
  - Damage is resolved on the host.
- **Performance estimate (100–200 birds, 4–8 players).**
  - Per AI tick per bird: a few dictionary lookups and `Nearest` over the players (≤ 8 distances), with no allocations.
  - Raycasts:
    - `Look`: ≤ 4/s per sleeping bird with a player within 18 m;
    - `Track`: 2/s per chasing POI or nature bird;
    - return flights: 1/s.
  - Path searches: ≤ 2 a frame.
  - Pole scan: the name test is cached per block type.
  - Nature pole search: 441 columns per placement or settle attempt. It is rare: per biome spawn and every 45–135 s per circling bird.
  - Perch scan: bounded at `ScanCellsPerStep`.

## 3. Remaining risks

- **Loot profile file growth.** On loading a save, profiles of birds that will never return (old IDs after a POI respawn) stay in the file until that bird despawns in a later session. That is one short line per bird. Pruning would need all chunks loaded.
- **Pole conflict in view.** A POI slot can still share a perch with a nature bird when a player sees that perch at allocation time (`yield skipped`). This is rare, because POI allocation prefers hidden perches.
- **Return-flight interruption ignores stealth.** It uses line of sight within 18 m regardless of light: a flying bird spots a crouching player in the dark if there is a clear line.
- **Abundance above 100 %.** The medicine cabinet and bird bags pick their vanilla group only once (alpha.3 `unique_items`), while vanilla would pick it again.
- **Not runtime-tested.** Everything above was checked in code, by unit tests (C# 145/145) and by the offline balance test. Nothing was measured in the game.

## 4. Situations to check in the game

1. Hide behind a corner and crouch. About 12 s later `[HB.E4.3] lost id=… hidden=12s`, then `return start` and `return landed … sleeping=True`.
2. Two players: one hides, the other stays in view. `switch id=… from=A to=B`, and the bird keeps attacking B.
3. A guest leaves during a chase. `lost … reason=gone`, then the bird returns to its perch.
4. A player dies during a chase. `lost … reason=gone`.
5. Walk into view of a bird during its return flight. `return end … reason=spotted player=…`, and the bird attacks.
6. Crouch in view. No `lost`; the bird keeps attacking.
7. Blood Moon, wandering horde, scout flock: no `lost`, `switch` or `return` lines for those birds.
8. Active Clear quest: lose a bird, it sleeps again. The marker still leads to the last bird, and the quest completes.
9. Poles near a POI with nature birds around: no two birds on the same post. `[HB.E6.5] yield` may appear in the log.
10. A long session in a town (100+ birds): the FPS line in the log stays steady.
11. Load an alpha.2 or alpha.3 save with alpha.4.

## 5. alpha.3 → alpha.4

- The hidden-target timer is per bird and target, so a target switch no longer inherits hiding time.
- A dead or disconnected target is dropped at once.
- After a loss, the bird switches to another visible player instead of releasing.
- A calm return flight is interrupted by a visible player.
- Defensive exclusion of horde, raid, quest and flock birds from the calm return.
- Per-bird transient state is freed when a bird leaves the world. Loot profiles of despawned birds are dropped.
- One bird per perch across POI and nature birds.
- Sight check throttled to 4/s per bird, and at most 2 flight-path searches a frame.
- No balance, content, XML or cfg changes.
