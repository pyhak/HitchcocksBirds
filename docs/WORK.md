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

## Aktiivne ülesanne E0.1 – kas lind saab oodata enne toa aktiveerimist?

Haru `audit/e0-1` · Raport `docs/reports/E0.1.md` · Ainult analüüs

Uuri esmalt POI piire maja seinte asemel. Kontrolli PrefabInstance.boundingBoxPosition ja boundingBoxSize koordinaate, pööratud prefabi ning seost tegeliku questialaga. Kas mängija horisontaalne kaugus POI ristkülikust (sees 0) koos välise puhvriga sobib läheneva mängija tuvastamiseks juba tänaval? Erista istumiskohtade ettevalmistus, nähtava passiivse linnu loomine ja kohaliku grupi ärkamine. Kontrolli, milline neist on võimalik enne vanilla spawnivalikut ilma topeltarvestuseta.

Võrdle tänavalt möödumist, suurt parklat, kõrvutisi POI-sid ja torni ülemist korrust. POI lähedus üksi ei peaks äratama kõiki korruseid. Hoia analüüs sama ajapiiri sees.

1. Kasuta olemasolevat E0 materjali ja kohalikke mängufaile. Ära korda kogu auditit. Uuri house_burnt_01 ühe tavalise volume'i näitel, mis hetkel on vastase arv, klass ja spawn index teada. Võrdle skyscraper_04 olemasoleva animalZombieVulture grupiga. Erista XML-i arv ja tegelik spawn.
2. Jälgi teed lähenemisest kuni linnu loomiseni. Kontrolli muu hulgas CheckTouching, CheckTrigger, UpdateSpawn, FindSpawnIndex, SpawnPointIsHidden, Spawn ja AddEnemyToWorld. Mis juhtub, kui mängija juba näeb valitud välispinda? Kas linnu loomine on eraldatav toa trigger'ist, lõksudest ja ärkamisest? Ära eelda, et positsiooni muutmine lahendab ajastuse.
3. Jälgi ühe linnu arvestust väljas tapmisel, elusana chunk'i taaslaadimisel ja pärast quest reset'i. Milline seos säilib, milline luuakse uuesti ja kus võib tekkida duplikaat või siseruumi naasmine? Kontrolli ka viimase vastase markeri asukohta. Erista aktiivset questi ja enne questi tehtud tapmist.
4. Võrdle tavapärasel aktiveerumisel ümberpaigutust ning varasemat välispinnale loomist. Soovita vähim sekkuv E1 katse, lisa eraldi tänavalt nähtavuse ja Clear-questi vastuvõtukriteeriumid. Kui tõend puudub, nimeta täpselt vajalik järgmine kontroll ja tööriist.
5. Ära installi tööriistu, käivita mängu, muuda mängufaile ega alusta modi arendust. Kasuta kuni 15 minutit, väldi dubleerivaid kontrolle. Kui olemasolevatest vahenditest ei piisa, esita osaline raport koos blokeerijatega. Push'i ainult raport ja peatu.
