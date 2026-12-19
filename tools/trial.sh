#!/usr/bin/env bash
# Reuse the read-only staged game. Each run gets a private, empty profile.
set -euo pipefail
umask 077
cd -P "$(dirname "$0")/.."
case ${1:-vanilla} in
    vanilla) enabled=0; if (( $# )); then shift; fi ;;
    prototype) enabled=1; shift ;;
    */*|hb-e1a.????????) enabled=0 ;;
    *) echo "Use vanilla or prototype" >&2; exit 2 ;;
esac
if (( $# == 0 )); then
    common="$HOME/.local/share/Steam/steamapps/common"
    export GAME_DIR=${GAME_DIR:-"$common/7 Days To Die"}
    export MCS_EXE=${MCS_EXE:-"$common/Proton - Experimental/files/share/wine/mono/wine-mono-11.3.0/lib/mono/4.5/mcs.exe"}
    roots=("${TEST_PARENT:-$HOME/dev}"/hb-e1a.????????)
    [[ ${#roots[@]} == 1 && -d ${roots[0]} ]] ||
        { echo 'Expected one existing stage. See docs/E1a.md.' >&2; exit 1; }
    package=$(bash tools/build.sh)
    set -- "${roots[0]}" "$package"
fi
root=$(realpath -e -- "${1:?Pass stage root}")
pkg=$(realpath -e -- "${2:?Pass build package}")
original=$(realpath -e -- "${GAME_DIR:?Set GAME_DIR}")
home=$(realpath -e -- "${HOME:?}")
game=$root/game
mod=HitchcocksBirdsDiagnostics
dll=HitchcocksBirds.Diagnostics.dll
[[ $root == */hb-e1a.???????? && -O $root && $(stat -c %a "$root") == 700 ]]
[[ -d $root/home && -d $root/user && -x $game/7DaysToDie.x86_64 ]]
[[ $pkg == "$PWD"/build/package.???????? && -s $pkg/$dll ]]
for protected in "$original" "$(dirname "$original")" "$home/.local/share/Steam" "$home/.local/share/7DaysToDie" "$home/.config/unity3d" "$PWD"; do
    protected=$(realpath -m -- "$protected")
    [[ "$root/" != "$protected/"* && "$protected/" != "$root/"* ]]
done
[[ "$home/" != "$root/"* && ! "$game" -ef "$original" ]]
unsafe=$(find "$game" "$pkg" \( -type l -o -type f -links +1 \) -print -quit)
[[ -z $unsafe ]]
[[ $(ls -A "$game/Mods" | LC_ALL=C sort) == $'0_TFP_Harmony\nHitchcocksBirdsDiagnostics' ]]
[[ $(find "$pkg" -mindepth 1 -printf '%f\n' | LC_ALL=C sort) == "$dll"$'\n'ModInfo.xml ]]
cmp ModInfo.xml "$pkg/ModInfo.xml"
cmp "$original/7DaysToDie.x86_64" "$game/7DaysToDie.x86_64"
cmp "$original/UnityPlayer.so" "$game/UnityPlayer.so"
diff -qr "$original/Mods/0_TFP_Harmony" "$game/Mods/0_TFP_Harmony"
managed=7DaysToDie_Data/Managed/Assembly-CSharp.dll
cmp "$original/$managed" "$game/$managed"
[[ $(sha256sum "$game/$managed" | cut -d' ' -f1) == 50f299de7f4e2d1855f8bca31a9121ba0856a7b704e8fd9e1f2a7c6c78e1054c ]]
[[ $(df --output=avail -B1 "$root" | tail -1) -gt 4294967296 ]]
case ${3:-graphic} in
    load)
        launch=(timeout -k 5 20)
        extra=(--dev /dev --unshare-ipc --unshare-pid)
        flags=(-batchmode -nographics)
        ;;
    graphic)
        [[ ${DISPLAY:-} =~ ^:[0-9]+(\.[0-9]+)?$ ]] && timeout 4 xdpyinfo >/dev/null ||
            { echo 'Local X11 session unavailable' >&2; exit 1; }
        steam=$home/.steam
        pid=$(cat "$steam/steam.pid")
        [[ $pid =~ ^[0-9]+$ && -O /proc/$pid && $(cat "/proc/$pid/comm") == steam && -p $steam/steam.pipe ]]
        auth=$(realpath -e -- "${XAUTHORITY:-$home/.Xauthority}")
        [[ -f $auth && -r $auth ]]
        display_id=${DISPLAY#:}
        [[ -S /tmp/.X11-unix/X${display_id%%.*} ]]
        launch=()
        flags=(-screen-fullscreen 0 -screen-width 1280 -screen-height 720)
        extra=(--perms 0700 --dir /run/session --setenv XDG_RUNTIME_DIR /run/session
            --dev-bind /dev /dev --ro-bind /sys /sys --ro-bind /tmp/.X11-unix /tmp/.X11-unix
            --ro-bind "$auth" /run/auth --setenv XAUTHORITY /run/auth --setenv DISPLAY "$DISPLAY"
            --ro-bind "$steam/sdk64/steamclient.so" /trial/home/.steam/sdk64/steamclient.so
            --ro-bind "$steam/steam.pid" /trial/home/.steam/steam.pid
            --ro-bind "$steam/steam.pipe" /trial/home/.steam/steam.pipe)
        ;;
    *) exit 2 ;;
esac
run=$(mktemp -d "$root/run.XXXXXXXX")
mkdir "$run"/{home,user}
[[ -z $(find "$run/home" "$run/user" -mindepth 1 -print -quit) ]]
echo "LOG=$run/client.log"
ulimit -c 0
resolver=()
if [[ $(readlink /etc/resolv.conf || :) == ../run/systemd/resolve/stub-resolv.conf ]]; then
    resolver=(--ro-bind /etc/resolv.conf /run/systemd/resolve/stub-resolv.conf)
fi
"${launch[@]}" bwrap --die-with-parent --new-session --clearenv \
    --ro-bind /usr /usr --symlink usr/lib64 /lib64 --symlink usr/lib /lib --symlink usr/bin /bin \
    --ro-bind /etc /etc --proc /proc --tmpfs /tmp --tmpfs /run \
    --bind "$run" /trial --ro-bind "$game" /game --ro-bind "$pkg" "/game/Mods/$mod" \
    --chdir /game --setenv PATH /usr/bin --setenv HOME /trial/home --setenv LANG C.UTF-8 \
    --setenv XDG_CONFIG_HOME /trial/home/.config --setenv XDG_DATA_HOME /trial/home/.local/share \
    "${resolver[@]}" --setenv HB_E1B "$enabled" --setenv HB_E1A 1 --setenv LD_LIBRARY_PATH /game "${extra[@]}" \
    ./7DaysToDie.x86_64 "${flags[@]}" -UserDataFolder=/trial/user -logfile /trial/client.log &
child=$!
trap 'kill "$child" 2>/dev/null || true' EXIT
for ((i=0; i<120; i++)); do
    if grep -Fq '[MODS] Loading done' "$run/client.log" 2>/dev/null; then
        modes=(vanilla prototype)
        python3 tools/summary.py "$run/client.log" "${modes[enabled]}"
        trap - EXIT
        wait "$child"
        exit 0
    fi
    kill -0 "$child" || break
    sleep 1
done
echo 'Startup unverified, stopping test' >&2
exit 1
