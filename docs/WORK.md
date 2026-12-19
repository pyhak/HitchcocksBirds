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

## Aktiivne ülesanne E1b – ühe vastase eksperimentaalne asendamine

Jätka E1a.1 lähtekoodi sisaldaval harul `feat/e1a-diagnostics` commit'ist `7e59596` (või sellelt loodaval harul `feat/e1b-single-bird`). Raport `docs/reports/E1b.md`. Ülevaatus ei tunnista runtime-kontrolle läbituks. Valmista E1b ette ka siis, kui graafiline test jääb blokeerituks. Kui kohalik test on võimalik, mõõda esmalt muutmata vanilla režiimi ja seejärel prototüüpi. Ära tee uut tervet auditit.

- Ainult üks testinstants `house_burnt_01`, area 2, üks vanilla poolt päriselt valitud vastane. Sama algne volume, spawn index, loosimis- ja loendiloogika. Kasuta täpselt selle build'i tegelikke klassi- ja meetodisignatuure. Ära loo võõrast lisalindu ega filtreeri ülejäänud maailma. Olemasolev tower area 19 jääb vanilla kontrolliks.
- Kontrolli ühe sobiva tasase välispinna valikut enne entity loomist ja selle positsiooni kasutamist kuni AddEnemyToWorld-ni. Vali POI piires, originaalvolume'i kõrguse lähedal, väljas ning vaba õhuruumiga. Eksperiment võib kasutada käsitsi määratud ja runtime'is valideeritud testpunkti. Kui punkt või klass pole kehtiv, ära osaliselt asenda vastast. Logi põhjused ja jäta vanilla alles. Ära muuda triggerite ajastust.
- Kontrolli ühise spawn-tee mõju värskele loomisele ja taastamisele. Sama loogiline vastane jääb väljas, vana ID ei dubleeru, reset tühistab vana arvestuse. Väldi varase teleportimise kõrvalmõjusid SetSleeper kodualale. Kui täpne seos või asukoht vajab veel mängutesti, märgi see selgelt.
- Eraldi vaikimisi väljas prototüübilipp (nt HB_E1B=1). HB_E1A=1 diagnostika jätkuvalt kasutatav nii vanilla kui ka prototüübi režiimis. Sõltumatud testsituatsioonid värske profiiliga. Väljalülitatud režiim ei muuda mängukäitumist. Hoia üksiku valiku prototüüp ülejäänud diagnostikast eraldi.
- Säilita olemasolev installatsioon, Undead Water III ja salvestused. Kasuta juba loodud eraldatud testikoopiat. Ära tee tarbetuid suuri koopiaid. Kontrolli graafilise ligipääsu olemasolu üks kord, kui õigused on muutunud. Kui see puudub, ära korda sama keskkonna ebaõnnestunud käivitusi. Valmista ette üks konkreetne käivituskäsk olemasoleva testikoopia ja õige pakendiga, eraldi vanilla/prototüübi valikutega. Skript peab enne maailma kasutamist kinnitama eraldatud andmetee, EAC väljas ja kahe modi allowlisti. Vajadusel anna kasutajale käsk tema tavalises Bazzite terminalis käivitamiseks.
- Kompileeri, kontrolli pakendit ja laadimist sihitult. Lisa sünteetilised või muud sihitud testid, kus päris mängu pole vaja. Kui runtime võimalik, kontrolli ühe linnu asukohta, passiivsust, ärkamist, tapmist väljaspool algala ja Clear-progressi, taastamist ning reset'i. Enne tuppa minemist nähtavus võib E1b-s jääda lahendamata, see on E1c ülesanne. Raporteeri eraldi, mida päriselt katsetati. Kui pole maailmavaatlusi, siis gameplay NOT TESTED.
- Ära alusta üldist katuseotsijat, varajast spawn'i, akende lõhkumist, kogu maailma asendamist ega Blood Mooni. Ajakulu 30 minutit enne vahearuannet. Commit ja push lähtekood, testid ja raport ning peatu.

## Järgmised katsed

E1c. Varasem tänavalt nähtav spawn sama arvestusliku valikuga. Ainult pärast E1b arvestuse ja asukoha kontrolli. Väldi grupi äratamist või skriptide enneaegset käivitamist. Hiljem kontrolli ka enne hoonesse sisenemist tapmist ja viimase vastase leitavust.
