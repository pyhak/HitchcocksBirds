#!/usr/bin/env bash
# Always stage into a new private directory, never into an existing installation.
set -euo pipefail
umask 077
cd "$(dirname "$0")/.."
g=$(realpath -e -- "${GAME_DIR:?Set GAME_DIR}")
parent=$(realpath -e -- "${TEST_PARENT:?Set TEST_PARENT}")
pkg=$(realpath -e -- "${1:?Pass package directory}")
dll=HitchcocksBirds.Diagnostics.dll
[[ -d "$parent" && "$parent" != / && "$g" != / && -x "$g/7DaysToDie.x86_64" ]]
for protected in "$g" "$(dirname "$g")" "$HOME/.local/share/Steam" \
    "$HOME/.local/share/7DaysToDie" "$HOME/.config/unity3d" "$PWD"; do
    protected=$(realpath -m -- "$protected")
    [[ "$parent/" != "$protected/"* ]] || { echo "Unsafe test parent" >&2; exit 1; }
done
[[ "$pkg" == "$PWD"/build/package.* && -s "$pkg/$dll" && ! -L "$pkg/$dll" ]]
[[ "$(find "$pkg" -mindepth 1 -printf '%f\n' | LC_ALL=C sort)" == "$dll"$'\n'ModInfo.xml ]]
cmp ModInfo.xml "$pkg/ModInfo.xml"
cd "$g"
files=(7DaysToDie.x86_64 7DaysToDie_Data Data UnityPlayer.so libstdc++.so.6 platform.cfg steam_appid.txt steamclient.so Licenses)
tfp=Mods/0_TFP_Harmony
[[ ! -L Mods && -z "$(find "${files[@]}" "$tfp" -type l -print -quit)" ]]
need=$(du -sbc "${files[@]}" "$tfp" | tail -1 | cut -f1)
free=$(df --output=avail -B1 "$parent" | tail -1)
(( free > need + 4294967296 )) || { echo "Insufficient space" >&2; exit 1; }
root=$(mktemp -d "$parent/hb-e1a.XXXXXXXX")
mkdir -p "$root"/{home,user,game/Mods/HitchcocksBirdsDiagnostics}
cp -R --reflink=auto -- "${files[@]}" "$root/game/"
cp -R --reflink=auto -- "$tfp" "$root/game/Mods/"
install -m644 "$pkg"/{ModInfo.xml,HitchcocksBirds.Diagnostics.dll} "$root/game/Mods/HitchcocksBirdsDiagnostics/"
[[ -z "$(find "$root" \( -type l -o -type f -links +1 \) -print -quit)" ]]
echo "$root"
