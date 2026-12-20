# Hitchcock's Birds 0.1.0-alpha.2 – owner playtest sheet

Local single-player alpha. Not published. Use a **new world** and back up `Saves/` first.

## Install
1. Build the package: `bash tools/package.sh 0.1.0-alpha.2`. This creates `build/HitchcocksBirds-0.1.0-alpha.2.zip` and prints its SHA-256.
2. Unpack it into your user `Mods/` folder, so that the mod sits at `Mods/HitchcocksBirds/`. If an old `Mods/HitchcocksBirdsDiagnostics/` folder exists, delete it.
3. Start the game with EAC off.

## Profiles (copy one over `Mods/HitchcocksBirds/HitchcocksBirds.cfg`)

| File | Modules | For |
|---|---|---|
| `profiles/conservative.cfg` (= shipped cfg) | general only | normal play; only verified parts |
| `profiles/all-birds-test.cfg` | all on: general, arrival, entry, sources, flocks, scouts, bloodmoon | bird-centred test game |

The profile files are in the repo and in the ZIP (`HitchcocksBirds/profiles/`). The game log line `[HB] config … modules=…` shows which modules are active.

**To restore the original setup:**
- Copy `profiles/conservative.cfg` back over the cfg, or delete the cfg; the built-in defaults are the same.
- To remove the mod: delete `Mods/HitchcocksBirds/`. Saves still load; this was tested.

## Known risks in the all-birds profile
- **Which profile runs:** about 20 s after you spawn, a tooltip shows "Hitchcock's Birds: profile …". With `conservative` (the shipped cfg) zombies from biomes and hordes stay vanilla humanoids; use `all-birds` for a bird world.
- **Wandering zombies and hordes:** with `all-birds`, a native horde becomes birds and lone biome zombies become perched or circling nature birds. Tree models and real mesh heights were verified, with final branch geometry pending visual testing. If a humanoid zombie still appears, note the time and place; the log line `[HB.SRC] enemy new … humanoid=True route=…` tells where it came from.
- **Towns:** many birds sit on houses. The raw vanilla count remains visible. The active director gate excludes managed calm birds, and quest and hostile birds consume its budget. The town trial recorded 87 raw and 2 active enemies.
- **Peaceful glass entry** (`entry`): the shared opening code is verified only during Blood Moon. Outside Blood Moon, a bird going through a window has not been seen yet.
- **Blood Moon ranged birds:** radiated, charged and infernal birds use vanilla vomit projectiles. Prior trials captured shots and structural damage. The revised log identifies projectile HP loss, which still needs a runtime trial. With one player and the default BloodMoonEnemyCount=8, the party can have at most eight simultaneous attackers.
- **Raw eggs:** each raw egg eaten has a 75% dysentery risk (boiled eggs and egg dishes unchanged).
- **Flock birds count as active enemies:** while a flock is alive, biome spawns can be fewer. Flocks wait during Blood Moon and while a native horde is alive.
- **Performance:**
  - With about 80 birds on a town tile, the p95 frame time rises by about 4 ms.
  - Values are in `docs/reports/A3-perf.md`; `EarlyRadius = 50` in the cfg lowers the number of pre-placed birds.
- **Multiplayer and dedicated servers:** not supported.

## Claude – integrated alpha.2 runtime handoff (20.12.2026)

Codex completed the code and offline checks. The owner asked Codex to stop launching the client. Claude should use the existing isolated trial fixture, in one graphical test session at a time. Build SHA-256 `cd00dd36634a1f8bcc370f0a3d862b2457e6ae2bfcb0e5d1759fcc40194c3957`. The ZIP can be rebuilt with `bash tools/package.sh 0.1.0-alpha.2` from the current `feat/hb-roadmap` branch. ModInfo remains 0.1.0.

From the repository, start the exact ZIP in a terminal/tool session that stays alive during the test. Ensure the desktop is unlocked and no other trial client is running. The parent shell in this command stays alive after `newgame.sh` returns, which is necessary for the isolated client's lifetime.

```bash
export HB_OUT=/tmp/hb-alpha2-regression
export YDOTOOL_SOCKET="${XDG_RUNTIME_DIR:-/tmp}/hb-alpha2-ydo.sock"
ydotoold -p "$YDOTOOL_SOCKET" &
hb_input_pid=$!
trap 'kill "$hb_input_pid" 2>/dev/null || true' EXIT
bash tools/gui/newgame.sh --production --quest --zip build/HitchcocksBirds-0.1.0-alpha.2.zip --cfg profiles/all-birds-test.cfg --perf
hb_game_pid=$(pgrep -f '^\./7DaysToDie\.x86_64 -screen-fullscreen 0 ')
echo "Trial game PID $hb_game_pid"
while kill -0 "$hb_game_pid" 2>/dev/null; do sleep 5; done
```

In a second terminal or command session in the same repository, export the same `HB_OUT` and `YDOTOOL_SOCKET`, then run `. tools/gui/lib.sh; hb_window; con 'dm' 'buff god'`. `hb_log` returns the client log, `tp` teleports the test player, and `shot name` saves a screenshot outside the repo. Use the actual spawned entity IDs for `tools/gui/fire.sh`.

