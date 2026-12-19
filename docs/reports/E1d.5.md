# E1d.5 – räästad sihtkohaks ja pikem lend
- **Sihtkohad.** Flock märgib põhikatuse lahtri räästaks, kui tänava poolne (−z) naaber puudub või on üle 1,5 ploki madalamal ning tagumine (+z) naaber on olemas ega ole üle 1,1 ploki madalamal. Korstnad ja tipud jäävad välja. Saabumise sihtkohaks sobib ainult tänavalt nähtav räästas.
- **Lend.** Marsruut on kuue vahepunktiga:
  1. tõus +6;
  2. maja taha, 24 plokki keskpunktist +z suunas ja 14 plokki linnu poolele, +11;
  3. küljele 30 plokki, +9;
  4. tänava kohale, 18 plokki sihtkohast −z suunas, +6;
  5. 3 plokki sihtkoha ette, +2,5;
  6. maandumine.
  Kiirus on 7 plokki/s, kahel viimasel lõigul 55%. Maandudes pöörab lind näoga tänava poole (yaw 180, SleeperSpawnLookDir=back).
- **VERIFIED mängus (agendi katse, värske Offline Pregen06k01, `--early --flock`).** Pool: roof=176, roofEaves=14. Planeeritud lennud: ID 179 (241.5,52.65,−877.5) → (243.5,50.65,−884.5) ja ID 181 (251.5,50.65,−877.5) → (248.5,52.15,−880.5). Mängija `tp 245 39 -912`: takeoff 184,97 s, landed 205,89 ja 206,09 s (~21 s), sleeping=True. Esimesel kaadril on linnud taevas maja kummalgi pool. `end` ega `keep end` ei tulnud.
- **Tänavalt (245,39,−903) nähtav pärast maandumist.** Üks lind katuseakna kohal, kaks paremal räästal (üks neist ala 2 E1c lind) ja kolm veranda katusel, kokku 6. Pildid on kohalikud.
- **UNVERIFIED.** Lennuanimatsioon lähedalt, kokkupõrked (vahepunktid on katusejoonest kõrgemal), ärkamine ja Clear mitme linnuga, olukord, kus mängija on lennu ajal väga lähedal, ning taastamine pärast laadimist. Mängija sai alguses kahju. Põhjus on teadmata, sest linnud olid lennu ajal AI-ta.
- **Järgmine samm.** Ärkamine ja Clear mitme linnuga (E1b.1 sarnaselt), seejärel maandumiskohtade salvestamine laadimise üle.
