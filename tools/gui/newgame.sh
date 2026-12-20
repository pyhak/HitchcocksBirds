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
for i in $(seq 60); do ydotool mousemove -w -- 0 -5 >/dev/null 2>&1; done; sleep .5   # scroll EULA
c 375 513; sleep 2; c 478 451; sleep 2; c 505 454; sleep 1.5                         # accept, news
c 88 270; sleep 1.5; c 496 19; sleep 1.5; c 437 163; sleep .6                         # Play, New, world list
for i in 1 2 3 4; do c 437 215; done; c 408 60; sleep .6                              # Pregen06k01, Offline
c 583 511; L=$(hb_log)
for i in $(seq 40); do grep -q 'createWorld() done' "$L" && break; sleep 3; done; sleep 8
hb_window; c 480 222; sleep 10                                                        # Spawn
echo "$L"
