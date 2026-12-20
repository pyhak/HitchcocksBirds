# Hitchcock’s Birds – tööjärg

## Aktiivne – alpha.2 omanikule mängimiseks (20.12.2026)

Omaniku otsus pärast d068a0b. E6.5 puudele maandumise ja okstel istumise visuaalne viimistlus jääb hilisemaks. Jäta olemasolev toimiv käitumine alles. See otsus asendab arendusharu PROGRESS-i ja issue'de varasema testijärjekorra.

1. Kasuta olemasolevat 0.1.0-alpha.2 ZIP-i. Kontrolli SHA-256 vastavust PROGRESS-ile. Koosta eraldi kohalik mänguvalmis koopia, kus HitchcocksBirds.cfg on all-birds-test.cfg (kõik 7 moodulit). Säilita algne ZIP ja conservative.cfg. Anna omanikule üks käsk või käiviti, mis jätkab sama eraldatud profiili ka järgmisel käivitusel. Ära lülita tavalisel mängimisel sisse --quest, --perf ega muid katseabilisi.
2. Claude teeb ühe lühikese kontrolli eraldi prooviprofiilis. Kinnita logis kõik moodulid, uue maailma käivitumine, välislinnud, salvestamine ja sama maailma uuesti laadimine. Codex mängu ei käivita. Paranda enne üleandmist ainult mängimist takistavad vead (krahh, katkine salvestus, vale profiil, humanoidzombid või blokeeritud põhiülesanne). Anna paketi asukoht, käivitusjuhis ja teadaolevad puudused kohe omanikule.
3. Ülejäänud mõõtmised, kaugmürsu plokikahju, visuaalne viimistlus ja pikemad katsed jätkuvad pärast esimest mängukorda. Kaupleja ülesandeid saab omanik proovida mängides. Jäta varasemad tõendamata kontrollid avatuks. Avalikku väljalaset ega merge'i ei tehta.

## 20.12.2026 – SP alpha proovipakett pärast 09050e5 (varasem)

**Alpha prioriteet – hulkuvad zombid.** Omaniku tähelepanek 20.12.2026 – hulkuvad zombid on veel lindudega asendamata. Pärast pooleliolevat katset kontrolli tegelikult laaditud profiili ja [HB] config logi. Haru cfg jätab sources vaikimisi välja. Kontrolli, et linnukeskse proovipaketi käivitus aktiveerib sources ning testija saab üheselt aru, milline profiil töötab. Erista uued ja salvestusest taastunud vaenlased. Logi esimeste humanoidzombide klass ja allikas, kui neid tekib. Kontrolli eraldi üksikuid päeva- ja ööbioomi zombisid, POI-väliseid tänavaid, territoriaalseid spawne ning mängu enda loomulikku rändhordi. Üksikud zombid asenduvad nüüd looduses istuvate ja lendavate lindudega. Rändhord on eraldi lendav linnuparv. Kui mõni allikas lipsab läbi, paranda seda loomise hetkel. Ära kustuta valimatult juba olemasolevaid üksusi. Tavaloomad ja NPC-d peavad säilima. Vastuvõtt eeldab päriselt käivitunud rändhordi, kinnitatud linnuasendust ilma topeltparveta ja 0 uut humanoidzombit kontrollitud allikatest. Tühi spawnwandering katse ei ole PASS. Lisa profiil ja tulemused PROGRESS-i.

