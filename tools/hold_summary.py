"""One local E1c.3 observation. Emit only a bounded, validated decision."""
import os
from pathlib import Path
import re
import sys
import time

from summary import startup

TAG = "[HB.E1c.3] "
READY = TAG + "ready durationMs=60000 distance=80"
IDENTITY = r"instance=(\d{1,12}) area=2 reset=(\d{1,12}) id=(\d{1,12}) index=(\d{1,12})"
# E1c.3 builds logged two spaces before instance=; accept both forms.
SELECTED = re.compile(r"event=selected {1,2}" + IDENTITY)
INTERRUPT = re.compile(r"event=interrupt " + IDENTITY + r" reason=([a-z-]{1,40})(?: (.*))?")
CONDITION = r"(?:frame|wall|active|step|drift)"
CLOCK_GAP = re.compile(r"cond=(" + CONDITION + r"(?:," + CONDITION + r"){0,4}) frameDelta=(-?\d{1,12})"
                       r" wallMs=(-?\d{1,12}) activeMs=(-?\d{1,12}) tickAgeMs=(-?\d{1,12})"
                       r" driftMs=(-?\d{1,12}) measuredMs=(-?\d{1,12})")
SAMPLE = re.compile(r"event=(begin|sample) " + IDENTITY +
                    r" activeMs=(\d{1,12}) wallMs=(\d{1,12}) frame=(\d{1,12})"
                    r" ticks=(\d{1,12}) present=([01]) timer=(-?\d{1,12}) pending=(\d{1,12})")
REASONS = {"pause", "player-respawn", "new-selection", "selection", "identity",
           "touch", "bird-death", "reset", "observation", "world-player",
           "player-dead-or-spectator", "pause-or-loading", "volume", "distance",
           "map", "identity-or-death", "begin-gap", "clock-gap"}


def inconclusive(reason):
    return "HOLD INCONCLUSIVE | " + reason


def interrupted(record):
    """Echo only known reasons and the validated clock-gap fields."""
    match = INTERRUPT.fullmatch(record)
    reason = match.group(5) if match else record.rsplit(" reason=", 1)[-1]
    if reason not in REASONS:
        return inconclusive("interrupted")
    detail = match and match.group(6)
    if reason == "clock-gap" and detail:
        gap = CLOCK_GAP.fullmatch(detail)
        return inconclusive("clock-gap " + gap.group(0) if gap else "clock-gap")
    return inconclusive(reason)


def events(log):
    return [line.split(TAG, 1)[1] for line in log.splitlines() if TAG in line and "event=" in line]


def evaluate(records):
    """Return None while valid evidence is still arriving."""
    identity = None
    previous = None
    first_timer = None
    for record in records:
        if record.startswith("event=interrupt "):
            return interrupted(record)
        selected = SELECTED.fullmatch(record)
        if selected:
            if identity is not None:
                return inconclusive("new-selection")
            identity = tuple(map(int, selected.groups()))
            continue
        sample = SAMPLE.fullmatch(record)
        if not sample or identity is None:
            return inconclusive("invalid-chain")
        kind, *numbers = sample.groups()
        data = tuple(map(int, numbers))
        if data[:4] != identity:
            return inconclusive("identity-change")
        active, wall, frame, ticks, present, timer, pending = data[4:]
        if previous is None:
            if kind != "begin" or active != 0 or wall != 0 or ticks != 0 or not present:
                return inconclusive("missing-begin")
            first_timer = timer
        else:
            old_active, old_wall, old_frame, old_ticks = previous
            if (kind != "sample" or not 0 < active - old_active <= 1500
                    or not 0 < wall - old_wall <= 3500 or frame <= old_frame
                    or ticks < old_ticks or not -5000 <= active - wall <= 500):
                return inconclusive("clock-gap")
        previous = active, wall, frame, ticks
        if not present or active >= 60000:
            verdict = "PASS" if present else "FAIL"
            instance, generation, entity, index = identity
            return (f"HOLD {verdict} | instance={instance} area=2 reset={generation} "
                    f"id={entity} index={index} activeMs={active} timer={first_timer}->{timer} "
                    f"pending={pending} | missing cause=unknown")
    return None


def decide(log):
    offset, _ = startup(log, "prototype")
    if offset is None or READY not in log[:offset]:
        return inconclusive("startup-or-hold-marker")
    return evaluate(events(log[offset:])) or inconclusive("incomplete")


def watch(path, pid):
    """Wait for one observation. Never launch, stop, or control the client."""
    with path.open(encoding="utf-8", errors="replace") as stream:
        initial = stream.read()
        offset, _ = startup(initial, "prototype")
        if offset is None or READY not in initial[:offset]:
            return inconclusive("startup-or-hold-marker")
        lines = initial[offset:].split("\n")
        buffer = lines.pop()
        records = events("\n".join(lines))
        started = last = time.monotonic()
        while True:
            buffer += stream.read()
            lines = buffer.split("\n")
            buffer = lines.pop()
            new = events("\n".join(lines))
            if any("[HB.E1a] skip=" in line for line in lines):
                return inconclusive("diagnostics")
            if new:
                records.extend(new)
                last = time.monotonic()
            result = evaluate(records)
            if result is not None:
                return result
            now = time.monotonic()
            if now - started > 600:
                return inconclusive("timeout")
            if records and now - last > 3:
                return inconclusive("sample-gap")
            try:
                os.kill(pid, 0)
            except OSError:
                return inconclusive("client-exited")
            time.sleep(.25)


def main(args):
    try:
        if len(args) == 1:
            result = decide(Path(args[0]).read_text(errors="replace"))
        elif len(args) == 3 and args[0] == "--watch":
            result = watch(Path(args[1]), int(args[2]))
        else:
            sys.exit("Usage: python3 tools/hold_summary.py LOG | --watch LOG PID")
    except (OSError, ValueError):
        result = inconclusive("log-unavailable")
    print(result, flush=True)
    return 0 if result.startswith("HOLD PASS ") else 1 if result.startswith("HOLD FAIL ") else 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
