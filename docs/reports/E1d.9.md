# E1d.9 – kohtade salvestamine ja kohene taastamine pärast laadimist

## Muudatused

- **`Flock` salvestab kohad.** Iga `(volume, index) → koht` tabeli muudatus kirjutatakse faili `HitchcocksBirds-flock.txt` aktiivse salvestuse kausta (`GameIO.GetSaveGameDir()`). Muudatus on uus valik, taastamine või maandumine saabumislennu järel.
  - Faili esimene rida on `prefab <nimi>@<bbox>`. Iga järgmine rida sisaldab välju: võti, x, y, z, kiht, räästas.
  - Fail loetakse maailma sidumisel. Logi: `saved loaded=N`, `saved none` või `saved other`.
  - `Choose` kasutab salvestatud kohta, kui pool'is on seal endiselt sobiv lahter ja ükski teine lind pole seda võtnud (`slot=saved`). Muidu valitakse uus koht nagu varem (`.../saved-taken`, `.../saved-gone`).
- **`EarlyBird.FlockRestore` taastab kohe.** See käivitub alas, millel on `respawnMap`, kuid mitte ühtki spawnitud vastast (pärast laadimist või vanilla despawni), kui:
  - mängija on testmajast 12–80 ploki kaugusel;
  - üksikmängus, ilma questita, alas ei ole Clear-i;
  - maja kohtade pool on täielik (`Flock.Ready`).

  Ala taastatakse sama päringuteega nagu `FlockEarly` (`UpdatePlayerTouched` + `UpdateSpawn`) ja võetakse hoidmisele. Logi: `[HB.E1d.9] restore/restored`.
- **`SingleBird`.** Kui parv on sisse lülitatud, eelistab ala 2 tavaline taastamine tänavapoolset veergu, mis on parves selle linnu jaoks reserveeritud. Kui see ei sobi, kasutatakse endist järjekorda.

## Katse (agent, värske Offline Pregen06k01, `prototype --early --flock`)

- **VERIFIED. Esimene versioon oli vigane.** Taastamine algas kohe pärast laadimist, enne kui maja kolliidrid olid laaditud. `Choose` tagastas siis algse klassi (`vanilla reason=colliders`) ja maja tekkis 6 zombit. Paranduseks lisati `Flock.Ready` tingimus (pool täielik). Selle katse salvestus jäeti kõrvale.
- **VERIFIED. Laadimine samas protsessis** (Exit, seejärel Continue Game):
  - Enne väljumist oli 7 lindu, neist kaks maandunud saabumislennuga räästale (243.5,50.65,−884.5) ja (248.5,52.15,−880.5).
  - Pärast laadimist laaditi 6 salvestatud kohta (`saved loaded=6`). Pool sai täielikuks 5,4 s pärast ja kõik 6 parve lindu taastati `slot=saved` samadele punktidele, mõlemad räästad kaasa arvatud.
  - Kõik linnud magasid ja mängija seisis kogu aeg tänaval (245,39,−912).
  - Selles katses ei olnud ala 2 parandus veel sees. Ala 2 lind läks maja taha punkti (239.5,49.15,−877.5).
- **VERIFIED. Täielik taaskäivitus** (`--resume`, uus protsess, Continue Game):
  - Kõik 7 lindu ilmusid enne-salvestuse kohtadele ilma, et mängija oleks maja puudutanud. Ala 2 lind istus tänavapoolsel kohal (249.5,50.15,−883.5).
  - Tänavalt tehtud pilt näitab katusel samu linde samades kohtades. Erinevus on ainult valguses.
- **VERIFIED. Majja astumine pärast taastamist:**
  - Topeltlinde ega zombisid ei tekkinud.
  - Ainult ala 0, mis polnud enne spawninud, sai uue linnu ja see lisati faili.
  - Kauged Touch-äratused jäeti vahele (`skipped=far`) ja kõik linnud jäid magama.

## Lahtised küsimused

- **UNVERIFIED.**
  - Laadimine pooleli oleva Clear-ülesande ajal: quest-alasid ei taastata, vaid need jäävad vanilla puudutuse hooleks, kuid salvestatud kohad kehtivad.
  - Osaliselt tühjendatud alad.
  - Mitmikmäng: taastamine nõuab üht mängijat.
  - Laadimine, kui lind oli parasjagu saabumislennul: siis salvestatakse lähtekoht.
- **INFERRED.** Fail kirjutatakse kohe, mitte koos mängu salvestusega. Kui mängija väljub salvestamata, võib fail olla mängu salvestusest uuem. See on ohutu, sest kirje kasutatakse ainult siis, kui sama ala ja indeks taastatakse ning koht on veel sobiv.
- **INFERRED.** Linnud taastuvad nähtavates kohtades, kui mängija on juba 12–80 ploki kaugusel. Varajase spawni "peidetud koha" nõuet siin ei rakendata, sest lind istub oma endises kohas.