**E6.5 – Looduses elavad linnud (kinnitatud 20.12.2026).** Asenda üksikud bioomi zombid lindudega 1:1 olemasoleva spawnieelarve sees. Muuda senist `SpawnRoute.Biome → Suppress` lahendust. Algkäitumise kaalud on 35% puu otsas, 30% elektripostil, aial, autovrakil või kivil, 25% kõrgel tiirutamas ja 10% ühelt istekohalt teisele lendamas. Kontrolli tegelikku tuge, vaba ruumi ja ligipääsu õhust. Sobiva toe puudumisel vali sama linnu jaoks teine ohutu koht või tiirutamine. Väldi nähtavat ilmumist, puutüve sisse sattumist ja täiendavaid spawne. Puudel istujad võivad vahel endast hääle või tiivasahinaga märku anda. Tiirutaja võib mängijat märgates laskuda ja rünnata ning harva kohaliku linnuhüüuga naabreid äratada. Kasuta olemasolevat piiratud alarmi. Ära kutsu lisaparve. Rändparved (10–20), scout, POI arvestus ja Blood Moon jäävad eraldi. Kontrolli kaalude valikut testides ning mängus metsa, lagedat ala ja teeserva, sh toe hävimist ja jõudlust.

**E6.6 – Screameri hääl (kui lihtne).** Kontrolli kohaliku mängu Screameri heliviidet. Kui mängu olemasoleva ruumilise heli esitamine on lihtne, mängi see üks kord scout-linnu asukohas 20-sekundilise hoiatuse algul (`src/General/Flocks.cs`, pärast edukat SpawnScouts registreerimist). Kasuta ainult heli. Väldi topeltkutset ja eralda heliviga spawni veateest, et see ei käivitaks vanilla screamerit. Tavalinnud seda häält ei tee. Säilita olemasolev ScoutTick, katkestus linnu surmal ning parve piirangud. Kontrolli mängus heli suunda, ühekordsust ja tapmist enne kutset. Kui lihtsat heliviidet pole, jäta senine käitumine alles ja dokumenteeri leid. Ära paki mängu helifaile kaasa ega blokeeri alphat.

**Toored munad.** Iga söödud toores muna annab 75% tõenäosuse haigestuda düsenteeriasse. Kasuta mängu olemasolevat düsenteeriaefekti ja üht loosimist muna kohta. Ära liida 75 protsendipunkti olemasolevale riskile. Keedetud munad ja munaga valmistatud toidud jäävad muutmata. Kontrolli efekti ja kuvatavat riski ning veendu, et muna kasutamine retseptis haigust ei põhjusta.

Jätka feat/hb-roadmap värskeimast seisust. Allpool on ülevaataja tehnilised valikud kohaliku proovipaketi jaoks. Eelmine R1–R6 järjekord on taustaks. Proovipaketi saab teha enne kaupleja käsitsi katset, sest seda paketti vajataksegi testiks. Avaldamist, tag'i ega main-i merge'i ei tehta.

