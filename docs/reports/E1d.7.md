# E1d.7 – parve lindude alleshoidmine ja kaugelt äratamise piiramine

## Muudatused (`src/FlockKeep.cs`, aktiivne ainult HB_E1D=1 korral)

- **Alleshoidmine.** `SleeperVolume.Tick` prefix hoiab `ticksUntilDespawn` väärtusel `cDespawnDelay` järgmistel tingimustel:
  - ala kuulub testmajale ja sisaldab elusat parve lindu;
  - kohalikus maailmas on täpselt üks elus mängija;
  - mängija on majast kuni 80 ploki kaugusel.

  See töötab ka quest-režiimis. Logi: `[HB.E1d.7] hold` ja `release reason=`.
- **Kauge Touch-äratus.** Vanilla `SleeperVolume.Touch` äratab terve grupi magajad. Kui `Touch` on käimas ja parve lind magab ning tema ümber 10 ploki raadiuses pole mängijat, jäetakse vahele nii `ConditionalTriggerSleeperWakeUp` kui ka `SetAttackTarget`. Logi: `wake ... touch=True skipped=far`.
- **Passiivne olek (ennetav).** Kui mängijat pole 10 ploki raadiuses, viib `EntityVulture.updateTasks` prefix aktiivseks muudetud magava parve linnu tagasi passiivseks (`calm`). Kui mängija tuleb lähemale, antakse aktiivne olek tagasi (`active`).
- **Ära jäetud.** Proovisin valida kohti, mida maja alade seest ei näe. Range kontrolliga ei leidnud see ühtki nähtavat kohta ega muutnud valikut, seega eemaldasin selle.

## Põhjus (tagahoone lind)

- **VERIFIED.** Ajutine kutsuja logi näitas ahelat `SleeperVolume.CheckTouching → TouchGroup → Touch → ConditionalTriggerSleeperWakeUp`. Lind 180 punktis (259.5,42.65,−852.5), ala 8 indeks 2, ärkas 0,07 s pärast teleporti punkti (247,40,−872), mis asub ala 7 sees.
- **VERIFIED.** Alad 7 ja 8 kuuluvad samasse gruppi (GroupGenericZombie/5). Lind oli mängijast umbes 23 ploki kaugusel.
- **INFERRED.** Vanilla tuvastus (`PlayerStealth.CanSleeperAttackDetect`) on mõeldud samades tubades olevatele zombidele.
- Varem nähtud "17,9 s pärast spawni" tuli minu teleportide ühtlasest rütmist, mitte vanilla taimerist. `WakeAttackLater` siin ei osalenud.

## Katse (agent, värske Offline Pregen06k01, `prototype --quest --flock`, buff `god`, `gunHandgunPistolAdmin`)

- **VERIFIED.**
  - Rally aktiveeriti E-klahviga. Alade ring oli sama, mis varem äratas tagahoone linnu. Pärast seda seisis mängija 60 s tänaval (244,39,−895).
  - Kõik 8 lindu jäid magama ja alles, ühtki `release` ega `state=null` rida ei tekkinud.
  - Kaks kauget Touch-äratust jäeti vahele: ID 179 (veranda, ala 0) ja ID 181 (tagahoone).
  - Eelmises katses olid 8 lindu tänaval alles ka ~95 s pärast, kuigi varem kadusid nad ~45 s pärast.
- **VERIFIED. Lähedus äratab endiselt.** Kui mängija teleporditi põhikatusele (246,57,−876), muutusid 180, 183 ja 186 aktiivseks (`active`). 183 ärkas kohe ja 186 17 s hiljem vanilla nägemise kaudu (`touch=False`), mõlemal target=171.
- **VERIFIED. Clear läks läbi.**
  - Kõik 8 lindu lasti relvaga maha: 180, 183, 179, 182, 185, 184, 181 ja 186.
  - Surnud lindude alad vabastati (`release reason=map`).
  - Lõpptulemus: `ObjectiveClearSleepers=True/0`, `remainingVolumes=0`, `ObjectiveReturnToNPC=True/2`.
- **Märkus.** Ühes vahekatses tulistas kasutaja ise kolm lindu. Need surmad ei kuulu ülaltoodud tulemuste hulka.

## Muutus vanillaga võrreldes ja lahtised küsimused

- **Muutus.** Ala 0 lind ei ole enam spawnist alates ärkvel. Ala 0 algne vanilla raisakotkas äratati Touch-iga, aga parve lind istub nüüd veranda katusel kaugel ega ärka Touch-ist. Lähedus ja kahju äratavad teda endiselt.
- **UNVERIFIED.**
  - Mitmikmäng (alleshoidmine nõuab ühte mängijat; Touch-i ja `calm` piirang arvestab kõiki mängijaid).
  - Salvestuse laadimine.
  - Kas `calm` hoiab tegelikult mõne äratuse ära: selles katses ei äratanud ükski aktiivne kauge lind end ise.
  - 10-plokine raadius on valitud mängulisuse järgi, mitte mõõdetud.
