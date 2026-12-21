# Hitchcock's Birds • Kada 01

See on arenduskomplekt. Alpha.4 mängupakki pole muudetud. Ära kopeeri ZIP-i mängu Mods-kausta.

## Mudel

Allalaaditavas arhiivis olev HB_Kada.blend sisaldab pakitud tekstuuri, esitluskaamerat ja 76 kaadrit sagedusel 30 kaadrit sekundis.
Arhiivis olev HB_Kada.glb on iseseisev eelvaade. Unity jaoks kasuta Assets/HBKada kausta.
12 543 kolmnurka, üks materjal ja 2048 × 2048 värvitekstuur. Kõrgus umbes 23,5 cm.
FBX-i ja GLB nullpunkt on käepidemes 6 cm alaotsast. Blenderi esitlusstseenis on käepideme algus 6 cm maailma nullpunktist kõrgemal.
Draw ja Release on suhtelised kujumuutused. Puhkeasendis on mõlemad nullis.
Vinnastades liigub kivitasku 36,2 cm tagasi ja 4,6 cm üles.

## Unity

1. Kontrolli mängulogist Unity versiooni. Kasuta vastavat eraldi Built-In Render Pipeline projekti ja õiget sihtplatvormi.
2. Kopeeri komplekti Assets/HBKada projekti Assets alla. Menüüst vali Hitchcocks Birds → Build Kada.
3. Kontrolli HB_Kada.prefab materjali, mõõtu ja mõlemat kuju. Väljund on Build/HBKada/<target>/hbkada.unity3d.
4. Redaktori tööriist lülitab automaatse esitlusanimatsiooni välja, et mäng saaks vinnastust juhtida. Skripte pole vaja prefab'i külge kinnitada.
5. Kaasa KadaPose.cs modi kompileerimisse ühe korra. Loo iga käes hoitava mudeli jaoks eraldi KadaPose(model). Kutsu SetDraw(t) ainult vinnastamise ajal, t vahemikus 0 kuni 1. Esialgne täisvinnastus kestab 1,2 s. Kinnitatud lasu ajal kutsu Fired() ühe korra. Kutsu Tick(deltaTime) igal kaadril. Katkestamisel või relva vahetamisel kutsu Cancel(). Kliendi kuvakood ei kuluta laskemoona ega määra tabamust.

## Järgmine töö kohalikus 7 Days to Die projektis

- Loo eraldi katseharu. Kontrolli installitud V3.5 XML-i ja Assembly-CSharpi põhjal vinnastatava relva tegevust, haarde suunda, mudeli kinnitusi ja mürsu nõudeid.
- Lisa hbKada relv. Kasuta olemasolevat resourceRockSmall eset otse varudest. Kontrolli, kas relva tegevus ootab noole spetsiifilisi omadusi. Väldi kivi üldise viskamise, retseptide ja teiste relvade muutmist.
- Seo kohaliku mängija ja teiste mängijate käemudelid ning vinnastusolek. Lask peab kulutama ühe kivi. Tühistamine ei kuluta midagi. Ühenda mängu enda laskemoona ja tabamuse arvestusega ning väldi topeltkahju.
- Integration/ItemIcons/hbKada.png on läbipaistva taustaga ikoon.
- Pärast hbKada kirjeldamist käivita käsurealt järgmine käsk.

    python3 Integration/starter.py "$GAME_DIR/Data/Config" "$out/Config/items.xml" > starter-patch.xml

- Lisa väljundi configs-elemendi lapsed ehitatava modi entityclasses.xml olemasoleva configs-elemendi sisse. Säilita lindude definitsioonid. Genereeri puhta vanilla seadistuse põhjal. Kui teine mod muudab sama algvarustust, ühenda muudatused enne pakendamist. Olemasolevatele tegelastele skript midagi tagasiulatuvalt ei anna.
- Kontrolli värsket üksikmängu ja hosti koos külalisega. Kontrolli kivide arvu enne ja pärast lasku, tühistamist, uuesti liitumist, kaarega lendu ning tabamust. Ära asenda töötavat alpha.4 versiooni.

## Kontrollitud

Blender 4.3.2 importis mõlemad ekspordid koos kahe kuju ja animatsiooniga. Algvarustuse generaator läbis neli sünteetilist kontrolli. Unity tööriista ja mänguühendust pole selles keskkonnas kompileeritud ega käivitatud. Komplekt ei sisalda Unity AssetBundle'it, valmis relva XML-i ega 7 Days to Die mängufaile.

## Heli

Assets/HBKada/Audio sisaldab 13 monohelifaili. Ainult surmava pealasu puhul mängib laskja kliendis HB_KRRK.wav. Jäta sel juhul HB_Bird ja tavaline tabamusmüts mõlemad ära. Ära kasuta varasemaid krõksuversioone. Lask ja lennuvihin jäävad. Vaata docs/KADA.md.

Arhiiv sisaldab ka katseharu C# reegleid ja teste. Need sõltuvad HitchcocksBirds projektist. Kui töötad juba feat/hb-kada harus, siis ära kopeeri neid teist korda projekti.
