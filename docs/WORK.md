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

## E1c.1 ülevaatus – varajane nähtavus ühes majas PASS

[Raport 98b25bf](https://github.com/pyhak/HitchcocksBirds/blob/98b25bfd553f871eca6309919881e689c74693c8/docs/reports/E1c.1.md). ID 180 tekkis varjatult 48 ploki kaugusel ja oli enne touch'i tänavalt nähtav. Mängija surma järel puudus lind ~46 s pärast loomist. Taimer on usutav põhjus, aga pidevalt elus lähedal püsiva mängijaga on vaja eraldi kontrolli. ID 188 väljas tapmine tühjendas arvestuse pärast välist update touch'i. Enne igasugust touch'i tapmine, ärkamine ja varajane spawn aktiivse jobiga on testimata. Ülevaataja kontrollis koodi, summary 5/5, bash -n ja kahte keelatud lipukombinatsiooni. Mängutulemused kohaliku raporti põhjal.

## E1c.2 ülevaatus – PASS logianalüüsile

[Raport ee4e236](https://github.com/pyhak/HitchcocksBirds/blob/ee4e23665cdbe02d9a46715aa74c20463e9c3ee0/docs/reports/E1c.2.md). Ülevaataja käivitas 11/11 Python-testi ja kontrollis hilinenud surma pärast reset'i. Kuue rea kokkuvõte eristab ID 180 kadumist 46,288 s järel ning ID 188 väljas tapmist. Pidev mängija kohalolek ja kadumise põhjus on tõendamata. Skripti edukas väljumine kinnitab käivituskontrolli, gameplay tulemus tuleb eraldi hinnata.

## E1c.3 ülevaatus – PASS ettevalmistusele

[Raport 1e96887](https://github.com/pyhak/HitchcocksBirds/blob/1e9688775e41e28e7f9fdee61b1e76f627b57273/docs/reports/E1c.3.md). Ülevaataja käivitas 18/18 Python-testi ning bash -n. Kohalik raport kinnitab MCS build'i. Kasutaja reaalses katses laadis mod ja loodi ID 176, indeks 0, (239.50,49.15,-877.50), 50.15 ploki kaugusel. Begin present=1 timer=896, 0,565 s hiljem interrupt clock-gap. Püsimist ei mõõdetud. Logis on Selected rida kahe tühikuga, parser ootab ühte.

## E1c.3 esialgne mängijakatse – INCONCLUSIVE

Haru `feat/e1b-single-bird`. Repo juurest tavalisest graafilisest terminalist, Steam avatud:

```bash
bash tools/trial.sh prototype --early --hold-test
```

Vali värske Offline Pregen06k01. Pärast STARTUP OK mine väljapoole POI 80 ploki puhvrit (enne katset konsoolis `tp 247 42 -985 n`). Lähene väljast jalgsi, varjatud valiku koht oli (247,39,-940). Püsi elus läheduses. Pärast valikut väldi pausi, teleporti, maja triggerit ja linnu tapmist. Terminal kuvab automaatselt HOLD PASS/FAIL/INCONCLUSIVE. Jaga ainult seda ühte rida; alglogi jääb kohalikuks. Mängutesti ajaks ei ole Codexi sessiooni vaja.

## Aktiivne ülesanne E1c.3a – parandada kaks konkreetset testiprobleemi

Haru `feat/e1b-single-bird`, baas 1e96887. Ainult HoldTest ja hold_summary. Ära käivita mängu. 
- Selected logi kahe tühiku tõttu ei sobi parseriga. Tee vorming ühtlaseks ja parser tolerantseks vana ning uue logi suhtes. Lisa päris logivorminguga regressioonitest.
- Clock-gap juhtumi puhul erista logis konkreetne katkestuse tingimus (frame delta, wall delta, active delta, tick age, drift) ning turvaline mõõdetud arv. Säilita PASS-i eeltingimused. Ära käsitle pelgalt ühe sleeper volume'i tick-paigalolekut mängu pausina, kui mänguaeg jätkub ja maailm/identiteet/tegelik lähedus on kontrollitud; põhjenda, kui jätad kontrolli alles. Ära tee kadumise põhjust kindlaks taimeri põhjal üksi.
- Loe säilinud ID 176 kohaliku logi lühikest taastamisjada, kui see on kättesaadav, ära loe toorlogi mudelisse. Raporteeri kas pärast interrupti lind kadus, mis taimeriga, kas oli update touch. Märgi teadmata, kas elus mängija püsis lähedal.
- Üks build, üks offline testikäsk, raport kuni 8 rida, commit ja push. Mängutesti teeb kasutaja pärast seda oma terminalis. Ära muuda modi mängukäitumist.

## Üldine limiidi kokkuhoid

Tee üks väike ülesanne korraga, eelisjärjekorras Sol Medium. Ära ekspordi pikka IL-i ega toorloge mudeli konteksti; filtreeri vajalikud read. Kasuta olemasolevaid tulemusi ja skripte. Väldi korduvaid täisskaneeringuid ja ekraanitõmmiseid. Testide detailid jäävad lokaalsetesse logidesse. Teata tegelikest tulemustest lühidalt. Jätka varasemast commit'ist, kui töö katkeb limiidi tõttu.
