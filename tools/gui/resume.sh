#!/usr/bin/env bash
# Continue an existing isolated trial run (same profile/save). Usage: bash tools/gui/resume.sh RUN [trial options]
# Prints the client log path.
set -euo pipefail
cd -P "$(dirname "$0")/../.."
. tools/gui/lib.sh
run=$1; shift
bash tools/trial.sh prototype "$@" --resume "$run" > "$HB_OUT/trial.out" 2>&1 &
for i in $(seq 40); do grep -q STARTUP "$HB_OUT/trial.out" && break; sleep 3; done
sleep 15; hb_window
ydotool mousemove -- -4000 -4000 >/dev/null; sleep .3; ydotool mousemove -- 150 150 >/dev/null; sleep .3; move 480 250
c 478 451; sleep 2                                                                    # news
c 88 270; sleep 1.5; c 591 19; sleep 1.5; c 583 511                                   # Play, Continue, Start
L="$run/client.log"
for i in $(seq 40); do grep -q 'createWorld() done' "$L" && break; sleep 3; done; sleep 8
hb_window; c 480 222; sleep 10                                                        # Spawn
echo "$L"
