# Hitchcock’s Birds – tööjärg

## Töökorraldus

- Ülesanded ja ülevaatuse otsused on selle faili kaudu main-harus. Enne tööd tee `git fetch origin` ning loe `git show origin/main:docs/WORK.md`. Kontrolli, et origin viitab pyhak/HitchcocksBirds repole. Säilita olemasolevad kohalikud muudatused.
- Kohalik Codex teeb ainult aktiivse ülesande. Alusta näidatud haru origin/main pealt või jätka olemasolevat ülesande haru. Kui raport on juba esitatud, oota ülevaatust.
- Kirjuta raport eesti keeles määratud faili. Märgi mängu build, uuritud baascommit, kontrollimeetod, tõendid, järeldused ja lahtised küsimused. Erista VERIFIED, INFERRED, UNVERIFIED ja BLOCKED. Staatiline kontroll ei tõenda mängus töötamist.
- Kontrolli diffi, commiti ainult ülesande failid ja push'i ülesande haru originisse. Ära tee force-push'i ega merge'i. Kui push ebaõnnestub, anna kasutajale lokaalne commit ja veateate ohutu kokkuvõte.
- Ülevaataja kontrollib GitHubist raportit ja muudatusi ning märgib siia läbivaadatud commit'i, otsuse ja järgmise ülesande. Git ei käivita agente automaatselt.
- Repo on avalik. Hoia väljas kohalikud kasutajaandmed, absoluutsed kodukausta teed, toorlogid, salvestused, mängu DLL-id, dekompileeritud kood ja mängu originaalvarad. Kasuta viidetes suhtelisi teid, klassi- ja meetodinimesid.

## E0 ülevaatus – tingimuslik GO jätkuanalüüsiks

V3.5.0 (b16), Linux, Mono ja HarmonyX. Kohaliku staatilise auditi järgi on esimene kandidaat vanilla sleeper'i seose säilitamine ja linnu füüsilise asukoha muutmine. Väljaspool algset ala tapetud linnu Clear-arvestus ja taastamine on mängus kontrollimata.

Disaini eesmärk on väljas nähtav ja tänavale reageeriv lind. Sobivad ka rõdud, varikatused, abihooned ja autovrakid. Kõrghoonetes eelista algse korruse lähedust. Pärast avastamist võivad linnud klaasi purustada ja avast sisse lennata. Hiilimine, valgus ja müra mõjutavad avastamist. Klaasilöök võib äratada lähedal olevad linnud. Need on eesmärgid, mitte E0.1 arendustööd.

## E0.1 ülevaatus – staatiline audit vastu võetud

