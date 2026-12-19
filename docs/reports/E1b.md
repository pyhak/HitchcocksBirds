# E1b – üks väline raisakotkas

Linuxi klient V3.5.0 (b16), Mono ja HarmonyX. Lähtecommit 7e59596, tööjuhis origin/main 0de27d2. Kontrollisin kohaliku Assembly-CSharp.dll meetodeid refleksiooni ja IL-i abil ning võrdlesin kaht värsket graafilist ühe mängija profiili.

## Kordamine

Käivita haru juurest ükshaaval, esimene klient sulge enne teist.

```bash
bash tools/trial.sh vanilla
bash tools/trial.sh prototype
```

**VERIFIED.** Skript kasutab olemasolevat E1a testikoopiat, kompileerib Wine Mono MCS-iga ning katab modikataloogi kirjutuskaitstud paketiga. Paketis on ainult ModInfo.xml ja HitchcocksBirds.Diagnostics.dll. Steam vajab ka klienditeegi lugemisõigust. Bazzite'i DNS-i viide vajab liivakastis vastavat faili. Mõlemad graafilised kliendid ühendasid Steamiga, logis oli /trial/user, EAC väljas, ainult TFP_Harmony ja HitchcocksBirdsDiagnostics ning 12/12 vaatluspunkti. Algne vanilla mõõtmine toimus enne prototüübi lisamist diagnostikale. Lõplik skript kontrollib ka režiimi. Mõlemas režiimis on HB_E1A=1. Asendus nõuab lisaks HB_E1B=1. Oota enne maailma avamist terminalis STARTUP OK ja soovitud režiimi. Kokkuvõtte saab käsuga `python3 tools/summary.py "$LOG"`.

**BLOCKED.** Pregen04k4 uue mängu nupp oli keelatud, menüü teatas teise põhiversiooni kaardist. Data/Worlds/Pregen04k4/map_info.xml sisaldab V.1.0.319. Kasutasin mõlemas katses Pregen06k01, Existing Random World, Offline, Adventurer. Ka sellel kaardil esines teiste prefabide plokkide vastendamise vigu. Testmaja laadis.

**VERIFIED.** Data/Worlds/Pregen06k01/prefabs.xml määrab maja (228,38,−892), pööre 0. Data/Prefabs/POIs/house_burnt_01.xml loendi indeks 2 on GroupGenericZombie 1–1, grupi ID 2. Mängus oli instants 3138, min (245,49,−878), max (250,50,−871). Kontrolltorni skyscraper_04 (−2317,52,2264) ala 19 jääb vaatluseks. Torni mängukatse on UNVERIFIED.

## Sekkumine

**VERIFIED staatiliselt.** SleeperVolume.UpdateSpawn(World) kutsub nii taastamisel (IL_0234) kui uuel valikul (IL_04b0) sama Spawn(World,int,int,BlockSleeper) meetodit. SingleBird.Rewrite sekkub pärast algse klassi kõnnitüübi kontrolli enne EntityFactory.SetupEntityCreationData(int,Vector3,Vector3). Muutub tehase klassiargument ja asünkroonse sulundi spawnPos. Sama väli läheb AddEnemyToWorld(World,EntityAlive,int,Vector3,Vector3,int) kaudu SleeperSpawnPosition väärtuseks enne SetSleeper kutset. Eraldi teleporti ega lisaloomist pole.

Vanilla respawnMap säilitab algse klassinime ja indeksi. SingleSlot lubab esimest valikut või sama indeksi ainsa puuduva vastase taastamist. Pooleliolev, mitmene või ebaselge arvestus jätab algse valiku alles. UpdateSpawn eemaldab vana ID pärast õnnestunud taastamist. Reset nullib numSpawned, tühjendab kaardi ja katkestab ootel loomised. Prototüübil pole eraldi püsimälu.

SingleBird.Perch proovib nelja käsitsi valitud veergu. Kontrollitakse piire, laaditud kolliidereid, esimest staatilist tabamust ülalt, normaalvektori Y ≥ 0,99, kõrgusvahet kuni 1,05, tugiplokki ja vaba 0,96 × 2,98 × 0,96 ruumi. See on avatud katuse katse. Muutunud pinnal võib taastamisel valituks osutuda järgmine punkt. Kui ükski ei sobi või EntityVulture klassi kontroll ebaõnnestub, jäävad nii klass kui asukoht vanilla omaks. Logis on siis vanilla reason. **UNVERIFIED** kahjustatud pind ja tegelik tiibade liikumisruum.

