#!/usr/bin/env bash
# Headless client load only. No server, original HOME, Steam session or display.
set -euo pipefail
root=$(realpath -e -- "${1:?Pass fresh stage path}")
[[ "$root" == */hb-e1a.???????? && -d "$root/user" && -d "$root/home" ]]
[[ ! -e "$root/client.log" && -z "$(find "$root/home" "$root/user" -mindepth 1 -print -quit)" ]]
[[ "$(ls -A "$root/game/Mods" | LC_ALL=C sort)" == $'0_TFP_Harmony\nHitchcocksBirdsDiagnostics' ]]
[[ -z "$(find "$root" \( -type l -o -type f -links +1 \) -print -quit)" ]]
ulimit -c 0
exec timeout -k 5 20 bwrap --die-with-parent --new-session --unshare-pid --unshare-ipc \
    --ro-bind /usr /usr --symlink usr/lib64 /lib64 --symlink usr/lib /lib --symlink usr/bin /bin \
    --ro-bind /etc /etc --dev /dev --proc /proc --tmpfs /tmp --tmpfs /run \
    --bind "$root" /test --ro-bind "$root/game" /test/game --chdir /test/game \
    --clearenv --setenv PATH /usr/bin --setenv HOME /test/home --setenv LANG C.UTF-8 \
    --setenv XDG_CONFIG_HOME /test/home/.config --setenv XDG_DATA_HOME /test/home/.local/share \
    --setenv HB_E1A "${HB_E1A:-1}" --setenv LD_LIBRARY_PATH /test/game \
    ./7DaysToDie.x86_64 -batchmode -nographics -UserDataFolder=/test/user -logfile /test/client.log