[Raport d734c84](https://github.com/pyhak/HitchcocksBirds/blob/d734c842694acac9c738274841e7db0de815f456/docs/reports/E0.1.md) põhineb main-i commit'il e7dfad4. Ainuke muudatus on raport. Mängus kontrollimine on veel ees.

POI XZ-puhver sobib istekohtade eeltööks. See ei taga varajast spawnivalikut ega ärkamist. Täielikult passiivsel linnul võib taju olla välja lülitatud. Clear sõltub algsest alast, kehtivast ID-st ja sleeper-lipust. Taastamisel võib ID vahetuda. Välispinna asukoht tuleb taastada eraldi. Kollane alavihje ja punane vastaseikoon vajavad eraldi kontrolli.

## Kinnitatud disainiotsused ja E1 alustamine

Autor kinnitas 19.12.2026 E1 alustamise ja järgmised otsused.

- Kui mängija juba näeb istumiskohta, lendab lind kaugemalt kohale ja maandub. Saabuv lind on sama arvestuslik vastane. Väldi nähtavale pinnale järsku ilmumist.
- Viimase vastase vihje juhatab linnu tegeliku asukoha juurde. Kontrolli eraldi kollast ala- ja punast vastaseikooni.
- GameStage määratakse linnu esmakordsel loomisel vanilla arvutusreeglite järgi. Eeltöö ei lukusta raskust. Sama linnu taastamine ei anna uut loosimist. Pärast questi lähtestust on uus populatsioon.

## E1a ülevaatus – osaline tulemus

[Commit 3edbcff](https://github.com/pyhak/HitchcocksBirds/commit/3edbcffd1d8e6b1c37352cd6bb40e3151b629365) ja [raport](https://github.com/pyhak/HitchcocksBirds/blob/3edbcffd1d8e6b1c37352cd6bb40e3151b629365/docs/reports/E1a.md). Raporti järgi MCS-build, kahe failiga pakend, eraldatud kliendis kahe modi laadimine, 12/12 vaatluspunkti registreerimine ja väljalülitus korras. SDK build ja mängumaailma sündmused kontrollimata. Käivituse ajalimiit 124 ei tõenda mängutesti. E1b ootab mõõtmist.

## E1a.1 ülevaatus – diagnostika vastu võetud, gameplay lahtine

[Commit 7e59596](https://github.com/pyhak/HitchcocksBirds/commit/7e59596614926e3f3a469898129717e09d8b9ccb), [raport](https://github.com/pyhak/HitchcocksBirds/blob/7e59596614926e3f3a469898129717e09d8b9ccb/docs/reports/E1a.1.md). Lisamise prefix/postfix, respawnMap kontroll, ühine world-bind ja pinna kordusvalideerimine olemas. Ülevaataja käivitas eraldi summary.py kolm sünteetilist testi ning trial.sh süntaksikontrolli, kõik läbitud. Kohalik raport kinnitab MCS build'i ja 12/12 laadimist. EPERM takistab X11/Waylandi ja võrgu ühendust, Steam PID pole nähtav. Mängumaailm, vanilla vaatlus ja Clear on NOT TESTED. Graafilise skripti Steam-integratsioon on samuti kontrollimata.

## E1b ülevaatus – esimene töötav asenduslind, osaline PASS

[Commit 367f5bb](https://github.com/pyhak/HitchcocksBirds/commit/367f5bbfb34362ad6b6be0747e351c0be6a741ac), [raport](https://github.com/pyhak/HitchcocksBirds/blob/367f5bbfb34362ad6b6be0747e351c0be6a741ac/docs/reports/E1b.md). V3.5.0 (b16), graafiline klient ja Steam töötasid eraldatud testis. Pregen04k4 osutus vanaks kaardiks. Pregen06k01 majas (228,38,-892) ala 2 valis vanilla GS1 juures zombieJanitor'i, prototüübis tekkis üks animalZombieVulture välispinnal. Sleeper'i lipp, indeks ja map=match säilisid. Reload'i järel uus ID samas väliskohas. Väljas tapmine eemaldas kaardikirje ja ala muutus cleared. Konsooli sleeper r järel loodi uus lind. Löök äratas linnu ja ta tõusis õhku. Need on kohalikus raportis mõõdetud tulemused, ülevaataja ei käivitanud mängu. Ülevaataja käivitas Python 5/5 testi ja trial.sh süntaksikontrolli.

Lahtised: kiire tagasitee järel puuduv lind, tegelik aktiivne Clear-quest ja rally reset, välist istumiskohta kaotanud juba loodud linnu fallback (vanilla respawnMap sisaldab originaalklassi; Keep(original) võib anda humanoidi), tegelik marker, torn ja multiplayer. Äratus tänavalt jääb E1c-sse.

## Aktiivne ülesanne E1b.1 – taaste ja Clear-jobi sihitud katse

Jätka harul `feat/e1b-single-bird` commit'ist `367f5bb`. Raport `docs/reports/E1b.1.md`. Kasuta olemasolevat eraldatud Pregen06k01 testikoopiat ja täpselt sama maja ala 2. Ära alusta uut suurt auditit ega üldist modi. E1a/E1b testikeskkonna eraldatuse reeglid kehtivad. Mängutest on lubatud.

1. Võrdle kiire eemaldumise ja naasmise probleemi vanilla ning prototüübi režiimis, sama algala, positsioonide ja ajavahemikega. Kontrolli lühikest ja üht pikemat eemalolekut, tagasitulekut algala lähedale ja vajadusel menüüst sama maailma laadimist. Logi asjakohane vanilla trigger/timer/respawn/ID/ootel loomise olek. Erista vanilla viivitus, puuduv algala uus touch, prototüübi põhjustatud regression ja päriselt kadunud questivastane. Kui on regression, paranda selle põhjus kitsalt; ära lisa teist entity't ega tee pimesi respawn'i. Kui see on vanilla piirang, dokumenteeri reproduktsioon ja mõju E1c-le.
2. Aktiveeri tegelik Clear-quest just testmajas. Kontrolli võimalikku kohalikku debug/quest tooling'ut või valitud traderi questivalikut. Kasuta piiratud aega, ära rulli juhuslikke ülesandeid lõputult. Vajadusel kasuta ainult testirežiimis kindla POI valikut, jättes vanilla questiluku, rally, ClearSleepers, reset'i ja completion'i tööle. Ära kasuta käsku, mis märgib alad sunniviisiliselt cleared. Tapa linnu väljas mängus relvaga, jälgi kaarti, sleeper-lippu, ala progressi ja reaalset questi UI-d; puhasta ülejäänud vanilla alad tavapäraselt. Kontrolli ka viimase vastase markereid ning enne rally't tapetud linnu ja aktiivse rally reset'i erinevust. Kui konkreetset jobi ei saa, raporteeri täpne blokeerija, ära loe konsooli sleeper r ega ala cleared tulemust aktiivse jobi PASS-iks.
3. Kontrolli juba asendatud linnu taastamist, kui algne pind on ära lõhutud või hõivatud. `SingleBird.Choose` võib praegu taastamisel tagastada original zombie klassi, kui Perch tagastab false. Erista esmakordse valiku lubatud vanilla fallback ja juba asendatud linnu taastamine. Proovi esmalt alternatiivset kehtivat välispinda. Kui kõik kohad kehtetud, kirjuta põhjendatud lahendusettepanek, kuidas säilitada sama linnu arvestus ja liik (ka save/load vahel) ilma duplikaadita või lõputu ootel Clearita. Ära tee suuremahulist persistence'i ümberkirjutust ilma vajaduseta. Märgi piirang testimata, kui seda ei saa kontrollida.
4. Kasuta korduvat kontrollitud käsku olemasoleva eraldatud profiili taaskäivituseks, kui vajalik. Kontrolli sihtteed, profiili, modi allowlisti ja režiimi. Uus mäng vaikimisi värske, olemasoleva testiprofiili jätkamine selgesõnalise valikuga. Ära muuda kasutaja tavaprofiili ega Undead Water III installi.

Kui esimesed kaks kontrolli läbivad, dokumenteeri E1c jaoks minimaalne plaan, kuid ära alusta veel varajast spawn'i. Kolmas kontroll võib jääda prototüübi teadaolevaks piiranguks, kui E1c testi saab teha tervel pinnal. Tee kontrollid järjest, kasuta kuni 30 minutit enne vahearuannet; ära korda olemasolevaid build'e või pikki käivitusi asjatult. Commit ja push raport ning kõik põhjendatud kitsad parandused samale harule, peatu ülevaatuseks.

## Järgmised katsed

E1c. Varasem tänavalt nähtav spawn sama arvestusliku valikuga. Enne hoonesse sisenemist tapmine, lokaalne avastamine, loomulik saabumislend kui pind juba nähtav, hiljem markerite korrigeerimine. Torn, üldine perch detection ja multiplayer eraldi etappides.
