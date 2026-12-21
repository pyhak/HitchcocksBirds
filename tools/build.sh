#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
GAME_DIR=$(realpath -e -- "${GAME_DIR:?Set GAME_DIR}")
export GAME_DIR
[[ -n "$GAME_DIR" && "$GAME_DIR" != / && -x "$GAME_DIR/7DaysToDie.x86_64" && ! -L build ]]
m=$GAME_DIR/7DaysToDie_Data/Managed
h=$GAME_DIR/Mods/0_TFP_Harmony
mkdir -p build
out=$(mktemp -d "$PWD/build/package.XXXXXXXX")
dll=HitchcocksBirds.dll
if [[ -n ${MCS_EXE:-} ]]; then
    [[ -f "$MCS_EXE" ]]
    refs=()
    for f in "$m"/{mscorlib,System,System.Core,netstandard,UnityEngine.CoreModule,UnityEngine.PhysicsModule,Assembly-CSharp,MemoryPack,LogLibrary}.dll "$h/0Harmony.dll"; do
        refs+=("-r:$f")
    done
    MONO_PATH="$m:$h" LD_LIBRARY_PATH="$GAME_DIR/7DaysToDie_Data/MonoBleedingEdge/x86_64" \
      timeout 60 python3 tools/mono.py "$MCS_EXE" -noconfig -nostdlib -target:library -warnaserror \
      "${refs[@]}" -out:"$out/$dll" $(find src -name "*.cs" | LC_ALL=C sort) >&2
else
    timeout 90 dotnet build HitchcocksBirds.csproj -c Release -o "$out" >&2
fi
install -m644 ModInfo.xml HitchcocksBirds.cfg "$out/"
mkdir "$out/profiles"; install -m644 profiles/conservative.cfg profiles/all-birds-test.cfg "$out/profiles/"
# E5.2 bird tier classes, generated from the installed game data (never committed).
mkdir "$out/Config"
# E10.2 main menu picture (client-side XUi patch + the approved PNG, git blob 6f5f15a5…).
mkdir "$out/Config/XUi_Menu" "$out/Textures"
install -m644 xui/XUi_Menu/windows.xml "$out/Config/XUi_Menu/"
# Always heavily overcast sky (biome weather cloud thickness only).
install -m644 xml/biomes.xml "$out/Config/"
# alpha.3 balance: honey from stumps/medicine cabinets, antibiotics in bird bags.
install -m644 xml/gameevents.xml xml/loot.xml "$out/Config/"
install -m644 art/HitchcocksBirds-menu.png "$out/Textures/"
python3 -B tools/gen_classes.py "$GAME_DIR/Data/Config/entityclasses.xml" "$out/Config/entityclasses.xml" \
    "$GAME_DIR/Data/Config/items.xml" "$out/Config/items.xml" >&2
[[ -s "$out/$dll" && -s "$out/Config/entityclasses.xml" && $(find "$out" -mindepth 1 -printf '%P\n' | LC_ALL=C sort) == Config$'\n'Config/XUi_Menu$'\n'Config/XUi_Menu/windows.xml$'\n'Config/biomes.xml$'\n'Config/entityclasses.xml$'\n'Config/gameevents.xml$'\n'Config/items.xml$'\n'Config/loot.xml$'\n'HitchcocksBirds.cfg$'\n'"$dll"$'\n'ModInfo.xml$'\n'Textures$'\n'Textures/HitchcocksBirds-menu.png$'\n'profiles$'\n'profiles/all-birds-test.cfg$'\n'profiles/conservative.cfg ]]
echo "$out"
