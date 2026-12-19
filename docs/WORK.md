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

## Järgmine ülesanne E1 – ootab autori kinnitust

Aktiivset arendusülesannet praegu pole. Ära alusta installi, arendust ega mängu käivitamist enne kinnitust.

1. E1a. Eraldatud vanilla testimaailm ilma Undead Water III laadimiseta. Esmalt ainult diagnostika. Mõõda maja house_burnt_01 ala 2 ja sellega seotud ala 1 ajastust ning skyscraper_04 ala 19 vanilla lindu. Erista esimest vaba vaadet, loomist, passiivsuse lõppu, ärkamist ja sihtimist.
2. E1b. Üks vanilla valik ja üks kontrollitud välispind. Kontrolli väljaspool algala tapmist, Clear-progressi, elusalt taastamist ja reset'i. Kui tänavalt lindu veel näha pole, registreeri see eraldi. Vajadusel testi arvestust pärast tavapärast aktiveerimist, märgi enne sisenemist tapmine sel juhul testimata.
3. E1c. Kui ajastus nõuab, katseta sama valiku varasemat käivitamist ilma teise linnu, grupi äratamise või skriptide enneaegse käivitamiseta. Kontrolli ka enne tuppa minekut tapmist ja viimase linnu leitavust.

Enne arendust täpsusta nähtavale pinnale saabumine, viimase vastase vihje ja GameStage'i valiku hetk. E1 tööharu ja käivitusjuhised määratakse pärast kinnitust.
