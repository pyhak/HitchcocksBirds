# E1b.1 – taastamine ja Clear-ülesanne

V3.5.0 (b16), Linux, Mono, HarmonyX. Lähtecommit 367f5bbfb34362ad6b6be0747e351c0be6a741ac, tööjuhis origin/main 5125da0. Kasutasin olemasolevat E1a testikoopiat ja E1b Pregen06k01 salvestusi. Maja house_burnt_01 (228,38,−892), pööre 0, ala 2, min (245,49,−878), max (250,50,−871). Mõlema režiimi jaoks sama MCS pakend, kaks lubatud modi, EAC väljas ja /trial/user.

## Taastamise kontroll

RecoveryDiagnostics.Sample vaatleb kord sekundis kohalikus maailmas ala olekut, sealhulgas vana kirje olemasolu World.GetEntity järgi. Tick postfix loendab tegelikke tick'e. Sleepereid ega taimerit diagnostika ei muuda. E1a vaatlus registreerib Spawn, AddEnemyToWorld, EntityDied ja Reset.

**VERIFIED staatiliselt.** SleeperVolume.Touch(World,EntityPlayer,bool,ETriggerType) kirjutab tavapuudutusel ticksUntilDespawn=900 (hasPassives korral 200). Tick(World) kontrollib isSpawned olekut ja respawnMap kirjet, kuid jätab pendingSpawnMap kirjed puuduva entity kontrollist välja. Tick kutsub taimeri nullil Despawn, mis kutsub CompletePendingSpawns (tühjendab pendingSpawnMap ja lõpetab ootel operatsioonid). UpdatePlayerTouched võib pärast isSpawned lipu nullimist uuesti moodustada respawnList'i. SleeperVolume.Read/Write ei salvesta pendingSpawnMap'i ega isSpawned lippu. See seletab, miks salvestuse laadimine võib aidata.

**VERIFIED vanilla lühike katse.** Alguses tänaval `tp 247 42 -900`, testimaailma `sleeper r` ning `tp 247 49 -874`. ID 185 zombieNurse tekkis indeksil 1, num=1, map=match; ärkas. Seejärel `tp 400 42 -1100`, 6 s ooteaega pärast 2 s laadimispausi, tagasi tänavale 6 s, siis uuesti alasse. Käskude vahed 9,1 s ja 9,2 s. 148,5 s juures puudus ID aktiivsest maailmast, ticksUntilDespawn=596, pending=1, ops=1, spawned=True. Alasse jõudmisel 151,6 s juures taimer 900 ning sama puuduv ID, pending=1 ja num=1. Uus Touch toimus, uut Spawn sündmust ei tulnud.

**VERIFIED vanilla pikem katse.** Samast algalast eemaldumine 63,2 s (60 s ooteaega pärast teleportimise laadimispausi). 206,5 s juures trigger=Passive, spawned=False, pending=0, ops=0, vana ID veel kaardil. Tänavale naasmine ja 9,2 s hiljem algala sisenemine taastas zombieNurse'i indeksil 1 ID 190 all, vana ID 185 eemaldus. GS=1 ja count=1.

**VERIFIED prototüüp.** Samad käsud ja pausid. Esmavalik ID 188 zombieTomClark → animalZombieVulture, indeks 1. Lühikese eemaloleku käskude vahed 9,2 s ja 9,2 s. Tagasi algalal 132 s juures ID 188 puudus aktiivsest maailmast, pending=1, ops=1, despawn=900, num=1, spawned=True. Pikemal eemaldumisel (63,2 s) taimer lõppes ja pending=0, ops=0, spawned=False. Tagasi algalas 212,2 s juures tekkis ID 194, old=188, sama zombieTomClark retsept, sama indeks ja (240.50,49.15,−877.50). Kaardil oli ainult uus ID. Lind jäi magavaks ja sleeper-lipp säilis.

