# Larger backpack (alpha.5)

| | Vanilla V3.5.0 (installed XML) | alpha.5 |
| --- | ---: | ---: |
| Slots without a worn backpack (`BagSize`) | 48 | 63 (9 x 7) |
| Free of encumbrance at the start (`CarryCapacity`) | 32 | 45 |
| Encumbered slots at the start | 16 | 18 |
| Most slots, Large Backpack T6 (`MaxBagSize`) | 96 | 111 |
| Death bag (`playerBackpack`) | 120 | 136 |

- XML only: `xml/backpack.xml`, `xml/buffs.xml`, `xml/loot.xml`, `xui/XUi_InGame/windows.xml`.
- Pack Mule, pocket mods and worn backpacks add the same amounts as before. The sandbox carry option still scales only the vanilla 32.
- Buffs that unlock everything (god mode, Steroids, Twitch Pack Mule) unlock 111. Twitch "Encumbered" leaves 35 instead of 22.
- Toolbelt, chests and vehicles are unchanged. The inventory window keeps its size and scrolls, as in vanilla; six of the seven rows show at once.
- **Death:** the game drops everything into one bag and silently loses what does not fit. The largest load is 111 + 10 toolbelt + 13 equipment = 134, so the bag has 136 slots.
- **Existing saves:** the game resizes the bag at load. If the mod is removed later, or a worn backpack is taken off, items that no longer fit drop in a bag at the player's feet (vanilla behaviour).
- **Multiplayer:** the bag travels and is saved with its own slot count and a 32-bit length, so nothing is cut. Host and guests need the same mod version.
