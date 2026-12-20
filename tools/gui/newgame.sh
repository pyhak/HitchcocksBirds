#!/usr/bin/env bash
# Start a fresh isolated trial and enter Pregen06k01 Offline as a new game.
# Usage: bash tools/gui/newgame.sh [trial.sh options, e.g. --quest --flock]
# Clicks EULA/news/menu; prints the client log path. Stop with: pkill -f '^\./7DaysToDie.x86_64'
set -euo pipefail
cd -P "$(dirname "$0")/../.."
. tools/gui/lib.sh
set +e   # GUI clicks are best effort (a locked in-game cursor makes move fail); callers check the log
bash tools/trial.sh prototype "$@" > "$HB_OUT/trial.out" 2>&1 &
for i in $(seq 40); do grep -q STARTUP "$HB_OUT/trial.out" && break; sleep 3; done
sleep 15; hb_window
ydotool mousemove -- -4000 -4000 >/dev/null; sleep .3; ydotool mousemove -- 150 150 >/dev/null; sleep .3; move 480 250
# Start screens come in varying order (news, Discord, EULA): handle each twice. All click points are
# empty space on the main menu, so a screen that is not shown costs nothing; the EULA drag runs only when the
# EULA is detected (red scrollbar thumb at 803,35 and the grey bottom bar at 700,500 in a 960x540 shot).
eula_shown(){ local f; f=$(shot eula-check); magick "$f" -format '%[fx:(p{803,35}.r>0.5 && p{803,35}.g<0.2 && abs(p{700,500}.r-0.125)<0.03)?1:0]' info: 2>/dev/null | grep -q 1; }
for round in 1 2; do
    c 478 451; sleep 2                                                                # news: click to continue
    c 505 454; sleep 1.5                                                              # Discord: Not Now
    if eula_shown; then                                                               # EULA: drag scrollbar, accept
        move 803 35 && { ydotool click 0x40 >/dev/null; for i in $(seq 20); do ydotool mousemove -- 0 30 >/dev/null; sleep .05; done
            ydotool click 0x80 >/dev/null; }; sleep .5
        c 375 513; sleep 2
    fi
done
c 88 270; sleep 1.5; c 496 19; sleep 1.5; c 437 163; sleep .6                         # Play, New, world list
for i in 1 2 3 4; do c 437 215; done; c 408 60; sleep .6                              # Pregen06k01, Offline
c 583 511; L=$(hb_log)
for i in $(seq 40); do grep -q 'createWorld() done' "$L" && break; sleep 3; done; sleep 8
hb_window; c 480 222; sleep 10                                                        # Spawn
echo "$L"