## Mõõtmised

**VERIFIED.** Liikusin konsooliga tänavale `tp 247 42 -900`, ootasin pinna laadimist ning kasutasin `tp 247 49 -874`. Vanilla valis GS 1 korral zombieJanitor ID 181, indeks 1. AddEnemyToWorld eel ja järel oli positsioon (245.50,49.00,−872.50), map=match. Kaadril 9514 oli ta passiivne ja magas, kaadril 9516 oli sihtmärk ja sleeping=False.

**VERIFIED.** Prototüübi esimene valik andis ühe animalZombieVulture ID 174, indeks 1, map=match. Kaadril 6330 oli nii küsitud kui tegelik asukoht (239.50,49.15,−877.50), algala piirist 5,5 plokki läänes. Lisamisel olid sleeper, passive ja sleeping tõesed. Samal kaadril muutus passive vääraks, sleeping jäi tõeseks. E1a keskpunkti vaatekiir mõõdab teist kohta.

**VERIFIED, risk.** Pärast `tp 400 42 -1100` kadus ID 174 aktiivsest maailmast. Kiire tagasitee tänava kaudu ja ala 1 aktiveerimine ei andnud uut Spawn sündmust. Konsooli `sleeper list` näitas alles arvestust, `le` ei näidanud lindu. **UNVERIFIED** kas pikem eemalolek muudab tulemust. Esimene Continue Game katse katkes protsessi lõpetamisel (143). Jätkasin sama eraldatud profiiliga eraldi ajutise käivitusega, mis kasutas juba loodud testikaustu. Repo skript alustab alati värskelt.

**VERIFIED.** Viis Pythonis tehtud logitesti ja tools/TestSlot.cs läbisid kontrolli. C# test katab uue ja taastatava valiku ning kuus tagasilükkamist. Käskude kirjeldus on [testijuhendis](../E1a.md).

**VERIFIED.** Pärast salvestuse laadimist ja ala 2 uut puudutust oli GS 1 ja count 1. Algne klassi ID 948863326 ja indeks 1 säilisid. Vana ID 174 asemel lisati 182 samasse välispunkti. Aktiivsete üksuste loendis oli üks raisakotkas. Konsooli `kill 182` järel registreeris SleeperVolume.EntityDied väljas surma (239.70,49.17,−877.70), sleeper=True ja mapped=False. ClearedUpdate andis cleared. See kinnitab kaardi tühjenemist selles katses.

**VERIFIED.** Tänaval antud `sleeper r` lähtestas testimaailma sleeper-alad. Ala 2 logis reset, seejärel count 0, old −1 ja uus loos (−1461252340). Indeksil 1 tekkis ID 185 (239.50,49.15,−876.50). Katusel oli näha magavat lindu ja eelmist korjust. Lähedus üksi ei äratanud lindu vaatlusaja jooksul. Rusikalöögi järel muutus sleeping vääraks ning target ja flightTarget viitasid mõlemad mängijale. Lind tõusis õhku. `kill 185` andis surma asukohas (239.43,52.00,−876.92), mapped=False ja uuesti cleared. Kontrollisin surma konsoolikahjuga, relvatapmine jäi proovimata.

**INFERRED.** Ühe vastase puhul on vanilla seose säilitamine teostatav. Kiire eemaldumise järel puudunud vastane vajab võrdlust vanilla ajastusega. Taastamisel hinnatakse pinda uuesti ja varukoha valik võib muuta asukohta. Tulemusi ei saa laiendada mitme vastasega aladele.

**UNVERIFIED.** Data/Config/quests.xml tier1_clear sisaldab RandomPOIGoto ja ClearSleepers eesmärke. Mängu `givequest tier1_clear` määras asukohaks Bobcats Bari. Seetõttu puudub tõend testmaja aktiivse Clear-ülesande edenemise, rallipunkti lähtestuse ja viimase vastase tähiste kohta. Kontrollida tuleb sama maja kauplejaülesannet ning kiiret naasmist eri viivitustega. Lahendamata on tänavalt märkamine ja mitmikmäng. E1c jäi alustamata.

**VERIFIED laadimine.** Lõpliku pakendi vanilla režiimi eraldi graafikata kontroll andis STARTUP OK, vanilla, 12/12. Esines XDG_RUNTIME_DIR hoiatus ja 20 sekundi ajalimiit 124. See lisakatse ei avanud maailma. Surmareal on map=match lisamise hetkest ning mapped=False kirjeldab kaarti pärast surma.