**INFERRED.** Selles katses oli tegu vanilla taastamise viivitusega, mis sõltub puudutustest ja pendingSpawnMap elutsüklist. Prototüüp ei vaja selle vea tõttu eraldi respawn'i. Kui E1c laseb väljas olevat lindu varakult aktiveerida, tuleb mõõta ka puudumise järel puudutuse kordamist. Aktiivne quest võib kuni uue taastamiseni olla pooleli. Taimeri jõuga muutmine ei ole selles etapis põhjendatud.

## Aktiivne Clear-ülesanne

**VERIFIED.** QuestTrial asendab ObjectiveRandomPOIGoto.GetPosition sees vaid GetRandomPOINearWorldPos väljakutse tagastatud POI valiku, juhul kui eraldi HB_E1B_QUEST=1 ja tier1_clear, tier 1, kohalik Pregen06k01 õige maja. Enne valikut kontrollib DynamicPrefabDecorator.ValidPrefabForQuest vanilla quest tag'i, lockout'e ja biome filtrit. Algne GetPosition jätkab QuestPrefab, PositionData, FinalizePoint ja nav-objekti loomist. Muu valiku korral jääb vanilla meetod alles.

Konsooli givequest tier1_clear loodud job valis The Owens Residence. ObjectiveRandomPOIGoto=True/3 ja HUD näitas Activate Rally Point. See on tegelik vanilla ülesanne konsooli kaudu. Kaupleja dialoogist hankimist ja auhinna kättesaamist tuleb eraldi kontrollida.

Enne rallipunkti tapmise katses ärkas ID 194 ja tappis testitegelase. Pärast respawn'i kasutasin debug God režiimi üksnes katse liikumiseks ja ellujäämiseks, Dev: Instant Death Pistol (gunHandgunPistolAdmin) ja 9mm ammo. See on vanilla ranged item (Data/Config/items.xml, Action0=Ranged), kahjustus toimus mängija lasust. Konsooli kill ega sunnitud Clear käsku ei kasutanud. ID 194 taastus pärast taimerit ID 198-na teise lubatud välispunkti (249.50,50.15,−883.50). ID 198 ründas väljas mängijat ja püstolilasud tapsid ta 476,3 s juures positsioonil (247.01,43.27,−899.97), väljaspool algala ja maja piire. EntityDied logis mapped=False, sleeper=True, ClearedUpdate andis cleared. ClearSleepers=False/0, RallyPoint=False/2 jäid muutmata.

**VERIFIED.** Rallipunkti aktiveerisin mängus E-klahviga aia juures. HUD-is Stay Within ja Clear Areas, 527,5 s juures registreerus ala Reset, ObjectiveRallyPoint=True/1, ClearSleepers=False/0, remainingVolumes=10. Enne rally't tühjendatud ala läks uude populatsiooni. Stay Within=True/2. Vanillaga alade läbimiseks kasutasin konsooli teleporti, kuid lasin vastased relvaga, kasutades päris kahjustuste ja surma sündmusi.

**VERIFIED.** Ülejäänud vanilla alad puhastasin mängus Dev: Instant Death Pistoliga. Kaks vanilla vastast kadusid vahepeal aktiivsest maailmast. Pärast eemalolekut ja sama ala uuesti puudutamist taastus burnt zombie (206 → 207) ning vanilla vulture (204 → 208). Need tapeti relvaga. Tühjendamata alade arv vähenes 10 → 2. Ala 1 on konfiguratsioonis 0–0 ja sai pärast puudutust tühjaks. Ala 2 valis uue vanilla vastase indeksil 2 ja lõi linnu ID 209 asukohas (249.50,50.15,−883.50). Alles oli üks ala.

**VERIFIED.** Data/Prefabs/POIs/house_burnt_01.xml ShowQuestClearCount=1. HUD-is ilmus kollane ala marker ning RecoveryDiagnostics näitas ObjectiveClearSleepers.SleeperNavObjectList aktiivset kirjet (247.50,49.50,−874.50). See oli algala keskpunkt (linnust ca 9,2 m XZ kaugusel). Kollane marker ei juhata välise linnu juurde. Linnu magamise ajal punast ikooni ei näinud. Rusikalöök vähendas linnu elu 29 → 22 ja äratas ta, logis sleeping=False, target=171 ja flightTarget=171. Kompassile ilmus punane ikoon. NavObjectManager.GetNavObjectByEntityID näitas aktiivset objekti, mille GetPosition väärtus liikus koos linnuga (logis Unity lokaalsed koordinaadid). Data/Config/nav_objects.xml clear_sleeper nõuab QuestBounds ja Sleeper tag'i. Kogu liikumistee markerit väljaspool POI piire ei kontrollinud.

