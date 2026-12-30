# Hitchcock's Birds

**You know this game. You know where the danger comes from. Now forget that.**

Hitchcock's Birds is a different take on 7 Days to Die V3.5 (b16), full of surprises. The town looks quiet. The street is empty. So why does it feel like something is watching you? Old habits will not save you here, a locked door is only a suggestion, and Blood Moon has a few new ideas of its own.

Look up. Walk softly. Bring a slingshot.

[Eesti keeles allpool](#eesti-keeles).

![Main menu picture](https://raw.githubusercontent.com/pyhak/HitchcocksBirds/feat/hb-kada-tiers/art/HitchcocksBirds-menu.png)

**Status:** alpha for playing with friends, not a stable release. [Download the newest version](https://github.com/pyhak/HitchcocksBirds/releases). [Changelog](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/CHANGELOG.md). Most features have been tested by one player hosting on Linux; play with real guests is still being tested.

## What changes

Best found out the hard way. If you must know:

<details>
<summary><b>Show me (spoilers)</b></summary>

- **Buildings:** the zombies of a place become birds on its roofs and other outdoor perches. You see them before you arrive. Trader Clear jobs still work.
- **Wilderness:** single birds perch or circle, and flocks of 10 to 20 roam the countryside.
- **Shelter:** birds break windows, and thin roofs, to get in.
- **Screamers:** a warning bird cries and calls one flock.
- **Blood Moon:** the waves come by air and attack your base. From party game stage 80 one of the birds can be a Titan (600 HP), from 250 a Behemoth (1500 HP).
- **Loot:** birds can drop the same loot bags as the zombies they replace, with an extra chance of antibiotics.
- **Slingshots:** three quiet slingshots and two kinds of metal balls. A fully drawn shot to the head can drop a bird at once without waking the others. Every new player starts with the first one and 20 stones. [Numbers and recipes](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/docs/KADA.md).
- **Backpack:** 63 slots, 45 of them free of encumbrance. [Details](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/docs/BACKPACK.md).
- **Also:** the sky is always overcast, honey is easier to find (tree stumps, medicine cabinets), and raw eggs are risky to eat.

</details>

## Install

Every player, host and guests, needs the same ZIP.

1. Back up your saves and delete an older `HitchcocksBirds` folder.
2. Unpack the ZIP into the `Mods` folder, so that `Mods/HitchcocksBirds/ModInfo.xml` exists. Create `Mods` if it is missing.
   - **Windows:** `%APPDATA%\7DaysToDie\Mods\`
   - **Linux:** `~/.local/share/7DaysToDie/Mods/`
3. Start the game **without EAC**: in the launcher, untick "Use EasyAntiCheat (EAC)".

A new world is recommended. If the mod is loaded, the main menu has a new black-and-white picture.

## Play with friends

- **Host:** New Game, Server tab: Server Enabled Online, Visibility Friends Only, EAC Protected off, Crossplay off, and a password.
- **Friend:** Join a Game, Friends, or Connect to IP (port 26900).
- Dedicated servers are not supported yet. Longer guide in Estonian: [COOP.md](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/docs/COOP.md).

## Known limits

- On a guest's screen the last-enemy marker in a Clear job can point at the middle of the building. Look on the roofs.
- The slingshots have not been tested with a real guest yet.

## Remove

Take extra items out of the backpack, delete `Mods/HitchcocksBirds` and turn EAC back on. The world stays playable.

## Free, and a tribute

This mod is a tribute to the work of a great master of film. The connection to his actual work is a very slight one: a mood, an empty street and a few too many birds. It does not retell any of his films. It is an independent fan project, not affiliated with or endorsed by the rights holders of his name and films, or by The Fun Pimps.

This mod is free and always will be. Please do not sell it or put it behind a paywall.

## Report a problem

Open an [issue](https://github.com/pyhak/HitchcocksBirds/issues) with the game time, what happened and the `[HB` lines of the newest log. The logs are in the `logs` folder next to `Mods`.

## Settings (`HitchcocksBirds.cfg`)

The co-op ZIP has every module below switched on.

| Key | Built-in default | Meaning |
|---|---|---|
| `enabled` | on | off = no patches at all |
| `general` | on | POI zombies → birds on perches, early population, Clear guidance, wake guard, local alarm, active enemy budget |
| `arrival` | off | hidden-start arrival flights, return to perch |
| `entry` | off | sheltered player: birds break glass and fly in |
| `sources` | off | lone biome zombies become nature birds (tree branch selection pending visual acceptance, poles, fences, wrecks, rocks, circling); horde/scout-horde/quest/event spawns converted (Blood Moon only via `bloodmoon`) |
| `flocks` | off | roaming flocks of 10–20 birds |
| `scouts` | off | heat scouts call one flock instead of a screamer horde (independent of `flocks`) |
| `bloodmoon` | off | Blood Moon waves become birds; base attacks on placed blocks (never rock) |

Every module needs `enabled` and `general` and is switched on only by its own key; a module that fails to patch removes only its own patches (`[HB.E2] module … disabled`).

Every tuning value is configurable. The `Tuning` fields include `HoldRadius`, `TouchWakeGuard`, `MaxArrivals`, `ArrivalSpeed`, `AlarmRadius`, `NoiseAlarmRadius`, `AlarmMaxNeighbors`, `AlarmCooldown`, `GlassDamage`, `EntryDelay`, `EntryTimeout`, the `Flock*` values and the scan values. An invalid value is reported as `[HB] config line n: …` and its default is kept.

## Troubleshooting

- `[HB.E2] general path off: E1 fixture (HB_E1B) is active`: a trial variable is set. Normal starts do not set it.
- `[HB.E2.5] fallback reason=…`: a bird was placed at the original zombie point because the perch scan was not ready. It is still a bird, never a humanoid.
- `[HB.E2.6] load source=backup,main-rejected:…`: the main perch file was damaged and the backup was used. The damaged file is kept as `.corrupt`.

## Development

- `bash tools/check.sh` is the offline gate: shell syntax, Python tests, build and C# unit tests.
- Game trials run in an isolated profile: `bash tools/gui/newgame.sh [--general|--production|…]`. See `docs/E1a.md` and `tools/gui/README.md`.

## Eesti keeles

**Sa tunned seda mängu. Sa tead, kust oht tuleb. Nüüd unusta see.**

Hitchcock's Birds on teistsugune lähenemine 7 Days to Die'le (V3.5, b16), täis üllatusi. Linn paistab vaikne. Tänav on tühi. Miks siis tundub, et keegi jälgib sind? Vanad harjumused siin ei päästa, lukus uks on pigem soovitus ja Blood Moonil on varuks paar uut mõtet.

Vaata üles. Astu tasa. Võta kada kaasa.

See on sõpradega mängimiseks mõeldud alpha. [Laadi uusim versioon alla](https://github.com/pyhak/HitchcocksBirds/releases). [Muudatused (inglise keeles)](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/CHANGELOG.md).

<details>
<summary><b>Mis täpselt muutub? (rikub üllatused ära)</b></summary>

- **Hooned:** maja zombid on linnud katustel ja mujal õues. Kauplejate Clear-ülesanded töötavad edasi.
- **Loodus:** üksikud linnud istuvad või tiirlevad, 10–20 linnu parved rändavad ringi.
- **Varjumine:** linnud murravad sisse akendest ja õhukesest katusest.
- **Screamer:** selle asemel kutsub hoiatav lind kohale ühe parve.
- **Blood Moon:** lained tulevad õhust ja ründavad baasi. Grupi mängutasemest 80 võib tulla Titan (600 HP), tasemest 250 Behemoth (1500 HP).
- **Saak:** linnud võivad poetada samu kotte mis zombid, lisaks on väike võimalus saada antibiootikume.
- **Kadad:** kolm vaikset kadat ning raud- ja teraskuulid. Esimese kada ja 20 kivi saab iga uus mängija. [Arvud ja retseptid (inglise keeles)](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/docs/KADA.md).
- **Seljakott:** 63 kohta, neist 45 ülekoormuseta.
- **Veel:** taevas on alati pilves, mett leiab kergemini ja toored munad on ohtlikud.

</details>

**Paigaldus:** kõigil peab olema sama ZIP. Tee salvestusest varukoopia, kustuta vana `HitchcocksBirds` kaust, paki ZIP lahti kausta `%APPDATA%\7DaysToDie\Mods\` (Windows) või `~/.local/share/7DaysToDie/Mods/` (Linux) ja käivita mäng ilma EAC-ta. Ühismängu juhend: [COOP.md](https://github.com/pyhak/HitchcocksBirds/blob/feat/hb-kada-tiers/docs/COOP.md).

**Tasuta austusavaldus:** mod on kummardus suure filmimeistri loomingule. Kokkupuude tema päris loominguga on väga õrn: meeleolu, tühi tänav ja natuke liiga palju linde. Ühtegi tema filmi see ümber ei jutusta. See on sõltumatu fänniprojekt, mis pole seotud tema nime ja filmide õiguste omanike ega The Fun Pimpsiga. Mod on tasuta ja jääb tasuta. Palun ära müü seda ega pane maksumüüri taha.
