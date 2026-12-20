# Hitchcock's Birds

A 7 Days to Die mod (tested on V3.5.0 b16, Linux, single player) in which the undead become vultures. Zombies placed in POIs become birds that sit on roofs and other outdoor perches. They are visible before you arrive and wake up and attack the way vanilla sleepers do. Trader Clear jobs still work, and the last-enemy marker points at the bird.

Status: **local single-player alpha `0.1.0-alpha.2`**, not published. Mod ID `HitchcocksBirds`, ModInfo version `0.1.0`. See `docs/ROADMAP.md`, `docs/PROGRESS.md` and the reports in `docs/reports/`.

## Install (start a new game; back up your saves)

1. Build the package: `bash tools/package.sh 0.1.0-alpha.2`. It needs the installed game and Mono `mcs`; see `tools/env.sh`. The result is `build/HitchcocksBirds-0.1.0-alpha.2.zip` with one folder `HitchcocksBirds/`:
   - `HitchcocksBirds.dll`
   - `ModInfo.xml`
   - `HitchcocksBirds.cfg`
   - `Config/entityclasses.xml` and `Config/items.xml`, generated from your installed game data
   The script prints the SHA-256 of every file and of the ZIP. Building twice gives the same ZIP.
2. Unpack the ZIP into the `Mods/` folder of your 7 Days to Die user data folder. The result is `Mods/HitchcocksBirds/ModInfo.xml`. Do not install into the game installation.
3. **Upgrading from a pre-alpha build:** delete `Mods/HitchcocksBirdsDiagnostics/`. If both folders are present, the mod stays off and logs `[HB] old copy HitchcocksBirdsDiagnostics is also installed`. The cfg format and the save file (`HitchcocksBirds-perches.txt` in the save folder) are unchanged.
4. Start the game with EAC off. The mod uses Harmony (`0_TFP_Harmony`).
5. The log shows `[HB] config source=file enabled=on modules=… errors=0`.

## Settings (`HitchcocksBirds.cfg`)

| Key | Default | Meaning |
|---|---|---|
| `enabled` | on | off = no patches at all |
| `general` | on | POI zombies → birds on perches, early population, Clear guidance, wake guard, local alarm, active enemy budget |
| `arrival` | off | hidden-start arrival flights, return to perch (partly verified) |
| `entry` | off | sheltered player: birds break glass and fly in (not verified in game) |
| `sources` | off | lone biome zombies become nature birds (tree branch selection pending visual acceptance, poles, fences, wrecks, rocks, circling); horde/scout-horde/quest/event spawns converted (Blood Moon only via `bloodmoon`) |
| `flocks` | off | roaming flocks of 10–20 birds |
| `scouts` | off | heat scouts call one flock instead of a screamer horde (independent of `flocks`) |
| `bloodmoon` | off | Blood Moon waves become birds; base attacks on placed blocks (never rock) |

Every module needs `enabled` and `general` and is switched on only by its own key; a module that fails to patch removes only its own patches (`[HB.E2] module … disabled`).

Every tuning value is configurable. The `Tuning` fields include `HoldRadius`, `TouchWakeGuard`, `MaxArrivals`, `ArrivalSpeed`, `AlarmRadius`, `NoiseAlarmRadius`, `AlarmMaxNeighbors`, `AlarmCooldown`, `GlassDamage`, `EntryDelay`, `EntryTimeout`, the `Flock*` values and the scan values. An invalid value is reported as `[HB] config line n: …` and its default is kept.

## Remove / back up

- Back up the save first.
- Ordinary bird entities are vanilla classes (`animalZombieVulture*`) and stay valid without the mod.
- Tier birds (`hbVultureFeral/Charged/Infernal`) need the mod XML. Kill them or clear the area before removing the mod.
- `HitchcocksBirds-perches.txt` (and its `.bak`, `.tmp` and `.corrupt` files) in the save folder belong to the mod and can be deleted.

## Limits

- Multiplayer: server-side logic is written for dedicated servers, but it has not been tested there (E8.2). On remote clients the Clear marker uses the vanilla room center.
- Natural caves are never dug into by birds.
- EAC must be off.

## Troubleshooting

- `[HB.E2] general path off: E1 fixture (HB_E1B) is active`: a trial variable is set. Normal starts do not set it.
- `[HB.E2.5] fallback reason=…`: a bird was placed at the original zombie point because the perch scan was not ready. It is still a bird, never a humanoid.
- `[HB.E2.6] load source=backup,main-rejected:…`: the main perch file was damaged and the backup was used. The damaged file is kept as `.corrupt`.

## Development

- `bash tools/check.sh` is the offline gate: shell syntax, Python tests, build and C# unit tests.
- Game trials run in an isolated profile: `bash tools/gui/newgame.sh [--general|--production|…]`. See `docs/E1a.md` and `tools/gui/README.md`.
