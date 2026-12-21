#!/usr/bin/env bash
# Reuse the read-only staged game. Create a fresh profile unless --resume is explicit.
set -euo pipefail
umask 077
cd -P "$(dirname "$0")/.."
. tools/package_files.sh
case ${1:-vanilla} in
    vanilla) enabled=0; if (( $# )); then shift; fi ;;
    prototype) enabled=1; shift ;;
    */*|hb-e1a.????????) enabled=0 ;;
    *) echo "Use vanilla or prototype" >&2; exit 2 ;;
esac
resume=
quest=0
early=0
hold=0
flock=0
general=0
arrival=0
entry=0
sources=0
flocks=0
scouts=0
bloodmoon=0
production=0
hbconfig=
perf=0
uninstalled=0
zip=
force=
cfgfile=
while (( $# )); do
    case $1 in
        --resume) resume=${2:?Pass existing run path}; shift 2 ;;
        --quest) quest=1; shift ;;
        --early) early=1; shift ;;
        --hold-test) hold=1; shift ;;
        --flock) flock=1; shift ;;
        --general) general=1; shift ;;
        --arrival) arrival=1; shift ;;
        --entry) entry=1; shift ;;
        --sources) sources=1; shift ;;
        --flocks) flocks=1; shift ;;
        --scouts) scouts=1; shift ;;
        --bloodmoon) bloodmoon=1; shift ;;
        --production) production=1; shift ;;
        --perf) perf=1; shift ;;
        --kada-trial) kadatrial=1; shift ;;   # slingshot: RUN/kada.txt steers aim and idle pose (src/Kada/KadaTrial.cs)
        --loot-force) lootforce=1; shift ;;   # E5.5 trial only: a converted bird with a bag profile always rolls a bag
        --cfg) cfgfile=$(realpath -e -- "${2:?Pass a cfg file, e.g. profiles/all-birds-test.cfg}"); shift 2 ;;
        --force-spawn) force=${2:?air or defer}; shift 2 ;;
        --uninstalled) uninstalled=1; shift ;;
        --zip) zip=$(realpath -e -- "${2:?Pass the alpha ZIP}"); shift 2 ;;
        --config) hbconfig=${2:?Pass key=value;...}; shift 2 ;;
        *) break ;;
    esac
done
if (( early && (!enabled || quest) )); then echo "Use prototype --early without --quest" >&2; exit 2; fi
if (( general && (!enabled || early || flock || hold) )); then echo "Use prototype --general without --early/--flock/--hold-test" >&2; exit 2; fi
if (( production && (!enabled || general || early || flock || hold) )); then echo "Use prototype --production without module flags (--quest allowed)" >&2; exit 2; fi
if (( flock && (!enabled || hold) )); then echo "Use prototype --flock without --hold-test" >&2; exit 2; fi
if (( hold )) && { (( !enabled || !early || quest )) || [[ -n $resume || ${3:-graphic} != graphic ]]; }; then
    echo "Use prototype --early --hold-test with a fresh graphical profile" >&2
    exit 2
fi
if (( $# == 0 )); then
    common="$HOME/.local/share/Steam/steamapps/common"
    export GAME_DIR=${GAME_DIR:-"$common/7 Days To Die"}
    export MCS_EXE=${MCS_EXE:-"$common/Proton - Experimental/files/share/wine/mono/wine-mono-11.3.0/lib/mono/4.5/mcs.exe"}
    roots=("${TEST_PARENT:-$HOME/dev}"/hb-e1a.????????)
    [[ ${#roots[@]} == 1 && -d ${roots[0]} ]] ||
        { echo 'Expected one existing stage. See docs/E1a.md.' >&2; exit 1; }
    if [[ -n $zip ]]; then
        # Load exactly this ZIP: unpack its single top folder HitchcocksBirds/ into a fresh build/package.*
        mkdir -p build
        package=$(mktemp -d "$PWD/build/package.XXXXXXXX")
        unpack=$(mktemp -d "$PWD/build/unzip.XXXXXXXX")
        python3 -B -c 'import sys,zipfile; z=zipfile.ZipFile(sys.argv[1]); n=z.namelist(); assert n and all(x.startswith("HitchcocksBirds/") and ".." not in x for x in n), n; z.extractall(sys.argv[2])' "$zip" "$unpack"
        cp -r "$unpack/HitchcocksBirds/." "$package/"; rm -rf "$unpack"
        echo "ZIP $(sha256sum "$zip" | cut -d' ' -f1) $(basename "$zip")"
    else
        package=$(bash tools/build.sh)
    fi
    # Alpha profile test: the package's HitchcocksBirds.cfg becomes this file (as the owner would copy it).
    if [[ -n $cfgfile ]]; then install -m644 "$cfgfile" "$package/HitchcocksBirds.cfg"; echo "CFG $(basename "$cfgfile")"; fi
    set -- "${roots[0]}" "$package"
fi
root=$(realpath -e -- "${1:?Pass stage root}")
pkg=$(realpath -e -- "${2:?Pass build package}")
original=$(realpath -e -- "${GAME_DIR:?Set GAME_DIR}")
home=$(realpath -e -- "${HOME:?}")
game=$root/game
mod=HitchcocksBirds
dll=HitchcocksBirds.dll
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
[[ $(ls -A "$game/Mods" | LC_ALL=C sort) == $'0_TFP_Harmony\nHitchcocksBirds' ]]
[[ $(find "$pkg" -mindepth 1 -printf '%P\n' | LC_ALL=C sort) == "$(package_files)" ]]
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
        res=${TRIAL_RES:-1280x720}; [[ $res =~ ^[0-9]{3,4}x[0-9]{3,4}$ ]]   # window size, e.g. TRIAL_RES=1024x768
        flags=(-screen-fullscreen 0 -screen-width "${res%x*}" -screen-height "${res#*x}")
        extra=(--perms 0700 --dir /run/session --setenv XDG_RUNTIME_DIR /run/session
            --dev-bind /dev /dev --ro-bind /sys /sys --ro-bind /tmp/.X11-unix /tmp/.X11-unix
            --ro-bind "$auth" /run/auth --setenv XAUTHORITY /run/auth --setenv DISPLAY "$DISPLAY"
            --ro-bind "$steam/sdk64/steamclient.so" /trial/home/.steam/sdk64/steamclient.so
            --ro-bind "$steam/steam.pid" /trial/home/.steam/steam.pid
            --ro-bind "$steam/steam.pipe" /trial/home/.steam/steam.pipe)
        ;;
    *) exit 2 ;;
esac
exec 9>"$root/trial.lock"
flock -n 9 || { echo 'A trial is already running' >&2; exit 1; }
modes=(vanilla prototype)
mode=${modes[enabled]}
if [[ -n $resume ]]; then
    run=$(realpath -e -- "$resume")
    [[ $run == "$root"/run.???????? && -O $run && $(stat -c %a "$run") == 700 ]]
    [[ -d $run/home && -d $run/user/Saves/Pregen06k01 && -f $run/client.log ]]
    [[ -z $(find "$run" \( -type l -o -type f -links +1 \) -print -quit) ]]
    if (( uninstalled )); then
        :   # R6: a save of any mode continues without the mod (clean-removal test)
    elif [[ -f $run/mode ]]; then
        [[ $(cat "$run/mode") == "$mode" ]]
    else
        # Import an E1a/E1b test run only if the previous startup log proves its mode.
        if [[ $mode == vanilla ]] && ! grep -Fq '[HB.E1b]' "$run/client.log"; then
            python3 tools/summary.py "$run/client.log" >/dev/null
        else
            python3 tools/summary.py "$run/client.log" "$mode" >/dev/null
        fi
    fi
    mv -- "$run/client.log" "$(mktemp "$run/previous.XXXXXXXX.log")"
else
    run=$(mktemp -d "$root/run.XXXXXXXX")
    mkdir "$run"/{home,user}
fi
if (( uninstalled )); then
    [[ -n $resume ]] || { echo "--uninstalled needs --resume RUN" >&2; exit 2; }
else
    printf '%s\n' "$mode" >"$run/mode"
fi
modmount=(--ro-bind "$pkg" "/game/Mods/$mod")
# R6 removal: Mods holds only 0_TFP_Harmony, as after deleting the mod folder.
if (( uninstalled )); then modmount=(--tmpfs /game/Mods --ro-bind "$game/Mods/0_TFP_Harmony" /game/Mods/0_TFP_Harmony); fi
echo "LOG=$run/client.log"
ulimit -c 0
# E5.4 --production: no module variables, the shipped HitchcocksBirds.cfg decides (normal start).
modules=(--setenv HB_GENERAL "$general" --setenv HB_ARRIVAL "$arrival" --setenv HB_ENTRY "$entry" --setenv HB_SOURCES "$sources"
    --setenv HB_FLOCKS "$flocks" --setenv HB_SCOUTS "$scouts" --setenv HB_BLOODMOON "$bloodmoon")
if (( production )); then modules=(); fi
if [[ -n $hbconfig ]]; then modules+=(--setenv HB_CONFIG "$hbconfig"); fi
if (( ${kadatrial:-0} )); then modules+=(--setenv HB_KADA_TRIAL /trial/kada.txt); fi
if (( perf )); then modules+=(--setenv HB_PERF 1); fi
if (( ${lootforce:-0} )); then modules+=(--setenv HB_LOOT_FORCE 1); fi
if [[ -n $force ]]; then modules+=(--setenv HB_FORCE_SPAWN "$force"); fi
resolver=()
if [[ $(readlink /etc/resolv.conf || :) == ../run/systemd/resolve/stub-resolv.conf ]]; then
    resolver=(--ro-bind /etc/resolv.conf /run/systemd/resolve/stub-resolv.conf)
fi
"${launch[@]}" bwrap --die-with-parent --new-session --clearenv \
    --ro-bind /usr /usr --symlink usr/lib64 /lib64 --symlink usr/lib /lib --symlink usr/bin /bin \
    --ro-bind /etc /etc --proc /proc --tmpfs /tmp --tmpfs /run \
    --bind "$run" /trial --ro-bind "$game" /game "${modmount[@]}" \
    --chdir /game --setenv PATH /usr/bin --setenv HOME /trial/home --setenv LANG C.UTF-8 \
    --setenv XDG_CONFIG_HOME /trial/home/.config --setenv XDG_DATA_HOME /trial/home/.local/share \
    "${resolver[@]}" --setenv HB_HOLD_TEST "$hold" --setenv HB_E1D "$flock" "${modules[@]}" --setenv HB_E1C "$early" --setenv HB_E1B_QUEST "$quest" --setenv HB_E1B "$(( enabled && !general && !production ))" --setenv HB_E1A 1 --setenv LD_LIBRARY_PATH /game "${extra[@]}" \
    ./7DaysToDie.x86_64 "${flags[@]}" -UserDataFolder=/trial/user -logfile /trial/client.log &
child=$!
trap 'kill "$child" 2>/dev/null || true; if (( hold )); then echo "HOLD INCONCLUSIVE | startup-interrupted"; fi' EXIT
for ((i=0; i<120; i++)); do
    if (( uninstalled )) && grep -Fq '[MODS] Loading done' "$run/client.log" 2>/dev/null; then
        if grep -Fq '[HB' "$run/client.log"; then echo "UNINSTALLED FAIL | mod still loaded" >&2; exit 1; fi
        echo "STARTUP OK | uninstalled"
        wait "$child" || true; trap - EXIT; exit 0
    fi
    if grep -Fq '[MODS] Loading done' "$run/client.log" 2>/dev/null; then
        modes=(vanilla prototype)
        python3 tools/summary.py "$run/client.log" "${modes[enabled && !general && !production]}"
        if (( general || production )); then grep -Fq '[HB.E2.5] ready' "$run/client.log"; fi
        grep -Fq '[HB.E1b.1] recovery ready' "$run/client.log"
        if (( quest )); then grep -Fq '[HB.E1b.1] quest selection ready' "$run/client.log"; fi
        if (( early )); then grep -Fq '[HB.E1c.1] ready' "$run/client.log"; fi
        if (( hold )); then
            grep -Fq '[HB.E1c.3] ready durationMs=60000 distance=80' "$run/client.log"
            outcome=0
            python3 -B tools/hold_summary.py --watch "$run/client.log" "$child" || outcome=$?
            trap - EXIT
            wait "$child" || true
            exit "$outcome"
        fi
        trap - EXIT
        wait "$child"
        exit 0
    fi
    kill -0 "$child" || break
    sleep 1
done
echo 'Startup unverified, stopping test' >&2
exit 1
