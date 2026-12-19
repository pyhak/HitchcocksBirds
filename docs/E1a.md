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

## Graafiline katse E1b harul

1. Kasuta selle haru juurkausta graafilises Linuxi terminalis, kus töötavad Steam ja X11 või XWayland. Vajalikud on ka Bubblewrap, xdpyinfo ja ülal näidatud MCS. Vaikimisi otsitakse üht olemasolevat testikoopiat kataloogist `$HOME/dev`. Jooks kasutab sellest ainult kirjutuskaitstud mängu. Kui koopiat pole, tee ülal kirjeldatud build ja `stage.sh`. Mitme koopia korral vali üks ning anna pärast build'i käsule argumendid `bash tools/trial.sh "$root" "$pkg"`. Ära käivita tavalist mängu paralleelselt.
2. Ühe olemasoleva testikoopia korral kompileerib ja käivitab järgmine käsk uue testiprofiili. Jäta esimene terminal avatuks. Steamile antakse ühenduseks PID-fail, toru ja kirjutuskaitstud klienditeek. Testikodu ja mänguandmed on igal korral tühjad. Oota terminalis kinnitust `STARTUP OK` ning kontrolli režiimi.

```bash
bash tools/trial.sh vanilla
```

3. Kopeeri esimese terminali trükitud `LOG=...` omistus teise terminali. Käivita seal repo juurest järgmine käsk menüüs ning uuesti pärast katset. Ära jaga algset logi. Kui puudub `STARTUP OK`, Steam ei ühendu või ilmuvad varasemad salvestused, välju mängust maailma avamata.

```bash
python3 tools/summary.py "$LOG"
```

4. Vali uus kohalik ühe mängija mäng, võrk väljas, kaart **Pregen06k01**, uus nimi. Ära ava serverit.
5. Korda kokkuvõttekäsku vaatluste ajal. Alusta väljaspool 100 ploki puhvrit. Kõnni mööda tänavat, peatu esimesel visuaalsel vaatlusel ja pane eraldi kirja kaadri aeg või ekraanisalvestuse aeg. Siis sisene hoonesse. Maja algus X/Z (228,−892), ala 2 keskme X/Z umbes (247.5,−874.5). Jälgi ka ala 1. Torni algus (−2317,2264), keskpunkt (−2287,2294). Liigu üles ala 19 juurde (täpsed `min/max` väärtused on kohalikus logis pärast ala sündmust). Valitud maja teine eksemplar on välja filtreeritud.
6. Võrdle `event=view` kaugust, `inside` ja `ray` väärtusi serveri `touch`, `stage`, `spawn`, `initial`, `added` ja `state` sündmustega. Sama looma seob `pending` → `id`, lisaks kontrolli instantsi, ala ja indeksit. Ära eelda, et kõik olekud muutuvad eri kaadritel. Kui valitud objekt puudub või `skip=` ilmub, jäta vastav mõõtmine lahtiseks.
7. Kui trader pakub sellele instantsile Cleari, aktiveeri rally ja märgi üles questi aktiivsus. Oota `reset`, jälgi uue ID sündi ja tapa vastane. Võrdle `death mapped=False`, `cleared`, mõlemat markerit ning tegelikku questi edenemist. Tee eraldi kontroll ilma aktiivse questita. Ära järelda questi täitumist ainult ala logist. Avalda üksnes anonüümne kokkuvõte.

Kokkuvõttes tähistab `FIRST_OPEN` sama instantsi, ala ja `probe` esimest stabiilset vaba kiirt. Võrdle aegu ainult ühe proovi piires. `unseen` loetleb selles instantsis ja alas nägemata sündmusi kogu jooksu peale. Kontrolli eraldi reset'i piire, `pending`, `id`, `index`, `mapIndex` ja `map=match`. `initial earlier=unknown` jätab lisamisele eelnenud ajaloo lahtiseks. [E1a.1 kontrollid ja piirangud](reports/E1a.1.md).

## E1b võrdlus

Pärast vanilla kliendi sulgemist kasuta `bash tools/trial.sh prototype`. Oota `STARTUP OK` lõpus sõna `prototype`. Mõlema käsu iga käivitus loob uue profiili. Taastamiseks välju maailma menüüsse ja ava sama testisalvestus Continue Game kaudu enne kliendi sulgemist. [Katse ja piirangud](reports/E1b.md).

Sünteetilised testid pärast ülal näidatud GAME_DIR ja MCS_EXE seadmist

```bash
python3 -B tools/test_summary.py
export MONO_PATH="$GAME_DIR/7DaysToDie_Data/Managed"
export LD_LIBRARY_PATH="$GAME_DIR/7DaysToDie_Data/MonoBleedingEdge/x86_64"
testdir=$(mktemp -d)
python3 tools/mono.py "$MCS_EXE" -noconfig -nostdlib -r:"$MONO_PATH/mscorlib.dll" -out:"$testdir/TestSlot.exe" tools/TestSlot.cs src/SingleSlot.cs
python3 tools/mono.py "$testdir/TestSlot.exe"
```

## E1b.1 taastamine ja Clear-ülesanne

Värske profiil on endiselt vaikimisi. Sama E1 testisalvestuse jätkamiseks anna selge režiim ja olemasoleva run-kataloogi tee, näiteks

```bash
bash tools/trial.sh prototype --resume "$run"
```

Asenda `$run` eelmise jooksu `LOG` tee kataloogiga. Skript kontrollib testijuurt, profiili õigusi, linke, režiimi ja Pregen06k01 salvestust. Eelmise logi säilitab eraldi failina. Käivitusloogika kontrollib uuesti pakendit, andmeteed, EAC-d ja modide nimekirja. Vali Continue Game. Testid tee ükshaaval.

Taastamise korduseks kasuta pärast vana testimaailma sleeper'i lähtestust tänaval `tp 247 42 -900` ja `tp 247 49 -874`. Oota lisamissündmust. Eemalolekuks `tp 400 42 -1100`, oota 8 s, pöördu tagasi tänavale, oota 8 s, sisene samasse alasse. Korda 62 s eemalolekuga. Kohalikus logis `[HB.E1b.1]` sisaldab sekundiliste vahedega mõõtmisi. Jäta maailm pausita, et taimerid töötaksid.

Kindla Clear-katse käivitamiseks lisa `--quest` (ka `--resume` korral võimalik). See lubab ainult testmaja valimise konsoolist antud `givequest tier1_clear` ülesandele. Aktiveeri rallipunkt mängus. Ülesande sihtkoha valik ei muuda ClearSleepers loogikat. Logi `event=quest` sisaldab eesmärkide olekuid ja olemasolevaid markereid.
