# E1d.8 – salvestuse laadimise kontroll

Koodi ei muudetud. Agent tegi katse värskes Offline Pregen06k01 maailmas käsuga `prototype --early --flock`. Käigus testiti kahte laadimisviisi: väljumist peamenüüsse koos uuesti jätkamisega (Continue Game) samas protsessis ning protsessi täielikku sulgemist ja jätkamist käsuga `tools/trial.sh prototype --early --flock --resume <run>`. Mõlema laadimise eel kasutati pausimenüüs valikut Exit, mis salvestab.

## Tulemused

- **VERIFIED. Linnud laadimist üle ei ela.**
  - Enne väljumist oli tänavalt (245,39,−912) näha 7 magavat lindu. Kaks neist olid maandunud saabumislennuga räästale: (243.5,50.65,−884.5) ja (248.5,52.15,−880.5).
  - Pärast laadimist oli maja ümbrus mõlemal viisil tühi. Ala 2 näitas `spawned=False num=1`. Mängija seisis samas kohas ja uusi `[HB.E1d.2] replace` ridu ei tekkinud.
  - **INFERRED.** Vanilla ei salvesta sleeper-alade vastaseid entity'tena. Alles jääb `respawnMap`, mis kasutab algset klassi ja indeksit, ning vastased luuakse järgmisel puudutusel uuesti.
- **VERIFIED. Puudutus taastab vastased lindudena.** Pärast laadimist käis mängija alad läbi. Kõik vastased loodi uuesti lindudena ja zombisid ei ilmunud:
  - 7 parve lindu, sealhulgas ala 0, mis varajases režiimis enne laadimist ei spawninud;
  - ala 2 lind E1b tee kaudu (`old=177` ja hiljem `old=193`).
  - `FlockKeep` võttis taastatud alad hoidmisele (`hold`) ja kauge Touch-äratus jäeti vahele (`skipped=far`).
- **VERIFIED. Kohad ei säili.**
  - Parve kohtade jaotus on ainult mälus ja algab laadimisel otsast peale. Uued kohad sõltuvad sellest, mis järjekorras mängija alasid puudutab.
  - Näiteks oli ala 4 indeks 1 enne veranda katusel (238.5,42.40,−886.5), pärast laadimist tagaveranda katusel (246.5,43.40,−865.5).
  - Saabumislennuga saadud räästakohad läksid kaduma ja pärast laadimist saabumislende ei toimunud.
  - Teises laadimises oli puudutuste järjekord sama ja kohad tulid samad. See tuleneb järjekorrast, mitte salvestusest.
- **VERIFIED. Varajane spawn pärast laadimist ei käivitu.** `EarlyBird` nõuab puutumata ala, aga laaditud alas on `respawnMap` juba olemas. Mängija näeb tänavalt tühja maja, kuni astub sisse.
- **UNVERIFIED.** Pooleli oleva Clear-ülesande laadimine, osaliselt tühjendatud alad, mitmikmäng.

## Ettepanek järgmiseks sammuks

1. **Kohtade säilitamine.** Salvestada `volume,index → koht` (ja saabumise sihtkoht) väikesesse faili salvestuse kausta, maailma ja prefabi võtmega. Taastamisel kasutada sama kohta, kui see on endiselt vaba ja korras. Kui ei ole, valida uus koht nagu praegu.
2. **Nähtavaks taastamine.** Kui mängija on maja lähedal (12–80 plokki), taastada `respawnMap`-iga, kuid spawnimata alad sama päringuteega nagu `FlockEarly` (`UpdatePlayerTouched` + `UpdateSpawn`), aga ilma peidetud koha nõudeta, sest lind istub oma salvestatud kohas. Ühe puudutusega ei tohi rikkuda Clear-ülesande ega reset'i olekut. Seda tuleb eraldi kontrollida.
