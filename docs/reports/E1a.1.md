# E1a.1 – lisamise ajastus ja välispinna vaatlus

**Osaline tulemus.** Diagnostika laadis. Graafiline katse jäi keskkonna ligipääsupiirangu taha. Mänguvaatluse tulemus on **NOT TESTED**. E1b ootab mõõtmist.

LinuxPlayer V3.5.0 (b16), Mono, HarmonyX. Tööharu `feat/e1a-diagnostics`, baas [3edbcff](https://github.com/pyhak/HitchcocksBirds/commit/3edbcffd1d8e6b1c37352cd6bb40e3151b629365). [Ülesanne main-is](https://github.com/pyhak/HitchcocksBirds/blob/4235efa50ec9c53c1edef6ef262e29f953d5d162/docs/WORK.md). Origin kontrollitud. Kohalik fetch jäi DNS-i taha, seega kontrollisin juhist ja haru tippu GitHubi ühendusega. [Varasem raport](E1a.md) jäi muutmata.

## VERIFIED – staatiline kontroll

Kohaliku `7DaysToDie_Data/Managed/Assembly-CSharp.dll` SHA-256 kattus [E1a](E1a.md) omaga. Kontrollisin IL-i väljade ja kutsete järgi ning meetodite signatuure refleksiooniga.

- `SleeperVolume.Spawn` salvestab indeksi sulundisse (IL 0x16), kirjutab selle `RespawnData.spawnPointIndex` väljale (0x167) ning kasutab `respawnMap` võtmena loomise ID-d (0x173). `<>c__DisplayClass102_0.<Spawn>b__0` loeb sama `spawnIndex` (0x18) ja edastab selle `AddEnemyToWorld` kolmanda argumendina (kutse 0x39). Seega **__2 on spawn-indeks**. Meetodi enda keha ei pea seda argumenti lugema.
- `AddEnemyToWorld` seab passiivsuse ning kutsub `SetSleeper`, `TriggerSleeperPose` ja `SpawnEntityInWorld` enne postfixi. [Diagnostics.Adding ja Added](../../src/Diagnostics.cs) piiravad vaatluse sobiva serveriala ja kohaliku entity'ga. Void-prefix võtab `initial earlier=unknown` proovi. Postfix annab alati eraldi `added` proovi, ka muutuseta. Mõlemas loetakse `respawnMap[entityId]` ja võrreldakse `index` ning `mapIndex` väärtusi. `missing` ja `mismatch` jätavad seose lahtiseks. Hilisematel ridadel kordub lisamise silt. `Death` kontrollib võtme olemasolu uuesti.
- `State` näeb registreerimise järel olemasolevate konksudeni jõudvaid muutusi nii lisamise ajal kui hiljem (`phase=add/live`). `changed` võrdleb eelmise prooviga. Proovide vahel kadunud üleminekuid ja enne prefixit toimunut ei saa dateerida. `Match` ning `View` kasutavad sama `Bind` meetodit. Puhastus toimub maailma viite muutumisel.
- `World.IsChunkAreaCollidersLoaded` kontrollib X/Z ±8 ümbruse chunk'ide olemasolu ja `IsCollisionMeshGenerated` lippu. `Sample` kontrollib ka vaatejoont kuni 8 ploki sammuga. `Probe` nõuab kaldel normaalvektori Y ≥ 0,7, collider'it ilma Rigidbody ja Entity vanemata, mitteõhku kontaktist 0,05 allpool ning vaba 0,1 raadiusega ruumi proovipunktis. Triggerid jäetakse välja.
- Uus kontroll toimub kuni neli korda sekundis instantsi kohta, vähemalt nelja kaadri vahega. Sama collider, sama ploki `rawData` ja kuni 0,02 ploki nihe kahel järjestikusel proovil annavad `stable`. `candidate`, `changed`, puuduv pind ja laadimata vaatejoon annavad `ray=unknown`. Vahetus, katkestatud pinnakinnitus, reset või uus lähenemine nõuab uut kinnitust ja uut proovi ID-d.

## VERIFIED – sihitud katsed

[trial.sh](../../tools/trial.sh) kasutas olemasolevat testimängu kirjutuskaitstult. Uus pakend kattis ainult testimodi kataloogi Bubblewrapi sees. Vana HOME ja vanad andmed jäid välja. Värskes jooksus olid HOME `/trial/home`, andmed `/trial/user` ja eraldi XDG teed. Kontrollisin algse mängukataloogi tõrjumist testijuurena. Uut suurt koopiat ega tööriistapaigaldust ei tehtud.

| Kontroll või sündmus | Tulemus |
|---|---|
| MCS 6.13.0.0, shelli süntaks | Läbitud. Pakendis ainult ModInfo.xml ja HitchcocksBirds.Diagnostics.dll |
| DLL SHA-256 | `0393e4c00cbe7229885a78dfd74569d91a75c261437247339e4b19ec3851e3db` |
| 0,122 s ja 0,342 s | Andmetee /trial/user, EAC väljas |
| 1,317 s | Ainult TFP_Harmony 1.1.1.1 ja HitchcocksBirdsDiagnostics 0.1.0 |
| 1,673 s | Harmony valmis, 12/12 meetodit, modide laadimine lõppenud |
| view, touch, stage, spawn, initial, added, state | NOT TESTED mõlemas POI-s |
| reset, death, cleared, aktiivse Cleari edenemine | NOT TESTED |

Üks piiratud `bash tools/trial.sh "$root" "$pkg" load` kontrollis uut DLL-i. Ajalimiit 20 s, kood 124. Logis olid ka avavideo ja heli vead. Laadimise tõend on ülaltoodud sündmuste järjestus. SDK build jäi kontrollimata.

`python3 -B tools/test_summary.py` läbis kolm sünteetilist testi. [Kokkuvõte](../../tools/summary.py) tõrjus vale andmetee, vale EAC oleku, lisamodi ja vahele jäetud konksu. Puuduv added jäi nähtavaks, privaatne testiväli jäi välja. Kahe eri stabiilse punkti kohta tuli kaks FIRST_OPEN märget. Tegelik laadimislogi andis STARTUP OK ja GAMEPLAY NOT TESTED.

## BLOCKED – interaktiivne seanss

DISPLAY, WAYLAND_DISPLAY ja XDG_RUNTIME_DIR olid määratud. Kohalikud pesad olid nähtavad, kuid X11, Wayland ja AF_INET andsid EPERM. Steam-toru ja PID-fail olid olemas, vastav protsess polnud selles PID-ruumis nähtav. GitHubi ja dot.net nimelahendus ebaõnnestus shellis. Graafiline käsk peatus xdpyinfo kontrollil enne mängu käivitamist. Tavaprofiili, salvestusi ega Undead Water III installi ei muudetud.

## INFERRED ja UNVERIFIED – järgmine mõõtmine

Kordusproov peaks vähendama ajutise tabamuse ekslikku kasutamist. Generatsioonilipp ei tõenda iga dekoratsiooni valmidust. Geomeetriline kiir ei tõenda renderdust, istumiskõlblikkust ega AI nägemist. Ajaline täpsus sõltub proovivahest. Kas aktiivne Steam ühendub piiratud failivaatega ning kas lisamise ajal jõuab muutus State-kutseni, on kontrollimata.

Graafilises X11/XWaylandi terminalis käivita haru juurest `bash tools/trial.sh`. [Mängija juhis](../E1a.md) kirjeldab logi valikut ja üksikmängu. Kontrolli menüüs ja pärast katset `python3 tools/summary.py "$LOG"`. Pregen04k4 majas võrdle ala 2 tänavalt ja sees ning jälgi grupikaaslast 1. Tornis jälgi ala 19. Kas sama punkti esimene vaba kiir eelneb puudutusele ja lisamisele? Millal lõpeb passiivsus ja tekib sihtmärk? Kui saadaval on Clear, võrdle reset'i järgset ID-d, surma, ala tühjenemist ja tegelikku questinäitu. E1b otsus jääb nende vaatluste ülevaatuseni ootele.
