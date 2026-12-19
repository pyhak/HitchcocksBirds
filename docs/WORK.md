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

## Aktiivne ülesanne E1a.1 – diagnostika täpsus ja mängutesti ettevalmistus

Jätka olemasoleval harul `feat/e1a-diagnostics` commit'ist `3edbcff`. Loe ülesanne värskest origin/main harust. Säilita E1a failid. Varasem raport käib E1a kohta. Uus raport `docs/reports/E1a.1.md`. E1a eraldatuse ja paigalduse tingimused jäävad kehtima. Tee järgmised tööd järjest.

1. `src/Diagnostics.cs` – `Added` registreerib entity alles AddEnemyToWorld postfixis. Varasemad State-kutsed võivad kaduda. Erista lisamisel nähtud algseisund hiljem vaadeldud muutustest. Kui võimalik, jälgi ka lisamise ajal toimuvaid üleminekuid filtriga, mis ei muuda mängu olekut. Märgi varasem teadmata aeg selgelt. Kontrolli ka IL-i põhjal, kas Added.__2 on tõesti spawnPointIndex. Seo logid respawnMap-i indeksi ja ID-ga ning teata lahknevusest.
2. `Sample` jätab esimese collider'i tabamuse kuni lahkumise või reset'ini meelde. Kontrolli pinna ja geomeetria valmidust, välista liikuvad entity'd ning valideeri proov uuesti piiratud sagedusel. Erista ebakindel proov, punkti vahetus ja stabiilne proov. Eri punktide esimest nähtavust ära liida. Ebausaldusväärne või laadimata pind peab jääma teadmata. Kontrolli, et maailma esmane sidumine View sees ei kustutaks juba sama maailma kohta kogutud sündmusi.
3. Lisa üks korratav käsk eraldatud graafilise katse ettevalmistuseks ja teine kohaliku logi anonüümseks kokkuvõtteks. Kontrolli enne käivitust mängu, testijuure, HOME ja andmete eraldatust. Kontrolli laadimisel tegelikku kasutajaandmete teed, EAC-d ja modide nimekirja. Ära eelda smoke.sh /test/user teed graafilises jooksus. Testi kokkuvõtet sünteetiliste näidetega, sh ainult laadimine, puuduv sündmus ja pinna muutus. Pelk 12/12 peab andma mänguvaatluse tulemuseks NOT TESTED.
4. Tee üks kiire kuva, Steam-seansi ja testiprofiili eelkontroll. Kui keskkond lubab, tee alltoodud E1a mõõtmised. Kui ligipääs puudub, ära korda sama headless-katset mängutesti asenduseks. Anna üks konkreetne käivituskäsk ning lühike mängijale vajalik juhis. Väldi tarbetuid uusi suuri koopiaid. Ära muuda tavaprofiili ega Undead Water III installi.
5. Kontrolli muudetud build'i, pakendit ja laadimist sihitult. Ajakulu kuni 30 minutit enne vahearuannet. Commit'i muudatused ja uus raport samale harule, push'i ja peatu. Ära alusta E1b-d.

## E1a algne ülesanne ja jätkuvalt kehtivad katsetingimused

Kohalikul Codexil on luba paigaldada vajalikud arendustööriistad kasutaja tasemel või eraldi arenduskonteineris, kirjutada ja kompileerida diagnostikamod ning käivitada eraldatud kohalik test. Eesmärk on saada võrreldavad vaatlused enne mänguloogika muutmist. Loe eespool viidatud E0.1 raportit. Kui Git-transpordi DNS-tõrge kordub, kasuta võimalusel GitHubi ühendust ning kontrolli baascommit'i ja haru enne kirjutamist.

### 1. Keskkond ja build

- Kontrolli Bazzite'i, Linux native mängu build'i, Mono, IModApi ja TFP HarmonyX-i tegelikke signatuure. Lähtu kohalikest assembly'dest. Versioonierinevuse korral kontrolli mõjutatud meetodid uuesti.
- Kasuta olemasolevaid tööriistu. Vajadusel paigalda ametlikest allikatest sobiv .NET SDK ja ilspycmd. Eelista kasutajapõhist installi või eraldi Distroboxi. Ära muuda hosti süsteemipakette ega olemasolevaid konteinereid. Dokumenteeri versioonid ja korduvkasutatavad käsud.
- Loo minimaalne C# projekt, ModInfo.xml, .gitignore ja korratavad build'i ning testpaigalduse käsud. Kasuta asukohamuutujaid ja kontrolli sihtteid. Viita mängu ja Harmony teekidele lokaalselt. Kontrolli väljundi faililoendit ning välista võõraste DLL-ide kopeerimine.

