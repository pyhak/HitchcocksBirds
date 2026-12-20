#!/usr/bin/env bash
# Alpha perf run: fresh trial world, same path into the town tile (rwg_tile_countrytown_t near 450,-750),
# 30 s warm-up, then 4 x 30 s [HB.PERF] windows. Usage: bash tools/gui/perf.sh LABEL [trial options...]
# PERF_SE=N (env): N vanilla zombies (PERF_SE_CLASS, default zombieJoe) via `se` for an equal-load comparison.
# Prints LABEL plus the 4 windows. Needs ydotoold (see README.md here). Stops only the client it started.
main(){   # whole body parsed before running: editing this file during a run is safe
cd -P "$(dirname "$SCRIPT")/../.." || exit 1
label=$1; shift
L=$(bash tools/gui/newgame.sh --perf "$@" | tail -1)
. tools/gui/lib.sh
retry(){ local i; for i in $(seq 12); do hb_window; con "$@" && return 0; sleep 10; done; echo "perf: console failed: $*" >&2; return 1; }
retry "buff god" || exit 1
for x in 250 300 350 400 450; do retry "tp $x 70 -750 n" || exit 1; sleep 20; done
# Equal-load baseline: PERF_SE=N spawns N zombies next to the player (vanilla `se`, index from the log).
if [[ -n ${PERF_SE:-} ]]; then
    cls=${PERF_SE_CLASS:-zombieJoe}   # vultures have no userSpawnType: `se` cannot spawn them
    idx=$(grep -ao "se index.*$cls=[0-9]*" "$L" | tail -1 | sed "s/.*$cls=//")
    [[ -n $idx ]] && retry "se 0 $idx $PERF_SE"
fi
sleep 30
n=$(grep -ac '\[HB.PERF\] n=' "$L")
for i in $(seq 120); do (( $(grep -ac '\[HB.PERF\] n=' "$L") >= n + 4 )) && break; sleep 2; done
echo "== $label"
grep -a '\[HB.PERF\] n=' "$L" | tail -4 | sed 's/.*\[HB.PERF\] //'
p=$(pgrep -f '^\./7DaysToDie.x86_64')
if [[ -n $p ]]; then kill $p; sleep 10; kill -9 $p 2>/dev/null; fi
}
SCRIPT=$0; main "$@"; exit 0
