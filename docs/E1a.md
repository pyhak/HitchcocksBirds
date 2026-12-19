# E1a diagnostika kasutamine Linuxis

Vaatlus on vaikimisi väljas. Muutuja `HB_E1A=1` lubab selle protsessi käivitamisel. Mõõtmine on mõeldud ainult eraldi testikoopiale. [Tulemused ja piirangud](reports/E1a.md).

## Kontrollitud build

Käivita repo juurest. Asenda Steam-teegi asukoht vajaduse korral. MCS-i tee viitab siin juba olemas olnud Wine Mono 11.3.0 kompilaatorile. Kasuta ainult usaldatud kohalikku kompilaatorit. Python laadib mängu Linuxi Mono teegi oma protsessi ega käivita Protonit.

```bash
export COMMON="$HOME/.local/share/Steam/steamapps/common"
export GAME_DIR="$COMMON/7 Days To Die"
export MCS_EXE="$COMMON/Proton - Experimental/files/share/wine/mono/wine-mono-11.3.0/lib/mono/4.5/mcs.exe"
export TEST_PARENT="$HOME/dev"
pkg=$(bash tools/build.sh) && ls -1 "$pkg"
```

Oota ainult `HitchcocksBirds.Diagnostics.dll` ja `ModInfo.xml`. Alternatiiv juba olemasoleva SDK-ga on `unset MCS_EXE` ja sama build-käsk. SDK-rada on kontrollimata. Projekt kasutab kohalikke viiteid, sh MemoryPack ja LogLibrary. Ära lisa mängu ega Harmony DLL-e paketti.

## Eraldatud laadimiskatse

`TEST_PARENT` peab olema olemasolev isiklik kataloog väljaspool repot, mängu, Steami ja kasutajaandmeid. Iga paigaldus saab uue juhunime. Varu vähemalt kopeeritavate failide maht ja 4 GiB lisaks. Kasuta Btrfs-i korral võimalusel sama failisüsteemi. Skript lubab copy-on-write koopiat, välistab sümbol- ja kõvalingid. Kasuta uut koopiat iga jooksu jaoks.

```bash
root=$(timeout 120 bash tools/stage.sh "$pkg") || exit 1
printf '%s\n' "$root"
HB_E1A=1 bash tools/smoke.sh "$root"
python3 tools/check.py "$root/client.log"
```

`smoke.sh` käivitab Linuxi kliendi ilma EAC, kuva, Steam-seansi ja dedicated-liputa. Bubblewrap annab kirjutusõiguse testijuurele ja hoiab selle mängualampuu kirjutuskaitstuna. See ei taga võrguühenduse puudumist väljaspool auditi liivakasti. Käivitus peatub 20 s järel (timeout 124). Kontrolli logi ka ajalimiidi korral. Laadimise kinnitab kontrollskript, väljumiskood 124 üksi ei kinnita midagi. Väljalülituse katseks tee uus paigaldus, kasuta `HB_E1A=0` ning lisa kontrollkäsule `--disabled`.

## Graafiline E1a.1 katse

1. Kasuta selle haru juurkausta graafilises Linuxi terminalis, kus töötavad Steam ja X11 või XWayland. Vajalikud on ka Bubblewrap, xdpyinfo ja ülal näidatud MCS. Vaikimisi otsitakse üht olemasolevat testikoopiat kataloogist `$HOME/dev`. Jooks kasutab sellest ainult kirjutuskaitstud mängu. Kui koopiat pole, tee ülal kirjeldatud build ja `stage.sh`. Mitme koopia korral vali üks ning anna pärast build'i käsule argumendid `bash tools/trial.sh "$root" "$pkg"`. Ära käivita tavalist mängu paralleelselt.
2. Ühe olemasoleva testikoopia korral kompileerib ja käivitab järgmine käsk uue testiprofiili. Jäta esimene terminal avatuks. Steamile antakse ühenduseks PID-fail ja toru. Testikodu ja mänguandmed on igal korral tühjad. Graafiline käivitus ja Steamiga ühendumine on kontrollimata.

```bash
bash tools/trial.sh
```

3. Kopeeri esimese terminali trükitud `LOG=...` omistus teise terminali. Käivita seal repo juurest järgmine käsk menüüs ning uuesti pärast katset. Ära jaga algset logi. Kui puudub `STARTUP OK`, Steam ei ühendu või ilmuvad varasemad salvestused, välju mängust maailma avamata.

```bash
python3 tools/summary.py "$LOG"
```

4. Vali uus kohalik ühe mängija mäng, võrk väljas, kaart **Pregen04k4**, uus nimi. Ära ava serverit.
5. Korda kokkuvõttekäsku vaatluste ajal. Alusta väljaspool 100 ploki puhvrit. Kõnni mööda tänavat, peatu esimesel visuaalsel vaatlusel ja pane eraldi kirja kaadri aeg või ekraanisalvestuse aeg. Siis sisene hoonesse. Maja algus X/Z (1402,1182), ala 2 keskme X/Z umbes (1421.5,1199.5). Jälgi ka ala 1. Torni algus (−1443,1188), keskpunkt (−1413,1218). Liigu üles ala 19 juurde (täpsed `min/max` väärtused on kohalikus logis pärast ala sündmust). Valitud maja teine eksemplar on välja filtreeritud.
6. Võrdle `event=view` kaugust, `inside` ja `ray` väärtusi serveri `touch`, `stage`, `spawn`, `initial`, `added` ja `state` sündmustega. Sama looma seob `pending` → `id`, lisaks kontrolli instantsi, ala ja indeksit. Ära eelda, et kõik olekud muutuvad eri kaadritel. Kui valitud objekt puudub või `skip=` ilmub, jäta vastav mõõtmine lahtiseks.
7. Kui trader pakub sellele instantsile Cleari, aktiveeri rally ja märgi üles questi aktiivsus. Oota `reset`, jälgi uue ID sündi ja tapa vastane. Võrdle `death mapped=False`, `cleared`, mõlemat markerit ning tegelikku questi edenemist. Tee eraldi kontroll ilma aktiivse questita. Ära järelda questi täitumist ainult ala logist. Avalda üksnes anonüümne kokkuvõte.

Kokkuvõttes tähistab `FIRST_OPEN` sama instantsi, ala ja `probe` esimest stabiilset vaba kiirt. Võrdle aegu ainult ühe proovi piires. `unseen` loetleb selles instantsis ja alas nägemata sündmusi kogu jooksu peale. Kontrolli eraldi reset'i piire, `pending`, `id`, `index`, `mapIndex` ja `map=match`. `initial earlier=unknown` jätab lisamisele eelnenud ajaloo lahtiseks. [E1a.1 kontrollid ja piirangud](reports/E1a.1.md).