### 2. Testikeskkond

- Tuvasta kõik tegelikud modide ning kasutajaandmete laadimisteed. Kasuta eraldi testipaigaldust, eraldi kasutajaandmeid ja uut testimaailma. Enne kopeerimist kontrolli kettaruumi. Väldi algsete failidega ühiseid kirjutatavaid linke. Ära liiguta, nimeta ümber ega muuda olemasolevaid mode, salvestusi, Steamiga hallatud faile või püsiseadeid.
- Käivita ainult eraldatud kohalik test mängu toetatud EAC-ta käivitusviisiga. Ära ava avalikku serverit. Kontrolli logist, et laaditi TFP Harmony ja meie diagnostika ning Undead Water III ega muud kõrvalised modid ei laaditud. Kui eraldatust ei saa enne käivitust tagada, jätka build'i ja staatiliste kontrollidega ning dokumenteeri takistus.

### 3. Vaatlus ja kontroll

- Lisa ainult vaatlev, väljalülitatav Harmony diagnostika. Ära muuda argumente, tagastusväärtusi, juhuarve, spawn'e, AI-d, questiarvestust ega mängu XML-e. Piira logimist valitud instantside ja olekumuutustega. Tundmatu signatuuri korral jäta vastav mõõtmine vahele ja teata sellest.
- Jälgi `house_burnt_01` ala 2 koos grupikaaslasega 1 ning `skyscraper_04` ala 19 vanilla raisakotkast. Indeksid algavad nullist. Kontrolli vastavust tegelike piiride ja grupiga. Märgi, kui valitud maailmas sobivat instantsi ei leidu.
- Võrdle tänavalt lähenemist ja alasse sisenemist. Seo ajaliselt POI XZ-kaugus, esimene takistusteta vaade valitud välispinnale, ala puudutus, GameStage, spawnivalik, asünkroonne loomine, maailma lisamine, passiivsuse lõpp, ärkamine ja sihtimine. Erista kliendi vaatlus serveri sündmustest. Ära võrdsusta geomeetrilist vaatekiirt kliendi renderdusega.
- Võimalusel jälgi aktiivse Cleari ajal reset'i, surma ja ala puhastumist. Märgi instants, ala, spawn-indeks, klass, entity ID, asukoht, sleeper-lipud ja ajamärk. Erista tegelikult vaadeldud tulemused katseplaanist.
- Kontrolli build'i, pakendi sisu, diagnostika laadimist ja sündmuste järjekorda eraldi. Kui interaktiivne test vajab mängijat, anna täpsed lühikesed sammud koos eeldatavate logitunnustega. Ära märgi tegemata testi läbituks.

### 4. Üleandmine

Tee sihitud kontrollid ühe korraga, ära dubleeri protsesse. Piira üksiku build'i või testkäivituse ootamist ja diagnoosi hangumise põhjust. Kui 30 minutiga jääb mõni kontroll pooleli, esita vahearuandes tehtu, takistus ja järgmine konkreetne samm. Lisa raportisse lühike anonüümne sündmuste tabel, kontrollide tulemused ja E1b soovitus. Commit'i lähtekood, juhised ja raport ülesande harusse, push'i ning peatu ülevaatuseks. Ära avalda binaare ega toorloge.

## Järgmised katsed pärast E1a ülevaatust

- E1b. Üks vanilla valik ja üks kontrollitud välispind. Kontrolli väljaspool algala tapmist, Clear-progressi, elusalt taastamist ja reset'i. Kui tänavalt lindu veel näha pole, registreeri see eraldi. Vajadusel testi arvestust pärast tavapärast aktiveerimist, märgi enne sisenemist tapmine sel juhul testimata.
- E1c. Kui ajastus nõuab, katseta sama valiku varasemat käivitamist ilma teise linnu, grupi äratamise või skriptide enneaegse käivitamiseta. Kontrolli ka enne tuppa minekut tapmist ja viimase linnu leitavust.
