#!/usr/bin/env bash
# Offline gate: shell syntax, Python log tests, mod build and pure C# unit tests. No game launch.
# Usage: bash tools/check.sh [--fast]   (--fast skips the mod build)
set -euo pipefail
cd -P "$(dirname "$0")/.."
. tools/env.sh
for f in tools/*.sh tools/gui/*.sh; do bash -n "$f"; done
echo "shell syntax OK"
python3 -B -m unittest discover -s tools -p 'test_*summary.py' 2>&1 | tail -1
fast=0; if [[ ${1:-} == --fast ]]; then fast=1; shift; fi
if (( !fast )); then
    package=$(bash tools/build.sh)
    echo "build OK: $(cd "$package" && ls | tr '\n' ' ')"
    rm -rf -- "$package"
fi
m=$GAME_DIR/7DaysToDie_Data/Managed
export LD_LIBRARY_PATH="$GAME_DIR/7DaysToDie_Data/MonoBleedingEdge/x86_64"
out=$(mktemp -d "${TMPDIR:-/tmp}/hb-tests.XXXXXXXX")
trap 'rm -rf -- "$out"' EXIT
mapfile -t core < <(find src/Core -name '*.cs' | LC_ALL=C sort)
MONO_PATH="$m" timeout 60 python3 tools/mono.py "$MCS_EXE" -noconfig -nostdlib -warnaserror \
    -r:"$m/mscorlib.dll" -r:"$m/System.dll" -r:"$m/System.Core.dll" \
    -out:"$out/tests.exe" tests/*.cs src/SingleSlot.cs "${core[@]}" >&2
MONO_PATH="$m" timeout 60 python3 tools/mono.py "$out/tests.exe" "$@"