1. **Nimi ja pakend.** Kasuta Hitchcock's Birds, ID HitchcocksBirds, ModInfo 0.1.0, kohalik ZIP HitchcocksBirds-0.1.0-alpha.1.zip. Uuenda kausta, skripte, kirjeldust, README-d ja vanale ID-le viitavaid kontrolle. Hoia cfg ja salvestuse nimi ning vorming alles. Väldi vana ja uue modi korraga laadimist. Käivita pärast muudatusi tools/check.sh, kontrolli ZIP-i sisu, SHA-256 ja täpselt selle paketi laadimist eraldatud profiilis.
2. **R1 eranditee.** Spawner.Fallback kasutab GetHeight kontrollimata tulemust ja erandi järel võib alles jääda algne sisepunkt. Kontrolli, kas tee on kättesaadav, testi puuduvat tuge, laadimata tulpa, kõrguspäringu erandit ja hävinud katust. Kontrolli positsiooni enne loomist, vajadusel lükka loomine ohutult edasi koos vanilla arvestusega. Ära kaota ega dubleeri Clear-kohta. Märgi Air ja viimase varutee runtime eraldi.
3. **Jõudluskatse.** Säilita 1:1 koguarv. Eralda EarlyPolicy.Decide'i EarlyRadius olemasolevast 80 ploki HoldRadiusest, mida kasutab Hold. Proovi 50 vs 80 plokki samal linnaplaadil, samal liikumisteel, võrdse soojenduse ja 4 × 30 s akendega. Mõõda p95/p99, elus lindude arvu, Zom ja direktori keeldumisi. Lisa võrdlus sarnase aktiivsete olendite arvuga. Suurel plaadil võib kõigi mahtude kaugus POI piirini olla korraga null. Kui raadius ei aita, järjesta eelloomine mahu kauguse ja tänavalt nähtavuse järgi. Piira ainult ennetavat tööd. Aktiivne quest, vanilla touch ja pooleliolevad slotid peavad toimima. Kontrolli enne maja puudutamist nähtavaid linde, saabumist ja reload'i. Jäta 80 vaikimisi kuni väiksem väärtus annab mõõdetava kasu ilma nähtava hilinemiseta.
4. **R5 ja hordid.** Kasuta PROGRESS-i parandatud stay-within marsruuti. Kontrolli eriti rally järel 0–12 ploki juures, kas tänavalt on linnud kättesaadavad aktiivse ülesandega, ilma majja sisenemiseta. Too tõend viimase liikuva linnu märgist ja ülesande olekust. Testi entry eraldi päris klaasiga tavaajal. Jälgi loomulikku öist rändhordi ning quest/event allikaid. Blood Moon'i puhul logi eraldi tegelik kaugmürsu liik, lask, tabamus ja ploki HP. woodFenceSheet löögid tõendavad lähirünnakut, sülitamine on veel tõendamata. Erista maxAlive tegelikest spawnidest.
5. **Kohalik testiprofiil.** Shipped cfg jätab praegu ainult general sisse. Hoia konservatiivne cfg, lisa eraldi selgelt märgitud katseprofiil kõigi linnumoodulitega, sh sources ja bloodmoon. Testi koosmõju uues trial-maailmas. Raporteeri täpselt millise profiiliga omanik saab proovida linnukeskset mängu, millised riskid jäävad ja kuidas taastada algseis. Käsitsi testiks lühike Clear ja Fetch+Clear koos auhinnaga kontrollleht. Märgi PROGRESS-i ja RELEASE-CHECKLIST-i allesjäänud tõendamata osad. Tee väikesed commit'id ja push. E10 tuleb pärast SP põhikontrolle.

## 20.12.2026 – E2–E9 järelkontroll (varasem)

Jätka **olemasoleval harus `feat/hb-roadmap`**, raporti baas cc9cf13. Ära alusta uuesti E2.1-st ega merge'i main-i enne kontrolli. Loe haru docs/PROGRESS.md ja docs/RELEASE-CHECKLIST.md. Claude'i offline C# 107/107 ja mängutestid on raportipõhised; ülevaataja kontrollis GitHubi koodi ja raporteid, ei korranud mänguteste. SP alpha on eesmärk, väljalase NO-GO. Ülesannete järjekord on allpool; sõltumatud testid võib teha paralleelselt ühe kirjutaja reeglit järgides. Alles tegema jäävad ka algse ROADMAP-i täitmata AC-d.

