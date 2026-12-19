"""Read one local run. Never echo log lines, private paths or arbitrary values."""
from pathlib import Path
import re
import sys

AREAS = {("house_burnt_01", "1"), ("house_burnt_01", "2"), ("skyscraper_04", "19")}
EVENTS = "view touch stage spawn initial added state death cleared reset missing".split()
VALUES = {
    "ray": {"unknown", "open", "blocked"},
    "surface": {"candidate", "stable", "unknown", "changed"},
    "map": {"match", "missing", "mismatch"},
    "phase": {"add", "live"},
    "changed": {"unknown", "yes", "no"},
    "mode": {"activate", "update"},
    "earlier": {"unknown"},
}
for key in "inside sleeper passive sleeping accepted mapped".split():
    VALUES[key] = {"True", "False"}


def startup(log, mode=None):
    paths = re.findall(r"Overriding default user data path to (.*)", log)
    mods = re.findall(r"Loaded Mod: (\S+)", log)
    order = ["Version: V 3.5.0 (b16)", "Overriding default user data path to ",
             "Not started with EAC", "Loaded Mod: TFP_Harmony",
             "Loaded Mod: HitchcocksBirdsDiagnostics", "[Harmony] Init done",
             "[HB.E1a] ready hooks=12/12", "[MODS] Loading done"]
    offset = 0
    for marker in order:
        index = log.find(marker, offset)
        if index < 0:
            return None, "STARTUP FAILED"
        offset = index + len(marker)
    if (paths != ["/trial/user"] or mods != ["TFP_Harmony", "HitchcocksBirdsDiagnostics"]
            or "Undead-Water-III" in log or "[HB.E1a] skip=" in log
            or re.search(r"\bstarted with EAC", log.replace("Not started with EAC", ""), re.I)):
        return None, "STARTUP FAILED"
    result = ["STARTUP OK | b16 | data OK | EAC off | TFP_Harmony + HitchcocksBirdsDiagnostics | 12/12"]
    if mode is not None:
        modes = re.findall(r"\[HB.E1b\] (vanilla|prototype|disabled)\s*$", log[:offset], re.M)
        if modes != [mode] or mode not in ("vanilla", "prototype"):
            return None, "STARTUP FAILED"
        result[0] += " | " + mode
    return offset, result[0]


def summary(log, mode=None):
    offset, status = startup(log, mode)
    if offset is None:
        return [status]
    result = [status]
    first = set()
    seen = {}
    count = 0
    for line in log[offset:].splitlines():
        if "[HB.E1a] frame=" not in line:
            continue
        d = dict(re.findall(r"(\w+)=([^\s]+)", line.split("[HB.E1a] ", 1)[1]))
        area = d.get("poi"), d.get("area")
        event = d.get("event")
        if area not in AREAS or event not in EVENTS:
            continue
        side = "client" if event == "view" else "server"
        if d.get("side") != side or not all(re.fullmatch(r"-?\d+", d.get(k, ""))
                                           for k in ("ms", "frame", "instance")):
            continue
        count += 1
        key = (*area, d["instance"])
        seen.setdefault(key, set()).add(event)
        fields = [d["ms"] + "ms", "f" + d["frame"], side, *key, event]
        for k in "dXZ gs probe classId index id mapIndex target flightTarget".split():
            if re.fullmatch(r"-?\d+(?:\.\d+)?", d.get(k, "")):
                fields.append(k + "=" + d[k])
        if d.get("class") == "animalZombieVulture":
            fields.append("class=animalZombieVulture")
        for field in ("pos", "requested"):
            if re.fullmatch(r"-?\d+\.\d{2}(?:,-?\d+\.\d{2}){2}", d.get(field, "")):
                fields.append(field + "=" + d[field])
        if re.fullmatch(r"(?:\d+,)+", d.get("pending", "")):
            fields.append("pending=" + d["pending"])
        if event == "view" and d.get("surface") != "stable":
            d["ray"] = "unknown"
        for k, allowed in VALUES.items():
            if d.get(k) in allowed:
                fields.append(k + "=" + d[k])
        if (event == "view" and d.get("ray") == "open"
                and re.fullmatch(r"[1-9]\d*", d.get("probe", ""))):
            point = (*key, d["probe"])
            if point not in first:
                fields.append("FIRST_OPEN")
                first.add(point)
        result.append(" ".join(fields))
    result.append("GAMEPLAY OBSERVATIONS (coverage only)" if count else "GAMEPLAY NOT TESTED")
    if count:
        for area in sorted(AREAS):
            if not any(k[:2] == area for k in seen):
                result.append(" ".join(area) + " NOT TESTED")
        for key, events in seen.items():
            expected = EVENTS[1:9] if key[1] == "1" else EVENTS[:9]
            result.append(" ".join(key) + " unseen=" + ",".join(e for e in expected if e not in events))
    return result


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        sys.exit("Usage: python3 tools/summary.py LOG [vanilla|prototype]")
    try:
        lines = summary(Path(sys.argv[1]).read_text(errors="replace"), *sys.argv[2:])
    except OSError:
        sys.exit("Log unavailable")
    print(*lines, sep="\n")
    sys.exit(int(lines[0] == "STARTUP FAILED"))
