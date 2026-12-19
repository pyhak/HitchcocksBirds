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

## Interaktiivne katse (veel tegemata)

1. Kasuta eraldi graafilist testiseanssi omaette kasutajakodu, lubatud Steam-seansi ja tühja mänguprofiiliga. Kontrolli, et Steami pilvesünkroonimine ei tooks sinna päris salvestusi ning vaikimisi kasutaja Mods on tühi. Kui eraldatus pole kindel, ära käivita. Loo selles keskkonnas uus `root` käsuga `tools/stage.sh`. Ära käivita algse installi binaari.
2. Käivita ainult klient. Allolev käsk eeldab, et `root` on värske testikoopia absoluutne tee ja eraldi testiseanss on juba olemas.

```bash
(
  set -eu
  cd "${root:?}/game"
  test -z "$(find "$root/user" -mindepth 1 -print -quit)"
  test "$(ls -A Mods | LC_ALL=C sort)" = $'0_TFP_Harmony\nHitchcocksBirdsDiagnostics'
  export HB_E1A=1 XDG_CONFIG_HOME="$root/home/.config" XDG_DATA_HOME="$root/home/.local/share"
  ./7DaysToDie.x86_64 "-UserDataFolder=$root/user" -logfile "$root/client.log"
)
```

3. Enne maailma loomist kontrolli teisest terminalist `grep -E 'Overriding default user data|Not started with EAC|Loaded Mod:|HB.E1a' "$root/client.log"`. Nõutud on uus andmetee, EAC väljas, ainult TFP_Harmony ja HitchcocksBirdsDiagnostics, `ready hooks=12/12`, mitte ühtegi `skip=`. Vali uus kohalik ühe mängija mäng, võrk väljas, kaart **Pregen04k4**, uus nimi. Ära ava serverit.
4. Jälgi `tail -F "$root/client.log" | grep --line-buffered -F '[HB.E1a]'`. Alusta väljaspool 100 ploki puhvrit. Kõnni mööda tänavat, peatu esimesel visuaalsel vaatlusel ja pane eraldi kirja kaadri aeg või ekraanisalvestuse aeg. Siis sisene hoonesse. Maja algus X/Z (1402,1182), ala 2 keskme X/Z umbes (1421.5,1199.5). Jälgi ka ala 1. Torni algus (−1443,1188), keskpunkt (−1413,1218). Liigu üles ala 19 tegeliku `min/max` järgi. Valitud maja teine eksemplar on välja filtreeritud.
5. Võrdle `event=view` kaugust, `inside` ja `ray` väärtusi serveri `touch`, `stage`, `spawn`, `added` ja `state` sündmustega. Sama looma seob `pending` → `id`, lisaks kontrolli instantsi, ala ja indeksit. Ära eelda, et kõik olekud muutuvad eri kaadritel. Kui valitud objekt puudub või `skip=` ilmub, jäta vastav mõõtmine lahtiseks.
6. Kui trader pakub sellele instantsile Cleari, aktiveeri rally ja märgi üles questi aktiivsus. Oota `reset`, jälgi uue ID sündi ja tapa vastane. Võrdle `death mapped=False`, `cleared`, mõlemat markerit ning tegelikku questi edenemist. Tee eraldi kontroll ilma aktiivse questita. Ära järelda questi täitumist ainult ala logist. Avalda üksnes anonüümne kokkuvõte.