Test in sequence, with the owner's maximum of two failed attempts for the same scenario. Record the observed failure and move on if blocked. Record actual successful conditions and log/screenshot evidence before marking PASS.

1. **E6.5 forest.** `tp 1100 42 -100 5`. Inspect `[HB.E6.5] mesh supports`, `tree branch model=... root=... at=...` and `perch id=... support=Tree`. Visually approach the actual branch from a distance, confirm the bird's feet align with the exposed branch and the body is clear. Check that the selected branch is within the model and away from the trunk, including a large pine. Observe circling, rocks/posts, a hop landing, a nearby disturbance/takeoff, and tree destruction. Check field and road edge, night and performance. Restart the isolated save once with the package if needed to check the saved-support recovery. The prior geometry trials found transforms and height data. The final connected-branch test is pending. Visual acceptance requires inspecting the bird on the branch.
2. **E6.6 budget.** At town (300,40,-700), earlier trial showed `raw=87 ambient=85 active=2` and a biome conversion beyond 64. Use a different town street/edge with valid ground route for a fresh native wandering test, or the successful wilderness location (1100,-100). Run `con 'spawnwandering h'` and require `Spawned wandering horde ... type=EntityVulture` plus no new humanoid in `[HB.SRC]`. The two prior town attempts returned 12 h/1 h from `FindTargets`, before the budget gate could spawn a horde. Record actual spawn versus target-selection deferral. In an active Clear quest, `[HB.E6.6] population` must include its quest birds and show awake/attacking ambient birds returning to the active count.
3. **E6.7 Blood Moon.** Use the enclosed Owens Residence (`tp 238 39 -878 3`), give XP (`con 'giveselfxp 30000000'`) and `con 'settime 7 21 58'`. Observe `[HB.E6.7] party` with stageMax, partyMax, effectiveMax, alive and successful spawn counts. Verify party limit 8 with default SP settings even at high gamestage. Capture an actual `ranged=True damaged=True` line with `item=ammoProjectileVultureVomit`, block position and positive HP loss. Stronger projectile variants may also appear. Acceptance requires a measured positive HP loss. Verify birds reach or damage credible openings while the player is sheltered and remove god mode (`con 'debuff god'`) to observe real player HP loss. Record structural damage and entry or actual threat. End the wave with `con 'settime 8 4 05'` and observe cleanup. If the first location yields only misses, use a different closed window/roof position for the second attempt and document any remaining gap.
4. **Regression on alpha.2.** Run native wandering and scout (`con 'spawnscouts'` outside Blood Moon) with one cry and one flock. Verify raw egg card shows Dysentery 75% and actual eating uses that effect. In Clear, `con 'givequest tier1_clear'` at level 2+, `tp 246 39 -857`, aim at the rally pole and press E. Touch the interior empty volumes before killing the last live bird so that the last marker can be observed on the live bird. Shoot the eight birds with the admin pistol and verify `[HB.E3.3] add ... bird=...`, following when the bird moves, `ClearSleepers=True`, `ReturnToNPC=True`, and remainingVolumes=0. Prior targeted budget trial passed Clear→Return with all eight kills, while the last marker was an empty volume. Actual trader reward and Fetch+Clear remain owner checks unless exercised.
5. **Finish.** Record evidence in `docs/PROGRESS.md`, the stage reports and the open GitHub issues. Commit small changes and push only `feat/hb-roadmap`. If code changes, rebuild and verify the alpha ZIP checksum twice. Stop the specific trial PID printed by the startup command (`kill PID`, then `kill -KILL PID` only if still alive), and let the parent shell stop its input daemon. The work remains on the feature branch as a local alpha.

## Manual checklist (tick and note the day/time)

**Clear (trader tier 1 "Clear"):**
- [ ] Take a Clear job from the trader. Before the rally, no birds should be in the target POI.
- [ ] Activate the rally. Birds should appear on outdoor perches (roofs, porch roof, sheds), not inside.
- [ ] From the street (without entering), birds are visible and can be shot.
- [ ] Kill the birds. When few are left, the yellow/red marker should point at a living bird, follow it when it moves, and stay over the POI if no bird is alive.
- [ ] The objective completes. Return to the trader, collect the reward, and note it.

**Fetch+Clear:**
- [ ] Take a Fetch+Clear job. Get the item from the container.
- [ ] Clear the birds as above. Return to the trader and collect the reward.

**Free play (all-birds profile):**
- [ ] A flock of 10–20 birds passes over the countryside and leaves.
- [ ] Heat (forge or noise): a scout bird gives one screamer cry (note the direction), then one flock comes.
- [ ] Blood Moon (player level 2 or higher): birds come in waves and break boarded or glass openings to reach you. After the night they leave.
- [ ] Save, quit and continue: the birds are on the same perches.

When reporting a problem, include the `[HB…]` lines around the moment, from the game log.