1. **R1 – POI välispinna invariant (P0).** `src/General/Spawner.cs`: 30 s SpawnDeferLimit ja Fallback lubavad linnu originaalses sisepunktis (raportis linnaplaadil 27). Asenda see laaditud ja kontrollitud välispinna või välisõhus ohutu saabumiskoha valikuga; kui veel pole, säilita vanilla slot ja oota/retry, ära loo siselindu ega kaota Clear-arvestust. Kontrolli ka juba reserveeritud, hävinud toe ja ülekoormatud skanni juhtumeid. Test: sama suur linnaplaat + torn, 0 humanoidi, 0 sisemist sleeperit, 0 slotikadu; kill/reload/reset. Kui sobiva pinna leidmine võimatu, diagnoosi konkreetselt ja hoia funktsioon piiratud, mitte näiline PASS. 
2. **R2 – sõltumatud lülitid ja spawn-baas.** `Sources.RouteOn` lubab Blood Moon'i ka `sources=on,bloodmoon=off`. Tee lülitid tõesti sõltumatuks, sh scout/flock sõltuvused; vaikimisi väljas olev testimata moodul ei tohi kaudselt sisse lülituda. Lisa konfiguratsioonimaatriksi testid ning kontrolli osalist patch-installi ja fail-closed käitumist. Ära lülita kõiki mooduleid vaikimisi sisse.
3. **R3 – Blood Moon (P0).** Kõigepealt puhas vanilla samal build'il, kõrgem GameStage, zombie spawn lubatud, Blood Moon lubatud, mängija elus, väljaspool kaitstud algusala, god/dm väljas; kontrolli direktori tegelikku wave/party/active-count/logi, mitte ainult settime või punast taevast. Seejärel sama seed/stage modiga, ainult bloodmoon on, ilma parveta. Mõõda loodud üksuste arv/klass, tegelikud ründeefektid ja plokkide HP enne/pärast. Madal/keskmine/kõrge stage; wave lõpp/cleanup. Kui vanilla ise ei spawni, ei ole moditest PASS ega FAIL: leia põhjus või BLOCKED. 
4. **R4 – spawn-budget ja rändparved.** Mõõda vanilla aktiivne cap ja direktoriga seotud arvestus eraldi POI-, roaming-, scout- ja Blood Moon lindudele. Võrdle sama stage'i hordi ilma aktiivse parveta ja parvega. Esmalt kasuta piiratud eraldi modipoolset eelarvet ja lükka uusi roaming/scout-laineid Blood Moon'i ajal edasi, säilitades elus võitlevad linnud; ära tõsta globaalset MaxSpawnedZombies limiiti ega välista kõiki linde arvestusest. Tõesta tavapärane ajastatud 10–20 linnuga möödalend, reageerimine ja ohutu cleanup; testi ka native wandering/quest/event allikaid ja väldi native+custom topeltparve. 
5. **R5 – quest ja klaas.** Viimase elava liikuva linnu kollane/punane marker, tegelik trader-issued Clear ja Fetch+Clear koos auhinna kättesaamisega; torn ja rally reset. Klaasi puhul logi päris ploki HP/avamist ning linnu läbitud ava; tervest seinast läbimist ei tohi toimuda. 
6. **R6 – SP alpha gate.** Sama seed'i, koormuse ja seadistustega vanilla/mod jõudlus; p95 frame/tick, mitte üks FPS näit. enabled=off, puhas eemaldamine eraldi test-save'is; kontrolli abrupt-exit ka enne flush'i ja rikutud faili recovery. Uuenda checklisti iga AC kohta, testimata funktsioonid off. Pärast R1–R6 PASS-i tee alpha pakett lokaalselt ja küsi omaniku playtesti; ei publitseeri ega tag'i. Soovitatud nimi Hitchcock's Birds, tehniline ID HitchcocksBirds, versioon 0.1.0-alpha.1 (omaniku kinnitus; nime vahetuse config/save mõju kontrollida; kui ModInfo nõuab numbrilist versiooni, kasuta 0.1.0 ja alpha paketis).
7. **R7 – edasi.** Dedicated server/teine klient ja E9.1 loomavõitlused pole SP alpha eeltingimused; ära installi serverit ilma omaniku loata. Loomavõitlus valikuline ja vaikimisi off, alles pärast P0 ja SP gate'i. MP-d ära väida toetatuks enne E8.2.

Pidev töö: väikesed commit'id, push, PROGRESS ledger, testide tõend. Limiidi säästmiseks üks sihitud build + offline testipakett, korduv mängukäivitus ainult siis, kui uus tõend vajalik. Pärast kahte ebaõnnestunud sama stsenaariumi katset märgi põhjus ja jätka muud sõltumatut tööd. Ärge muutke kasutaja päris save'e ega mängu originaalfaile.

## Aktiivne töökorraldus (alates 19.12.2026)

**Kehtiv ülesannete järjekord ja vastuvõtukriteeriumid: [ROADMAP.md](ROADMAP.md).** E1 on main-i ühendatud, sh PR #1. Vana E1c.3a ülesanne on lõpetatud ja asendatud uue tööplaaniga. [Claude'i E1 kokkuvõte](E1-seis.md) kirjeldab katseid ning piiranguid.

