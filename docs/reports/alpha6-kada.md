# alpha.6: Hunter and Tactical slingshots, iron and steel balls

22 December 2026, branch `feat/hb-kada-tiers`, V3.5.0 (b16). How it plays and works: [KADA.md](../KADA.md).

## Result

Three slingshots and three balls in six allowed combinations run on one table (`src/Core/KadaTypes.cs`). `hbKada` keeps its ID, numbers, mesh file (byte-identical to alpha.5) and single ammo.

## Seen in the game

Isolated trial profile, one client as single-player host.

| Check | Result |
| --- | --- |
| alpha.5 save opened with this build | plain slingshot in its slot, 207 stones and the full bag kept, no new errors (the 117 prefab mapping errors were in every alpha.5 log too) |
| New player | one plain slingshot and 20 Small Stones only |
| Hunter and Tactical, first and third person | rest, draw, full draw, shot, weapon switch; the wrist brace stays clear of the hand |
| Balls in the pouch | stone, dark iron and bright steel are told apart; a loaded steel ball survives save and load |
| R when not drawing | vanilla ammo wheel, 2 entries on the Hunter, 3 on the Tactical; the loaded ball returns to the bag |
| R while drawing | cancels the draw, no wheel, no ball used |
| Tactical + steel, body | 135 = 90 x 1.5 (Adventurer) |
| Hunter + iron | body 75, head 150, lethal headshot with the private crack |
| Plain slingshot, body | 37, as in alpha.5 |
| Guest damage package | honest 37 passes (ceiling 83); a forged 60000 is cut to 298 and 286 |
| Bows 21 and 36 | Hunter unlocks at exactly 21, Tactical and Steel Ball at exactly 36; Iron Ball open from the start |
| Iron Balls by hand | 2 Forged Iron gave 10 |
| Lure on wood | iron ball on a cellar door woke and drew the bird behind it (open since alpha.5) |

## Checked offline only

Draw boundaries of each slingshot, all allowed and forbidden combinations, damage scaling, odds independent of the ball, repeated packages, ceiling for honest maximum perks, XML against the installed game, model conversion of all three FBX files, package content.

Screenshots for the owner (not in the repository): `build/alpha6-screenshots/`.

## Found and fixed on the way

- `tools/kada.py` split every face as a fan. The Hunter and Tactical forks are single concave faces, so the fan filled the gap between the prongs with dark triangles. Concave faces are now cut ear by ear. The art files were right and are unchanged.
- The vanilla bow skill page has room for five rows and no paging. The slingshots are therefore listed among the unlocks of the Iron Crossbow and Compound Bow rows.

## Remaining risks

- No second computer: guest play, a guest's view of the balls and the ceiling against a real guest's perks are not verified. A cut is logged as `guest damage cut`.
- The ceiling allows for perks, buffs and a sneak attack, so a modified client can still claim about twice the honest body damage standing and five times crouched. Ammo count stays with the guest's client, as in vanilla.
- Workbench crafting of Hunter, Tactical and Steel Ball, repair with a Repair Kit, wear to breaking, armor penetration and the Archery bonus were not run in the game; they use vanilla mechanisms.
- Balance of the Tactical against Titans and late Blood Moons needs play time.
- Host and guests need the same package: alpha.5 does not know the new items.

## Package

`build/HitchcocksBirds-0.1.0-alpha.6-coop.zip`, SHA256 `9ac2b5367599022816155b42bc36e819723899a4ad388c3ae050aa64ea36f2e3`. Published as pre-release `v0.1.0-alpha.6-coop` at the owner's request.
