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

## E1b.1 ülevaatus – PASS piiratud prototüübile

[Commit 1b1da4c](https://github.com/pyhak/HitchcocksBirds/commit/1b1da4ceb278a5f5760ab7c800b9758f64741972), [raport](https://github.com/pyhak/HitchcocksBirds/blob/1b1da4ceb278a5f5760ab7c800b9758f64741972/docs/reports/E1b.1.md). Mängus mõõdetud: kiire naasmise järel puuduv vastane ka vanillas; pärast taimeri lõppu taastusid mõlemad. Aktiivne Clear jõudis 10 → 0 ja Talk to Trader faasi; rally reset toimis; linnu tapmine väljas arvestati. Kaupleja auhind ja terminal state kontrollimata. Kollane marker jääb algalasse, punane ärganud linnu asukohta. Purustatud toe puhul valiti madalam pind, võimaliku siseruumi ja humanoid-fallbacki risk jääb. SIGSEGV põhjus teadmata. Need ei takista järgmise piiratud tervel pinnal katse ettevalmistamist.

## Aktiivne ülesanne E1c.1 – üks lind nähtav enne ruumi sisenemist

Jätka `feat/e1b-single-bird` harul commit'ist `1b1da4c`. Raport `docs/reports/E1c.1.md`. Üksainus house_burnt_01 ala 2, terve pind, kohalik Pregen06k01. Säilita olemasolev isoleeritud testikeskkond.

- Loe ainult selle ülesande jaoks vajalik SingleBird, SingleSlot ja E0.1 raporti asjakohane osa. Ära korda auditeid ega juba läbitud teste.
- Lisa opt-in varajane valik POI XZ-puhvri järgi. Kasuta sama vanilla arvestust, GameStage'i ja spawn-teed, kui see on võimalik ilma teiste alade, skriptide või ärkamise enneaegse käivitamiseta. Kui sobivat sekkumiskohta ei leia, dokumenteeri üks konkreetne takistus ja peatu. Ära loo eraldi lindu.
- Eesmärk: olemasolev üks välislind on tänavalt nähtav enne algala puudutamist. Hoia taju ja varajane loomine eraldi. Kui võimalik, testi ühe tavapärase tänavalt lähenemise ja ühe väljas tapmisega. Logi sama area/index/ID ja map eemaldamine. Väldi nähtavale pinnale järsku ilmumist; saabumislend, markerid ja rohkem AI-d jäävad järgmisse väikesesse ülesandesse.
- Üks build, üks kuni 10 min sihitud mängukatse, kui võimalik. Ära korda kogu Cleari, taastamist ega torni katset. Kui runtime blokeeritud või tekib uus keeruline viga, ära kuluta limiiti ringiratast, salvesta tehtu ja raporteeri.
- Raport max 25 sisulist rida: muudatus, kontroll, viited, lahtine probleem, järgmine samm. Commit ja push kohe, kui build või sihitud kontroll annab kasutatava tulemuse. Kui limiit hakkab täituma, commiti ohutu pooleliolev töö (märgi WIP) ja lühike jätkamisjuhis enne järgmist katset.

## Üldine limiidi kokkuhoid

Tee üks väike ülesanne korraga, eelisjärjekorras Sol Medium. Ära ekspordi pikka IL-i ega toorloge mudeli konteksti; filtreeri vajalikud read. Kasuta olemasolevaid tulemusi ja skripte. Väldi korduvaid täisskaneeringuid ja ekraanitõmmiseid. Testide detailid jäävad lokaalsetesse logidesse. Teata tegelikest tulemustest lühidalt. Jätka varasemast commit'ist, kui töö katkeb limiidi tõttu.