- Enne muudatusi kontrolli git status, origin, fetch ja loe `git show origin/main:docs/WORK.md` ning `git show origin/main:docs/ROADMAP.md`. Alusta E2.1 uusimast main-ist harus `feat/hb-roadmap`, või jätka olemasolevat sama plaani elluviivat haru. Säilita kohalikud muudatused, ära kirjuta üle teise agendi tööd. Üks kirjutaja korraga.
- **Claude, Codex või muu agent võib järgmise valmis tööpaketi kohe ise ette võtta**, kuni kasutaja peatab või tekib reaalne turva-/andme-/disainiblokeering. Ülevaataja luba iga paketi järel ei ole enam nõutav. Blokeeritud sõltuvused märgi eraldi, jätka sõltumatut tööd. Runtime-kontrollimata funktsioonid jäävad opt-in, kuni vajalik gate läbitud.
- Loo arendusharus `docs/PROGRESS.md` (E2.1). Uuenda iga tööpaketi järel: ID, olek, tõend, commit (või eelnev commit + diff), järgmine ID, võimaliku blokeeringu põhjus. Raportid eesti või inglise keeles, lühidalt; VERIFIED/PENDING-RUNTIME/BLOCKED eraldi. Varasemaid raporteid ära kirjuta ümber.
- Tee väiksed commit'id ja push'i aktiivsele arendusharule. Ära tee force-push'i ega merge'i main-i/release'i ilma omanikuta. Limiidi lähenedes tee korras checkpoint ja push; pärast saab teine agent samast seisust jätkata. Git ei käivita agente automaatselt.
- Mängu käivita lubatud eraldatud trial-profiilis, mitte kasutaja päris save'is; kui võimalik, testi mitut seotud funktsiooni ühe jooksuga. Kasuta automaatteste, filtreeritud logikokkuvõtteid ja olemasolevaid skripte. Staatiline test ei tõesta gameplay'd; põhjalik runtime gate on etapi lõpus. Pärast kahte ebaõnnestunud sama stsenaariumi katset dokumenteeri põhjus, jätka muu tööga.
- Repo on avalik. Ära lisa mängu DLL-e, dekompileeritud lähtekoodi, mängu originaalvarasid, isiklikke andmeid, toorloge, salvestusi ega kohalikke absoluutseid kodukatalooge. Ei muudeta mängu originaalfaile.
- Varasemad mängulisuse valikud (10/80 plokki, 2 saabujat) jäävad esialgseks seadistatavaks baasiks; rakenda uue plaani kriteeriume, mitte uusi püsivaid piiranguid. Täiesti uued mängudisaini otsused, mis muudavad kinnitatud eesmärke, vajavad omanikku.

## E1 ülevaatus – prototüüp vastu võetud, E2 avatud

Claude'i E1d.1–10 tulemused on sisuliselt suur edasiminek: kaheksa välislindu, varajane nähtavus, saabumislend, püsimine, Clear ja kohtade taastamine on kohalike mänguraportite järgi testitud ühes POI-s. PR #1 on merged; E1d tipust a42019d kuni main-i võrdlus näitas ainult dokumentatsioonimuudatusi. Ülevaataja jooksutas E1d tipust 22/22 Python-testi ja `bash -n tools/trial.sh` (PASS); C# build ja mängukatsed on Claude'i raportite, mitte sõltumatu korduskatse põhjal. Tootevalmis mod ei ole veel olemas.

E2 peab enne üldist sisse lülitamist lahendama ühe maja/ühe POI globaalse oleku, humanoid-fallbacki, top-only skanni, multi-POI salvestuse, püsiva variandivaliku ning tegeliku koha märgise (E3). E4–E9 täielik järjekord on ROADMAP-is. Täpsed katsed, otsused ja piirangud [E1-seis.md](E1-seis.md).

## Varasemate etappide ajaloolised ülevaatused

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