**VERIFIED.** Liikusin välispinnalt hoone kõrvale POI territooriumile (234,42,−890). Püstolilasuga suri ID 209 positsioonil (234.12,43.70,−890.17), sleeper=True ja mapped=False. ClearedUpdate registreeris cleared. 2627,2 s juures ObjectiveClearSleepers=True/0, POIStayWithin=True/2, remainingVolumes=0, ObjectiveReturnToNPC=True/2. HUD vahetus Clear Areas ülesandest Talk to Trader ülesandeks. Clear ja rally reset PASS. Konsoolist antud jobil ei olnud valitud kauplejat, seega ObjectiveInteractWithNPC ja reward/quest terminal state jäid UNVERIFIED.

## Taastamine kaotatud välispinnaga

**VERIFIED.** Varasema katse käigus taastus lind 194 → 198 sama indeksi ja zombieTomClark retseptiga, kuid kolmandalt kandidaadilt (240.50,49.15,−877.50) neljandale (249.50,50.15,−883.50). Täpne põhjus jäi mõõtmata, mistõttu seda ei saa lugeda kontrollitud plokikahju katseks.

Pärast Clear Areasi lõpetamist alustasin eraldi kahjustatud pinna katset sleeper r abil. Selle katse lähtestus ei kuulu Clear tulemuse hulka. Kasutasin vanilla Dev Hammer of God relva, et lõhkuda neljanda välispunkti juures olev tugikonstruktsioon.

**INFERRED lahendus.** SingleBird.Choose jätab algse retsepti respawnMap.className väljale. Selle tõttu on taastamise hetkel esialgse fallback'i ja juba asendatud linnu eristamine võimatu. RespawnData.className ja spawnPointIndex serialiseeritakse SleeperVolume.Write/Read kaudu. Esimene väike kandidaat on salvestada õnnestunud asenduse korral sama vanilla kirje className=animalZombieVulture, säilitada indeks ja ID. Enne muutmist tuleb kontrollida BlockSleeper.ExcludesWalkType ja EntityAlive.GetSpawnWalkType mõju taastamise alguses, sest Spawn teeb selle kontrolli enne tehase kutset. Vajadusel säilitada algne klassiresept ja lind eraldi andmena, mille võti on maailm, POI, volume ja spawn index ning elutsükkel (reset loob uue). See oleks vajalik ka tulevase GameStage-põhise variandi säilitamiseks.

Taastamisel valideeri kõigepealt alternatiivsed pinnad. Kui neid pole, kasuta sama olemasoleva Spawn tee raames kontrollitud vaba välisõhupunkti POI läheduses. Linnu identiteet ja vana ID eemaldamine peavad jääma vanilla omandusse. Õhus taastamise puhul peab lind reaalselt lennata saama, mistõttu ei tohi rakendada pimedalt magavat pose'i õhus. Piiratud korduskatsete järel, kui ka vaba õhuruumi pole, on vaja disainiotsust erakorralise vanilla kontrollitud sisepunkti kohta. See säilitaks linnuliigi ja Clear võimaluse, kuid rikuks välispinna eesmärki. Alternatiiv on kasutajale nähtav taastamise või questi lähtestamise võimalus. Ära jäta ootel vastast lõputult märkamata, ära märgi teda surnuks ja ära lisa teist entity't. Selles ülesandes suuremat püsimälu muudatust ei teinud.

## E1c minimaalne plaan

