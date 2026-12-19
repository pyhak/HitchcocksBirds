# E1d.6 – ärkamine ja Clear-ülesanne mitme linnuga

## Muudatused

- `Flock.Watch` logib iga parve linnu kohta rea `[HB.E1d.6] id= volume= index= state= target= health= at=`, kui olek (sleeping/awake/dead/null), sihtmärk või elu muutub. Kord sekundis lisandub rida `[HB.E1d.6] aim eye= yaw= pitch= birds=`, mis aitas agendil katses sihtida. Mõlemad on ainult lugevad.
- `RecoveryDiagnostics` lisab questi reale rallipunkti asukoha (`rally=`, Quest.PositionDataTypes.Activate).
- `tools/trial.sh` lubab nüüd kasutada `--flock` koos võtmega `--quest`.

## Katse

Agent tegi katse värskes Offline Pregen06k01 maailmas käsuga `prototype --quest --flock`. Konsoolist kasutas ta käske `dm`, `settime 1 12 0` ja `givequest tier1_clear` (QuestTrial valis testmaja). Lisaks andis ta endale vanilla püstoli `gunHandgunPistolAdmin` koos 9mm moonaga ja vanilla buffi `god`, mis annab GeneralDamageResist 1.

Ilma buffita tapsid linnud 180 ja 186 testitegelase esimeses katses umbes 3 minutiga. Linnud tapeti mängija lasuga: logis on `killed by pyhak`, konsooli `kill` käsku ei kasutatud. Mängija liikus teleportidega.

## Tulemused

- **VERIFIED. Kogu Clear-ülesanne läks läbi.**
  - Rallipunkt (246,38,−855) aktiveeriti E-klahviga, `ObjectiveRallyPoint=True/1`, `remainingVolumes=10`.
  - Alade läbimine asendas kõik maja spawnid lindudega: veranda, katuse ja tagahoone kihid ning ala 2 E1b lind.
  - Mahalastud linnud: 183, 186, 185, 182, 180, 189, 188 ja 191 (ühtekokku 8 lasku või lasuseeriat).
  - `remainingVolumes` vähenes 10 → 6 → 5 → 4 → 3 → 2 → 1 → 0. Seejärel `ObjectiveClearSleepers=True/0` ja `ObjectiveReturnToNPC=True/2`, HUD-is ilmus "Talk to Trader".
- **VERIFIED. Magav lind sureb lasust ja teised jäävad magama.** Tänavalt (244,39,−895) lastud veranda linnud 181, 183, 184 ja 186 surid ühe lasuga. Teised magavad linnud ei ärganud lasu ega surma peale.
- **VERIFIED. Lähedusse tulek äratab linnud vanilla moodi.** Kui mängija teleporditi põhikatusele (246,57,−876), ärkasid 188, 189 ja 191 (target=171) ning ründasid.
- **VERIFIED. Ala 0 lind on spawnist alates ärkvel ja ründab.** Ala 0 algne vastane on vanilla `animalZombieVulture` ja ala spawnib ärkvel vastaseid. Asendatud lind käitub samamoodi, kolmes katses kolm korda.
- **VERIFIED. Tagahoone lind ärkab umbes 18 s pärast spawni, sihtmärgita.** Punkt on (259.5,42.65,−852.5), ala 8 indeks 2, ja nii juhtus kolmes katses kolm korda. Iga kord oli mängija just teleporditud punkti (247,40,−872).
  - **INFERRED.** Lind nägi või kuulis mängijat läbi tagaseina avause. Algne zombie oleks olnud tagahoone sees ega näeks mängijat. Täpne vanilla äratuse põhjus on mõõtmata.
- **VERIFIED. Tänaval olles despawnib vanilla magavad linnud, aga taastamisel saavad need sama koha.** Kui mängija oli tänaval ja ühtki ala ei puudutanud, kadusid katuselinnud umbes 45 s pärast (state=null). Alade uuel puudutamisel taastati need logireaga `slot=same` samadele punktidele ja ala 2 lind E1b tee kaudu.
  - Mängija jaoks on see probleem: lind on tänavalt nähtav, aga kaob vaatamise ajal.
- **UNVERIFIED.**
  - Esimeses katses ärkasid katuselinnud 181, 184 ja 187 0,8 s pärast mängija surma. Põhjus on teadmata.
  - Kaupleja juurde naasmist ja auhinda ei kontrollitud (konsoolist antud ülesanne).
  - Mitmikmängu ja salvestuse laadimist ei kontrollitud.

## Järgmine samm

Hoida mitte-varajases ja quest-režiimis parve magavad linnud alles, kui mängija on lähedal (sarnaselt E1c.4/E1d.3 KeepFlock-ile). Siis ei kao tänavalt nähtav lind mängija silme all. Tagahoone ärkamise jaoks kontrollida, kas see punkt jääb maja seest nähtavale. Vajadusel välistada see punkt või valida varjatum punkt.
