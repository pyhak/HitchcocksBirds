# E1a – arenduskeskkond ja vanilla mõõtmise esimene tulemus

**Osaline tulemus.** Eraldatud Linuxi klient laadis diagnostika ja registreeris kõik 12 vaatluspunkti. Väljalülitus töötas. Mängumaailma sündmusi ei saadud. Tänavalt nähtavus, ärkamine ja Clear on endiselt lahtised.

Baas `main` · `1a20a7472460caa55784de1e93f8f0ac585f1de1`. Haru `feat/e1a-diagnostics`. Alused [WORK.md](../WORK.md) ja [E0.1 d734c84](https://github.com/pyhak/HitchcocksBirds/blob/d734c842694acac9c738274841e7db0de815f456/docs/reports/E0.1.md). Git-transpordi DNS-tõrke tõttu kontrollitud GitHubi ühendusega. [Korratavad käsud ja mängija katse](../E1a.md).

## VERIFIED – keskkond ja kontrollimeetod

- Bazzite 45.20261123.1 Kinoite, Linux x86-64 ELF, Unity 2022.3.62f2. Eraldatud kliendi logi kinnitab V3.5.0 (b16), LinuxPlayer 64 Bit. `7DaysToDie_Data/Managed/Assembly-CSharp.dll` SHA-256 `50f299de7f4e2d1855f8bca31a9121ba0856a7b704e8fd9e1f2a7c6c78e1054c` kattus E0.1-ga.
- Kasutati olemasolevat Mono C# kompilaatorit 6.13.0.0 (Wine Mono 11.3.0), mängu `MonoBleedingEdge/x86_64/libmonobdwgc-2.0.so`, Python 3.15.2 ning Bubblewrap 0.13.1. SDK-d ega ilspycmd-d polnud PATH-is. Ametliku SDK allalaadimisaadress ei lahenenud. Paigaldusi polnud vaja. SDK-põhine csproj jäi testimata.
- Kohaliku refleksiooni järgi `IModApi.InitMod(Mod) → void`, `HarmonyLib.Harmony(string)`, `HarmonyMethod(MethodInfo)`, `Harmony.Patch(MethodBase, HarmonyMethod × 4 või 5) → MethodInfo`. TFP wrapper 1.1.1.1, `Mods/0_TFP_Harmony/0Harmony.dll` 2.13.0.0. Täpsed 12 argumendiloendit on [Diagnostics.InitMod](../../src/Diagnostics.cs). `Hook` kontrollib tüüpi, parameetreid ja tagastust, vea korral logib ühe `skip`. Kasutusel on ainult void-postfixid, väljastatud tulemust loetakse väärtusena. Puuduvad mängu XML-patchid ja enda spawnivalik.
- `tools/build.sh` MCS-haru läbis kompileerimise hoiatuste käsitlemisega vigadena. Pakendis oli täpselt kaks faili. DLL-i kontrollsumma paigalduses ja build'is oli sama, SHA-256 `e64cabef83679d9b8c9e21e1d1528ee45e424074c7964dcbddff48c0527a45c9`. XML-id parsiti, shelli süntaks kontrolliti. Paigaldaja tõrjus sihina mängukataloogi ja repo.

## VERIFIED – laadimisteed ja eraldatus

`ModManager.LoadMods` kasutab `get_ModsBasePath` kaudu `GameIO.GetDeviceLocalUserGameDataDir()/Mods` ja erineva tee korral `ModsBasePathLegacy` (Linuxil Unity andmekataloogi kõrval olev `Mods`). Installis olid `0_TFP_Harmony` ja `Undead-Water-III`. Varukoopiad `Mods.1`, `Mods.old` ja eraldi Vanilla kataloog jäid välja. Kasutaja vaikimisi `.local/share/7DaysToDie/Mods` puudus. Steam Workshopi kohalikku 251570 sisukataloogi ei leitud.

`GameIO.InitializeUserDataPaths` arvestab etteantud andmejuurt. `GetDefaultUserGameDataPath/GetUserGameDataPath` eristavad platvormi kohalikku ja rändsalvestust. `GetSaveGameRootDir` kasutab Saves ning `GetSaveGameLocalRootDir` SavesLocal. Tavaprofiilis olid ka GeneratedWorlds ja logs, Unity eraldi `.config/unity3d/The Fun Pimps/7 Days To Die` all prefs ja Player.log. Platvormi pilvesünkroonimist ei testitud.

Enne kopeerimist oli vaba umbes 85 GiB, Data ligikaudu 24 GiB. `tools/stage.sh` mõõtis ruumi enne iga koopiat. Värske juur, sõltumatud failid, sümbol- ja kõvalinkide kontroll, tühi kasutajakodu ja kasutajaandmete kataloog. `tools/smoke.sh` andis kliendile ainult testikoopia, süsteemi lugemiseks ja ajutised kirjutusalad. EAC oli logist kinnitatult väljas. Ei kasutatud `-dedicated` ega avatud avalikku serverit.

## Anonüümne sündmuste tabel

Ajad sekundites alates vastava protsessi algusest. Tegelikud kliendivaatlused, serverisündmusi pole.

| Jooks | Aeg | Tulemus |
|---|---:|---|
| sees | 0,056 | LinuxPlayer V3.5.0 (b16) |
| sees | 0,121 / 0,355 | eraldi UserDataFolder / EAC väljas |
| sees | 1,414 | TFP_Harmony ja HitchcocksBirdsDiagnostics laaditud |
| sees | 1,430 | Harmony algseadistus valmis |
| sees | 1,785 | ready hooks=12/12, seejärel Loading done |
| väljas | 1,679 | disabled, ühtegi diagnostika olekusündmust ei olnud |

`tools/check.py` kinnitas mõlemas lõppjooksus täpselt kaks modi, järjestuse ja kõrvaliste modide puudumise. **BLOCKED** klient ei saanud eraldatud Steam-seanssi, EOS teatas DNS-veast ja graafiline kuva polnud ligipääsetav. Esialgne laadimisproov piirati 75 sekundiga, lõplikud käivitused lõpetas 20 s ajapiir (124). Laadimine oli selleks ajaks lõppenud. Uut mängumaailma ei loodud. Aktiivset Cleari ega serverisündmuste järjekorda ei kontrollitud.

## Mõõtmise piirid ja E1b

**VERIFIED staatiliselt.** `Data/Worlds/Pregen04k4/prefabs.xml` sisaldab maja asukohas (1402,35,1182), pööre 0, ning torni (−1443,37,1188), pööre 1. XML-i kõrgus on maapinna viide. `Data/Prefabs/POIs/house_burnt_01.xml` alad 1 ja 2 on GroupGenericZombie, grupi ID 2. `skyscraper_04.xml` ala 19 on animalZombieVulture, ID 0. `Match` võrdleb käitusajal instantsi, pööratud loendi algust ja suurust mõlema maailmapiiriga ning grupi nime ja ID-d. **UNVERIFIED** tegelik vastavus ja vulture'i loomine.

**INFERRED – kuidas lugeda tulevasi sündmusi.** `View` mõõdab kohaliku mängija XZ-kaugust nelja kaadri tagant ja logib viie ploki vööndi, ruumisoleku või kiire oleku muutuse. `Sample` valib ala keskme kohal esimese ülalt tabatud collider'i ja proovib punkti 0,25 plokki kõrgemal. Esimene `ray=open` on proovi tulemus. Veendu visuaalselt, et tabati sobivat välispinda. Laadimata geomeetria, dekoratsioon, enesevari, kaamera suund ja kaadrite vahed võivad anda eksitava tulemuse. See pole renderduse mõõt.

Serveri `Touch` tähistab tegelikku puudutusotsust, ka grupi kaudu. `UpdatePlayerTouched` annab loomisaegse GS-i, `Spawn` järel on näha valitud klassi ID, indeks ja sama indeksiga ootel ID-d, `AddEnemyToWorld` järel tegelik klass, ID ja lipud. `state` eristab passiivsust, magamist, attackTarget ja vulture'i currentTarget väärtust. Postfixi aeg ei ole meetodi sisenemisaeg. Sisemise `ClearedUpdate` kirje võib eelneda välise `EntityDied` kirjele. `missing` ei tähenda surma. Sama protsessi kaadreid ei saa võrdsustada eraldi masinate kelladega.

**UNVERIFIED – enne E1b-d.** Kas pind oli juba nähtav esimesel valikul? Kas passiivsuse lõpp ja ärkamine erinesid? Kas kollane ja punane marker juhatasid sama sihtmärgini? Kogu üks interaktiivne võrdlusjooks kummagi instantsiga ning võimalusel aktiivse Cleariga. Seejärel katseta ühe vanilla valiku ümberpaigutust, säilita algne omanik ja kontrolli surma, taastamist ja reset'i. Varasema ajastuse otsus jääb E1c-sse.
