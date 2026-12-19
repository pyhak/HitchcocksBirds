# E1 – tehtud töö seis ja edasise planeerimise alus

Seis 19.12.2026, haru `feat/e1d-perches` (PR #1, baas `feat/e1b-single-bird`). Mängu build V3.5.0 (b16), Linux, Mono, HarmonyX. Kõik mängukatsed on tehtud Offline Pregen06k01 maailmas testmajas `house_burnt_01` (bbox 228,37,−892, pööre 0).

Üksikasjad ja tõendid on raportites `docs/reports/E1c.*.md` ja `docs/reports/E1d.*.md`. Selles failis on kokkuvõte. Ülesannete järjekord ja ülevaatuse otsused jäävad faili `docs/WORK.md`.

## Lühidalt

Testmaja kõik sleeper-vastased on asendatud raisakotkastega. Linnud istuvad välispindadel kolmes kihis (veranda katus, põhikatus, tagumised katused) ja magavad. Mängija näeb neid juba tänavalt. Osa linde saabub lennates ja maandub tänavapoolsele räästale.

Linnud ärkavad vanilla reeglite järgi, kui mängija tuleb lähedale või neid rünnatakse. Clear-ülesanne töötab nendega lõpuni. Linnud jäävad alles, kui mängija vaatab neid tänavalt. Salvestuse laadimise järel naasevad nad samadesse kohtadesse.

Kõik see on prototüüp ühe kõvakodeeritud maja jaoks ja töötab ainult trial-režiimis.

## Harud

| Haru | Sisu | Seis |
|---|---|---|
| `feat/e1a-diagnostics` | E1a diagnostikamod ja eraldatud testikeskkond | ühendamata, sisaldub harus `feat/e1b-single-bird` |
| `feat/e1b-single-bird` | E1b (üks väline lind, Clear), E1c.1–E1c.4 (varajane lind, püsimine) | ühendamata, PR puudub |
| `feat/e1d-perches` | E1d.1–E1d.10 (parv, saabumine, ärkamine, laadimine) | PR #1, baas `feat/e1b-single-bird` |

Ühendamise järjekord: esmalt `feat/e1b-single-bird` main-i (see toob kaasa ka E1a), seejärel PR #1.

## Mis töötab (VERIFIED mängus)

| Võime | Samm | Märkus |
|---|---|---|
| Üks lind välispinnal, Clear loeb ta | E1b.1 | Kollane alamarker osutab algalale, punane ikoon tuleb pärast ärkamist |
| Varajane lind enne, kui mängija majja jõuab | E1c.1 | Peidetud kohas, mängija 12–80 plokki |
| Varajane lind ei kao 45 s pärast | E1c.4 | Taimerit hoitakse, kuni mängija on lähedal |
| Kõik maja spawnid lindudeks, kolm kihti | E1d.2 | 8 lindu, kaks lindu ei istu samas lahtris |
| Varajane spawn kõigile aladele | E1d.3 | Kohad valitakse mängija eest peidetuna |
| Saabumislend tänavapoolsele räästale | E1d.4–5 | Kuni 2 lindu, ~21 s kaarega lend, maandub magama |
| Lasu peale teised ei ärka, lähedus äratab | E1d.6 | Vanilla äratusreeglid |
| Clear lindudega lõpuni | E1d.6, E1d.7, E1d.10 | `ObjectiveClearSleepers=True`, "Talk to Trader" |
| Linnud ei kao tänavalt vaadates | E1d.7 | Ka quest-režiimis, mängija ≤ 80 plokki |
| Kauge grupiäratus ei ärata lindu | E1d.7 | Vanilla Touch äratas ühe grupi kaudu 23 ploki kauguselt |
| Kohad püsivad salvestuse laadimisel | E1d.9 | Fail `HitchcocksBirds-flock.txt` salvestuse kaustas |
| Kohene taastamine pärast laadimist | E1d.9 | Ilma questita, kui mängija on 12–80 plokki |
| Pooleli Clear pärast laadimist | E1d.10 | Vanilla lähtestab maja rally juures, linnud samadesse kohtadesse |

## Käivitamine

Repo juurest, eeldab olemasolevat E1a testikeskkonda (vt `docs/E1a.md`):

```bash
bash tools/trial.sh prototype --early --flock          # varajane parv ja saabumislend
bash tools/trial.sh prototype --quest --flock          # Clear-ülesanne lindudega
bash tools/trial.sh prototype --early --flock --resume <run>   # sama profiili jätkamine
```

- Lülitid: `HB_E1A` (diagnostika), `HB_E1B` (asendus), `HB_E1C` (varajane), `HB_E1D` (parv), `HB_E1B_QUEST` (testmaja questi valik), `HB_HOLD_TEST`.
- `--flock` ei sobi kokku võtmega `--hold-test`. `--early` ei sobi kokku võtmega `--quest`.
- Testid: `python3 -B -m unittest discover -s tools -p 'test_*summary.py'`.

## Koodi ülevaade

| Fail | Roll |
|---|---|
| `src/Diagnostics.cs` | Harmony hookid, testmaja tuvastus (`Area`), lisamise sündmus |
| `src/SingleBird.cs` | Ala 2 linnu asendus ja käsitsi valitud kohad |
| `src/EarlyBird.cs` | Varajane spawn (ala 2 ja parv), alleshoidmine, taastamine pärast laadimist (`FlockRestore`) |
| `src/PerchSurvey.cs` | Maja välispindade skaneerimine, ainult lugev |
| `src/Flock.cs` | Kohtade pool, kihid, kohtade jaotus, räästad, saabumise sihid, salvestusfail, olekulogi |
| `src/Arrival.cs` | Saabumislend (`EntityVulture.updateTasks` prefix), maandumine magama |
| `src/FlockKeep.cs` | Despawni taimeri hoidmine, kauge Touch-äratuse vahelejätmine, passiivse oleku haldus |
| `src/QuestTrial.cs`, `src/RecoveryDiagnostics.cs`, `src/HoldTest.cs` | Testi abivahendid ja diagnostika |

Logisildid: `[HB.E1d.2]` jaotus, `[HB.E1d.3]` varajane, `[HB.E1d.4]` lend, `[HB.E1d.6]` olek/siht, `[HB.E1d.7]` hoidmine/äratus, `[HB.E1d.9]` taastamine.

## Agendi otsused, mis vajavad autori kinnitust

Need on mängulisuse valikud, mis tehti töö käigus. Ükski neist ei ole mõõdetud optimum.

1. **Äratusraadius 10 plokki.** Grupi-Touch ei ärata parve lindu, kui ükski mängija pole temast 10 ploki raadiuses. Lind jääb passiivseks, kuni keegi tuleb lähemale.
2. **Alleshoidmise raadius 80 plokki** maja piirist. Sama, mis varajasel valikul.
3. **Ala 0 lind ei ole enam spawnist alates ärkvel.** Vanilla äratas selle ala raisakotka kohe. Parves istub ta kaugel ega ärka grupi-Touch'ist.
4. **Saabujaid kuni 2.** Saabuja sihiks sobib ainult tänavalt nähtav põhikatuse räästas. Lend kestab ~21 s, lind on lennu ajal kinemaatiline ilma kokkupõrkekontrollita ja kõrgemal katusejoonest.
5. **Kohtade fail salvestuse kaustas.** Faili kirjutatakse kohe muudatuse järel, mitte koos mängu salvestusega. Vananenud kirje kasutatakse ainult siis, kui koht on endiselt sobiv.
6. **Quest-režiimis linde enne majja astumist ei taastata.** Kohene taastamine toimub ainult ilma questita.

## Teadaolevad piirangud ja kontrollimata

- **Üks maja.** Testmaja ja selle kihtide piirid (`Flock.LayerOf`), tänava vaatepunkt (`StreetEye`), reserveeritud punkt ja ala 2 veerud on kõvakodeeritud. Üldistamine teistele POI-dele on tegemata.
- **Mitmikmäng.** Kõik hoidmise ja taastamise teed nõuavad üht kohalikku mängijat. Server/klient on kontrollimata.
- **Kaupleja ülesanne.** Ülesanne anti konsoolist, kaupleja juurde naasmine ja auhind on kontrollimata.
- **Laadimine lennu ajal.** Kui mäng salvestatakse siis, kui lind on saabumislennul, salvestatakse lähtekoht. Kontrollimata.
- **Linnu vihjed.** Kollane alamarker osutab algala keskele, mitte linnule (E1b.1). Punane ikoon tuleb alles pärast ärkamist. Disainiotsus "viimase vastase vihje juhatab linnu juurde" on täitmata.
- **GameStage.** Vanilla määrab GameStage'i spawnimisel. Taastamisel ja questi lähtestamisel loositakse uuesti. Disainiotsuse "sama linnu taastamine ei anna uut loosimist" mõju lindudele on kontrollimata.
- **Ülejäänud disainieesmärgid** (`docs/WORK.md`, E0): klaasi purustamine ja avast sisse lendamine, hiilimise/valguse/müra mõju avastamisele, autovrakid ja rõdud istekohana ning kõrghoonetes korruse lähedus. Ühtki neist pole alustatud.
- **Mõnikord ärkab lind vanilla viisil kohe**, näiteks kui mängija spawni hetkel seisab samas alas (`Touch` tuvastus lähedalt). See on vanilla käitumine.

## Järgmiste sammude kandidaadid

Soovitatud järjekorras. Iga punkt on üks väike ülesanne.

1. **Ühendamine.** Vaadata üle ja ühendada `feat/e1b-single-bird` ning seejärel PR #1.
2. **Vihje linnu juurde.** Kontrollida ja vajadusel parandada, et viimase vastase kollane või punane vihje osutaks linnu tegelikule asukohale (ObjectiveClearSleepers, NavObject).
3. **Kaupleja ülesanne otsast lõpuni.** Ülesanne kauplejalt, Clear, naasmine, auhind.
4. **Üldistamine.** Kihtide, tänava vaatepunkti ja reserveeritud punktide tuletamine skaneeringust, et sama loogika töötaks teisel ühepereelamul. Seejärel teise POI katse.
5. **Mitmikmängu kontroll.** Dedicated server ja üks klient: spawn, alleshoidmine, äratus, Clear.
6. **Äratusraadiuse ja saabumislennu häälestus** autori tagasiside järgi (punktid 1 ja 4 otsuste loetelus).
7. **Disainieesmärgid** (klaas, hiilimine/valgus/müra, muud istekohad) eraldi uurimis- ja prototüübisammudena.

## Märkused testimise kohta

- Agent juhtis mängu ise. Hiir ja klaviatuur käisid `ydotool` kaudu, mängu ja diagnostika olekut luges ta logist ning tegi kuvatõmmiseid. Kasutaja sisend katse ajal segab automaatikat.
- Võitluskatsetes kasutati vanilla buffi `god` ja relva `gunHandgunPistolAdmin`. Linnud tapeti päris lasuga, mitte konsooli `kill` käsuga. Pärast surma või laadimist tuleb `god` uuesti anda.
- Konsoolis tuleb `tp` käsul kasutada täisarvulisi koordinaate. Kümnendkohaga käsk jõudis logisse, aga mängija ei liikunud.
