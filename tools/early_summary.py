"""Summarize one local E1c.1 log without emitting raw records."""
from collections import defaultdict
from dataclasses import dataclass, field
from pathlib import Path
import re
import sys

from summary import startup


def number(value):
    return int(value) if re.fullmatch(r"-?\d{1,12}", value or "") else None


def fields(line):
    return dict(re.findall(r"\b(\w+)=([^\s]+)", line))


@dataclass
class Attempt:
    order: list = field(default_factory=lambda: ["request"])
    scope: tuple = None
    index: int = None
    original: int = None
    entity: int = None
    gs: int = None
    added: int = None
    added_line: int = None
    flags: tuple = None
    death: int = None
    mapped: str = "unknown"
    missing: int = None
    live_sample: tuple = None
    missing_sample: tuple = None


def short_summary(log):
    offset, status = startup(log, "prototype")
    if offset is None or "[HB.E1c.1] ready" not in log[:offset]:
        return ["STARTUP FAILED"]
    attempts = []
    candidate = None
    epochs = defaultdict(int)
    touches = {}
    cleared = {}
    for ordinal, line in enumerate(log[offset:].splitlines()):
        # Parse only recognized tags. No unvalidated string from a record is returned.
        match = re.search(r"\[HB\.(E1c\.1|E1b\.1|E1b|E1a)\] (.*)", line)
        if not match:
            continue
        tag, body = match.groups()
        d = fields(body)
        if tag == "E1c.1" and d.get("area") == "2":
            if body.startswith("request "):
                candidate = Attempt()
                attempts.append(candidate)
            elif (body.startswith("accepted ") and candidate and candidate.order == [
                    "request", "stage", "replace", "spawn"] and d.get("count") == "1"
                    and d.get("pending") == "1" and number(d.get("gs")) == candidate.gs):
                candidate.order.append("accepted")
            elif body.startswith("empty selection "):
                candidate = None
            continue
        if tag == "E1b" and body.startswith("early replace "):
            if candidate and candidate.order == ["request", "stage"]:
                index, original = number(d.get("index")), number(d.get("original"))
                if index is not None and index >= 0 and original is not None:
                    candidate.index, candidate.original = index, original
                    candidate.order.append("replace")
            continue
        if tag == "E1b.1" and d.get("event") == "sample":
            # Samples have no instance ID. Require a unique current generation
            # and an exact ID/index match in the vanilla map before using them.
            sample = re.fullmatch(r"(\d{1,12})/(\d{1,12})/[^/,\s]+/"
                                  r"(missing|animalZombieVulture:(?:True|False):(?:True|False):(?:True|False)),",
                                  d.get("map", ""))
            if not sample:
                continue
            entity, index, state = sample.groups()
            owners = [a for a in attempts if a.scope is not None and
                      a.scope[1] == epochs[a.scope[0]] and a.entity == int(entity)
                      and a.index == int(index) and a.added is not None and a.death is None]
            values = tuple(number(d.get(k)) for k in ("ms", "despawn", "pending", "touch"))
            if len(owners) == 1 and None not in values:
                a = owners[0]
                if state == "missing":
                    if a.missing_sample is None:
                        a.missing_sample = values
                else:
                    a.live_sample = values
            continue
        if tag != "E1a" or d.get("side") != "server" or (
                d.get("poi"), d.get("area")) != ("house_burnt_01", "2"):
            continue
        instance, ms = number(d.get("instance")), number(d.get("ms"))
        if instance is None or ms is None or number(d.get("frame")) is None:
            continue
        scope = instance, epochs[instance]
        event = d.get("event")
        if event == "reset":
            epochs[instance] += 1
            if candidate and candidate.scope == scope:
                candidate = None
            continue
        if event == "touch" and d.get("mode") in ("update", "activate"):
            touches.setdefault((scope, d["mode"]), (ms, ordinal))
        elif event == "cleared":
            cleared.setdefault(scope, ms)
        elif event == "stage" and candidate and candidate.order == ["request"]:
            gs = number(d.get("gs"))
            if gs is not None and d.get("count") == "0":
                candidate.scope, candidate.gs = scope, gs
                candidate.order.append("stage")
        elif event == "spawn" and candidate and candidate.order == ["request", "stage", "replace"]:
            pending = re.fullmatch(r"(\d{1,12}),", d.get("pending", ""))
            if (candidate.scope == scope and pending and d.get("accepted") == "True"
                    and number(d.get("index")) == candidate.index
                    and number(d.get("classId")) == candidate.original):
                candidate.entity = int(pending[1])
                candidate.order.append("spawn")
        else:
            owners = [a for a in attempts if a.scope == scope and a.entity is not None
                      and a.entity == number(d.get("id")) and a.index == number(d.get("index"))]
            if len(owners) != 1 or d.get("class") != "animalZombieVulture":
                continue
            a = owners[0]
            if (event == "added" and d.get("map") == "match" and number(d.get("mapIndex")) == a.index
                    and a.added is None):
                a.added = ms
                a.added_line = ordinal
                a.order.append("added")
                a.flags = tuple(d.get(k) if d.get(k) in ("True", "False") else "?"
                                for k in ("sleeper", "passive", "sleeping"))
            elif event == "missing" and a.added is not None and a.missing is None:
                a.missing = ms
            elif event == "death" and a.added is not None and a.death is None:
                a.death = ms
                if d.get("mapped") in ("True", "False"):
                    a.mapped = d["mapped"]
    result = [status + " | early ready"]
    # Two lines per attempt, with a hard maximum of three recent attempts.
    for a in attempts[-3:]:
        def value(v):
            return "unknown" if v is None else str(v)

        def touch(mode):
            observation = touches.get((a.scope, mode))
            if observation is None:
                return "unseen"
            stamp, order = observation
            relation = "" if a.added_line is None else (" before-add" if order < a.added_line else " after-add")
            return time(stamp) + relation

        def time(v):
            return "unknown" if v is None else f"{v}ms"

        key = "instance=" + value(a.scope[0] if a.scope else None)
        key += " reset=" + value(a.scope[1] if a.scope else None)
        key += " id=" + value(a.entity) + " index=" + value(a.index)
        flags = "/".join(a.flags) if a.flags else "unknown"
        result.append(f"{key} | {'>'.join(a.order)} gs={value(a.gs)} "
                      f"add={time(a.added)} sleeper/passive/sleeping={flags} "
                      f"update={touch('update')} activate={touch('activate')}")
        def sample_text(sample):
            if sample is None:
                return "unknown"
            ms, timer, pending, touched = sample
            # Do not output the player ID.
            return f"{ms}ms timer={timer} pending={pending} touch={'none' if touched == -1 else 'set'}"

        area_clear = cleared.get(a.scope)
        if a.added is None or area_clear is None or area_clear < a.added:
            clear_text = "unknown"
        elif sum(other.scope == a.scope and other.added is not None for other in attempts) != 1:
            clear_text = "ambiguous"
        else:
            clear_text = time(area_clear)
        result.append(f"id={value(a.entity)} | missing={time(a.missing)} death={time(a.death)} "
                      f"mapped={a.mapped} area-cleared={clear_text} "
                      f"last-live=[{sample_text(a.live_sample)}] first-missing=[{sample_text(a.missing_sample)}]")
    if not attempts:
        result.append("GAMEPLAY NOT TESTED (no early request observed)")
    result.append(f"attempts={len(attempts)} omitted={max(0, len(attempts)-3)} | "
                  "visibility, living player presence, missing cause, quest=unknown")
    return result


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Usage: python3 tools/early_summary.py LOG")
    try:
        lines = short_summary(Path(sys.argv[1]).read_text(errors="replace"))
    except OSError:
        sys.exit("Log unavailable")
    print(*lines, sep="\n")
    sys.exit(int(lines[0] == "STARTUP FAILED"))
