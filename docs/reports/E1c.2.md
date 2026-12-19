# E1c.2 – kohalik logi automaatkontroll

**VERIFIED.** V3.5.0 (b16), baas 98b25bf, tööjuhis origin/main 9dfb5d3. Kasutasin E1c.1 säilinud kohalikku kliendilogi. Mängu ei käivitanud. C# muutusi pole.

`tools/early_summary.py` kasutab summary.py olemasolevat käivituskontrolli ja nõuab prototüübi ning varajase valiku laadimiskinnitust. Seob request, stage, replace, spawn, accepted ja added järjekorra sama instantsi, reset'i põlvkonna, ID ning indeksiga. Touch'e eristatakse reaalajas logijärjekorra järgi. Cleared on ala sündmus ja mitme sama põlvkonna linnuga jääb seos ebaselgeks. Taastamisproov seotakse vaid ühese map ID/indeksi järgi. Tagastab kuni kaheksa rida, kuni kolm viimast katset ja väljajäetud katsete arvu. Andmeteed, mängija ID, toorlogid ja muud suvalised väljad jäetakse välja.

Käivita repo juurest, kus LOG osutab konkreetse varajase katse logile.

```bash
python3 -B tools/early_summary.py "$LOG"
python3 -B -m unittest discover -s tools -p 'test_*summary.py'
```

**VERIFIED.** 11/11 testi läbisid. Sünteetilised katsed sisaldavad kahte ID-d reset'i ümber, tühi/laadimislogi, puuduv ja lisamata lind, vale instants/indeks, sama ajatempliga touch, ID korduvkasutus ja väljundi piirang.

## Kohaliku E1c.1 logi tulemus (6 rida)

```text
STARTUP OK | b16 | data OK | EAC off | TFP_Harmony + HitchcocksBirdsDiagnostics | 12/12 | prototype | early ready
instance=3138 reset=0 id=180 index=2 | request>stage>replace>spawn>accepted>added gs=1 add=140962ms sleeper/passive/sleeping=True/True/True update=unseen activate=unseen
id=180 | missing=187250ms death=unknown mapped=unknown area-cleared=unknown last-live=[186828ms timer=8 pending=1 touch=none] first-missing=[187877ms timer=-13 pending=0 touch=none]
instance=3138 reset=1 id=188 index=0 | request>stage>replace>spawn>accepted>added gs=1 add=245620ms sleeper/passive/sleeping=True/True/True update=259739ms after-add activate=unseen
id=188 | missing=unknown death=321435ms mapped=False area-cleared=321435ms last-live=[321004ms timer=200 pending=1 touch=set] first-missing=[unknown]
attempts=2 omitted=0 | visibility, living player presence, missing cause, quest=unknown
```

**VERIFIED logi põhjal.** ID 180 kadus 46,288 s pärast lisamist. Touch'i sündmust ei olnud logis, viimase elusa linnuga proovi timer=8 ja esimeses puuduva linnuga proovis timer=−13 ning pending=0. ID 188 tekkis eraldi pärast reset'i, update touch järgnes lisamisele, tema surma järel mapped=False ja ala cleared. Need on eraldi katsed.

**INFERRED.** ID 180 kadumine sobib vanilla taimeri lõppemise ajastusega. **UNVERIFIED** elusa mängija pidev lähedus, kadumise põhjus, nähtavus ja aktiivne quest. Kaamera vaatlus jääb inimese kontrollida. Järgmine katse saab kasutada sama kokkuvõtet.
