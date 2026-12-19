# E1d.10 – laadimine pooleli oleva Clear-ülesande ajal

## Muudatused

- **`Flock.Restore`.** Kui täpset `(volume, index)` kirjet pole, kasutatakse sama ala salvestatud kohta, mida ükski praegune lind ei hoia (`slot=saved-volume`). Põhjus: questi lähtestus võib valida samale alale teise spawn-indeksi.
- **`RecoveryDiagnostics`.** Pärast laadimist võib `Quest.QuestPrefab` jääda seadmata ja questi rida jäi seetõttu logimata. Nüüd leitakse prefab POI positsiooni kaudu (`Quest.PositionDataTypes.POIPosition` + `GetPrefabFromWorldPos`). Muudatus on ainult diagnostiline.

## Katse (agent, värske Offline Pregen06k01, `prototype --quest --flock`, buff `god`, `gunHandgunPistolAdmin`)

1. **Enne esimest laadimist.** Rally aktiveeriti ja alad käidi läbi. Kaks veranda lindu (182, 185) lasti maha, `remainingVolumes=5`. Kohtade fail sisaldas 7 kirjet.
2. **Laadimine samas protsessis** (Exit, Continue):
   - **VERIFIED.** HUD näitas "Activate Rally Point", ülesanne oli tagasi rally etapis.
   - **VERIFIED.** Pärast rally uut aktiveerimist lähtestas vanilla kõik alad ja ka tapetud linnud tulid tagasi.
   - **VERIFIED.** Vana koodiga said 6 lindu salvestatud koha. Kaks said uue koha, sest lähtestus valis neile alades 8 ja 5 teised indeksid. Sellest tekkis ülaltoodud `saved-volume` parandus.
   - Mängija suri enne järgmist väljumist, sest `god` buffi polnud pärast laadimist uuesti antud. Seljakott koos relvaga jäi maha. See ei ole modi viga.
3. **Täielik taaskäivitus uue koodiga** (`--resume`, Continue):
   - **VERIFIED.** Questi rida logiti uuesti: `ObjectiveRallyPoint=False/2`, `remainingVolumes=7`. HUD näitas "Head to Rally Point".
   - **VERIFIED.** Rally aktiveerimine lähtestas alad (`remainingVolumes=10`).
   - **VERIFIED.** Alade läbimisel said kõik 8 lindu laadimiseelsed kohad. 6 said `slot=saved`, ala 7 sai `slot=saved-volume` (uus indeks 1, sama koht) ja ala 2 lind läks tänavapoolsele kohale. Ainult ala 9 lind oli enne laadimist surnud, nüüd tuli ta oma kohale tagasi. Zombisid ei tekkinud.
   - **VERIFIED.** Kõik 8 lindu lasti relvaga maha (2 neist rusikaga, sest relv oli kadunud). Tulemus: `ObjectiveClearSleepers=True/0`, `remainingVolumes=0`, `ObjectiveReturnToNPC=True/2`.

## Järeldus

- **INFERRED.** Selles mängus taastub pooleli Clear-ülesanne pärast laadimist rally etappi ja rally aktiveerimine lähtestab maja. Linnud käituvad selles nagu vanilla vastased: kõik tulevad tagasi ja Clear tuleb uuesti teha.
- Kohad püsivad nüüd ka siis, kui lähtestus valib teised spawn-indeksid.

## Lahtised küsimused

- **UNVERIFIED.** Kaupleja käest võetud ülesanne ja auhind, mitmikmäng.
- Quest-režiimis ei taastata linde enne majja astumist. Taastamine toimub ainult varajases režiimis ja ilma questita.