- Jätkata sama maja ja ala 2 ühe arvestusliku valikuga tervel pinnal.
- Mõõta varase puudutuse minimaalne koht vanilla spawn-valiku hetkeni ja valida sobiv hetk, mis ei aktiveeri grupi triggerit ega skripte.
- Kasutada olemasolevat numSpawned/respawnMap/pendingSpawnMap arvestust. Kontrollida esmalt tänavalt nähtavust, loomulikku saabumist ja varase surma mõju enne ning pärast rally't.
- Säilitada Vanilla taimerikäitumine, mõõta kiiret naasmist ja vähemalt 63 s eemalolekut, sealhulgas aktiivse questi korral. Kollase markeri asukoha korrigeerimine vajab eraldi testi.
- Muutunud pinnal taastamine, multiplayer ja torn jäävad piiratud prototüübi riskideks.

## Testiprofiil

Kasutasin `tools/trial.sh vanilla --resume "$run"` ja `tools/trial.sh prototype --quest --resume "$run"` sama olemasoleva testikoopia all. Profiilid olid varasema E1b vanilla ja prototype katsesalvestused, mille sleeper-populatsioon lähtestati enne võrreldavat katset. Skript lubab ainult sama testijuure run-kataloogi, kontrollib mode'i (vana logi või mode fail), Pregen06k01 salvestust, õigusi ja linke, säilitab varasema logi ning lukustab testijuure jooksu ajaks. Pakendi ja käivituse allowlist kehtib igal jooks/taaskäivitusel. Algne mäng ja päris salvestused ei olnud kirjutatava failisüsteemina kättesaadavad.

Kahjustuskatse esimese jooksu ID 215 suri haamrilöökide ajal (surm registreerus õhus), mistõttu selle taastamist ei saanud mõõta. Järgmine lähtestus valis samas XZ veerus ühe ploki võrra madalama pinna (249.50,49.15,−883.50) ID 217 jaoks. See näitab, et Perch uuesti mõõdab toetuspinda. Järgmises katses eemaldun enne ploki töötlemist, et vältida linnu tapmist.

ID 217 kadus aktiivsest maailmast ning 60 s eemaldumise järel oli pending=0, spawned=False, map=217/1/zombieJoe/missing. Katuse juurde naasin kõrgusel 52, algala veel puudutamata, ning lõhkusin ühe katusetüki. Ala uuesti puudutamisel taastus lind ID 218 samal (249.50,49.15,−883.50) punktil, sama indeks ja klassiretsept. Lõhutud plokk ei muutnud just seda tugipinda kehtetuks.

**VERIFIED testid.** MCS build õnnestus ja pakend sisaldas kahte lubatud faili. Mõlema režiimi graafiline käivitus läbis startup kontrolli ja diagnostika registreerus. Python summary 5/5, TestSlot.cs ning bash -n tools/trial.sh läbisid kontrolli. SDK ja dedicated server jäävad UNVERIFIED.

**VERIFIED alternatiivne toetuspind.** Järgmisel eemaldumisel ID 218 puudus, pending=ops=0. Lõhkusin haamriga samas katusenurgas põrandat, kuni tekkis nähtav avaus. Tagasi algalasse jõudes 3021,3 s juures valiti taastamisel sama XZ veeru alumine kehtiv tabamus (249.50,48.15,−883.50). ID 219, indeks 1, zombieJoe retsept ja map=match, vana ID eemaldatud. Lind oli algselt passiivne ja magav. Alumine tabamus võib olla avatud katuseava all siseruumis. Perch välisruumi nõuet tuleb seetõttu hiljem täpsustada. Kõigi pindade kehtetuse korral humanoidi taastamise risk on lähtekoodis kontrollitud, kuid selle parandamine vajab eespool kirjeldatud identiteedi lahendust.

Kõigi nelja kandidaadi kehtetuse korduskatse jäi **UNVERIFIED**. Graafiline klient lõpetas pärast järgmist eemaldumist ja pinnale naasmist SIGSEGV-ga, enne kui jõudsin viimase toe eemaldada. Põhjus jäi tuvastamata. Varem mõõdetud Clear ja taastamise katsed on lõpetatud. Prototüübi all-invalid fallback vajab enne üldistamist parandust. Vale režiimiga profiili jätkamine lükati tagasi, eelmine logi säilis.
