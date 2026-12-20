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
dll=HitchcocksBirds.Diagnostics.dll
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
    timeout 90 dotnet build HitchcocksBirds.Diagnostics.csproj -c Release -o "$out" >&2
fi
install -m644 ModInfo.xml HitchcocksBirds.cfg "$out/"
# E5.2 bird tier classes, generated from the installed game data (never committed).
mkdir "$out/Config"
python3 -B tools/gen_classes.py "$GAME_DIR/Data/Config/entityclasses.xml" "$out/Config/entityclasses.xml" \
    "$GAME_DIR/Data/Config/items.xml" "$out/Config/items.xml" >&2
[[ -s "$out/$dll" && -s "$out/Config/entityclasses.xml" && $(find "$out" -mindepth 1 -printf '%P\n' | LC_ALL=C sort) == Config$'\n'Config/entityclasses.xml$'\n'Config/items.xml$'\n'"$dll"$'\n'HitchcocksBirds.cfg$'\n'ModInfo.xml ]]
echo "$out"
