# Hitchcock's Birds – ühismäng sõpradega (0.1.0-alpha.2-coop)

Ainult sõpradele mõeldud, mängija hostitud privaatne maailm. Omanik hostib ja mängib ise; sõbrad liituvad. Paketti ei avaldata ning avalikku serverit ei avata. Mängu versioon on 7 Days to Die **V3.5.0 (b16)**, sama versioon kõigil mängijatel.

## Pakett (kõigile sama)

- `build/HitchcocksBirds-0.1.0-alpha.2-coop.zip`. Ehitamiseks: `bash tools/package.sh --coop 0.1.0-alpha.2`.
- SHA-256: `21007a977c8f5ebe10ed4e3b8e2950aa76efdae97b3c4c2c6225ec476d849fe1` (ka [PROGRESS.md](PROGRESS.md) MP real). Kontroll Linuxis: `sha256sum <zip>`. Kontroll Windowsis: `certutil -hashfile <zip> SHA256`.
- ZIP-is olev `HitchcocksBirds.cfg` lülitab kõik 7 linnumoodulit sisse. Cfg-d ei pea käsitsi vahetama. Kõigil peab olema sama ZIP; kui ühel mängijal on muu cfg või DLL, võib hostil ja kliendil olla erinev käitumine.

## Paigaldamine

1. Sulge mäng.
2. Paki ZIP lahti mängija Mods-kausta, nii et tulemus oleks `Mods/HitchcocksBirds/ModInfo.xml`:
   - **Linux:** `~/.local/share/7DaysToDie/Mods/`
   - **Windows:** `%APPDATA%\7DaysToDie\Mods\`. Kirjuta see aadress File Exploreri aadressiribale.
   - Kui kausta `Mods` pole, loo see. Mängu enda kausta jäävat `Mods/0_TFP_Harmony` ei tohi kustutada.
   - Kui sama kausta all on vana `HitchcocksBirdsDiagnostics`, kustuta see.
3. Käivita mäng **ilma EasyAntiCheatita**:
   - Ava 7 Days to Die launcher. Kui Steam küsib käivitusviisi, vali launcher.
   - Võta linnuke ära valikult **"Use EasyAntiCheat (EAC)"** ja vajuta **"Start game"**.
   - EAC-iga jäetakse mod vahele, sest ModInfo sisaldab `SkipWithAntiCheat`.
   - "Run && Save as default" salvestab EAC-ita käivituse vaikimisi seadeks. Seda pole vaja; tavamängu juurde naasmise kohta vaata allpool.

## Host (omanik)

1. **New Game.** Tee uus, ainult sõpradele mõeldud maailm uue nimega. Ära kasuta oma tavasalvestust ega trial-profiili maailma.
2. Vahelehel **Server**:
   - **Server Enabled** = Online
   - **Server Visibility** = Friends Only
   - **EAC Protected** = välja
   - **Crossplay Enabled** = välja (crossplay nõuab EAC-i)
   - **Game Password** = pane parool
   - **Max Players** = vastavalt sõprade arvule
3. Vajuta **Start**. Järgmistel kordadel vali **Continue Game** → sama mäng; serveri seaded jäävad samaks.
4. Ainult host loob ja eemaldab linde, otsustab kahju ja salvestab lindude olekud (`HitchcocksBirds-perches.txt` salvestuse kaustas). Seetõttu peab host olema mängus seni, kuni sõbrad mängivad.

## Sõber

1. Paigalda sama ZIP ja käivita mäng ilma EAC-ita, nagu eespool.
2. **Join a Game** → vahekaart **Friends** → vali hosti mäng → **Connect** → sisesta parool.
3. Kui mäng ei ilmu Friends alla, kasuta **Connect to IP...** hosti IP-aadressiga (vaikimisi **Game Port** 26900). Avalikku pordi edasisuunamist ära tee ilma vajaduseta.

## Logikontroll (igal mängijal pärast maailma laadimist)

Logi asukoht on Linuxis `~/.local/share/7DaysToDie/logs/` ja Windowsis `%APPDATA%\7DaysToDie\logs\`. Ava uusim `output_log_client__*.txt` ja otsi:

- Peamenüü taustaks on mustvalge Hitchcocki ja raisakotkaste pilt. Kui näed tavalist menüüvideot, ei ole mod laaditud.
- `Loaded Mod: HitchcocksBirds (0.1.0)`
- `[HB] config source=file enabled=on profile=all-birds modules=general,arrival,entry,sources,flocks,scouts,bloodmoon … errors=0`
- Umbes 20 s pärast mängu algust näitab ekraan tooltipi "Hitchcock's Birds: profile all-birds".

Kui `Loaded Mod` rida puudub, on mäng käivitatud EAC-iga või ZIP on vales kaustas (nt `Mods/HitchcocksBirds/HitchcocksBirds/`). Probleemist teatades lisa logist `[HB…]` read selle hetke ümbert ja kellaaeg mängus.

## Teadaolevad piirangud (alpha)

- **Esimesel õhtul võtke Clear-ülesanne hostil** (või jagage hosti ülesannet). Külalise enda ülesande puhul ei pruugi host enne rally't teada, et POI on ülesande oma, ja linnud võivad katusele ilmuda enne rally't.
- Lootbag'id: lind poetab (või ei poeta) sama vanilla koti, mis oleks poetanud tema asendatud zombi. Parve ja scout'i linnud kasutavad vanilla rändhordi/scout'i GameStage valikut. Koti otsustab ainult host.
- Kahe kliendiga pole päris katset veel tehtud. Esimene ühismäng ongi see test; vaata [PROGRESS.md](PROGRESS.md) MP4.
- **Clear-ülesande viimase linnu marker:** külalise (mitte-hosti) ekraanil võib kollane marker jääda POI keskele või tuppa, sest lindude register on ainult hostil. Ülesanne ise ja tapmiste arvestus töötavad hosti otsustusel. Kui marker on vales kohas, otsige viimast lindu katustelt.
- Puudel istuvate lindude asend on viimistlemata: mõni lind võib paista okstes "hõljuvat". Lähedale minnes ärkab lind ja ründab.
- Blood Moon: ühe mängija kohta kuni 8 samaaegset ründajat (vanilla `BloodMoonEnemyCount`); rohkem mängijaid tähendab suuremat parve.
- Taevas on alati tugevalt pilves (ainult pilvisus, vihm ja udu on vanilla). Uue maailma esimestel minutitel võib taevas veel selge olla, kuni ilm vahetub.
- Toores muna annab söömisel 75% tõenäosusega düsenteeria.
- Dedicated server ei ole toetatud.

## Tagasi tavamängu

1. Kustuta kaust `Mods/HitchcocksBirds/` (Linuxis `~/.local/share/7DaysToDie/Mods/`, Windowsis `%APPDATA%\7DaysToDie\Mods\`).
2. Käivita mäng uuesti EAC-iga: launcheris pane linnuke tagasi valikule "Use EasyAntiCheat (EAC)". Steami avalike serverite jaoks on EAC vajalik.
3. Ühismängu maailm laeb ka ilma modita: alles jäävad tavalised vaenlased. Lindude erivormid kaovad ning lindude asukohad unustatakse. Hilisemaks jätkamiseks paigalda sama ZIP tagasi enne selle maailma avamist.
