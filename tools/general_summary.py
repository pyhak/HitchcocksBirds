"""Compact gate summary of the general path ([HB.E2*] lines). Usage: general_summary.py LOG
Per POI: scan counts, replacements (alloc kinds), added, died, fallbacks; global violations.
Exit 1 on any violation (humanoid, duplicate) or fallback."""
import re
import sys
from collections import defaultdict


def summarize(lines):
    poi = defaultdict(lambda: defaultdict(int))
    scans, heights, perches = {}, {}, defaultdict(set)
    violations, fallbacks, loads = [], [], []
    for line in lines:
        if "[HB.E2" not in line:
            continue
        m = re.search(r"\[HB\.E2\.3\] scan poi=(\S+) state=(\S+) candidates=(\d+) (.*) work", line)
        if m:
            scans[m[1]] = f"{m[2]} candidates={m[3]}"
            heights[m[1]] = m[4]
            continue
        m = re.search(r"replace slot=([^/]+)/(\S+) original=(\S+) alloc=(\S+) perch=(\(\S+\))", line)
        if m:
            poi[m[1]]["replace"] += 1
            poi[m[1]][m[4]] += 1
            perches[m[1]].add(m[5])
            continue
        m = re.search(r"added id=\d+ slot=([^/]+)/", line)
        if m:
            poi[m[1]]["added"] += 1
            continue
        m = re.search(r"died id=\d+ slot=([^/]+)/", line)
        if m:
            poi[m[1]]["died"] += 1
            continue
        m = re.search(r"reset poi=(\S+) ", line)
        if m:
            poi[m[1]]["reset"] += 1
            continue
        if "violation" in line:
            violations.append(line.split("violation", 1)[1].strip()[:120])
        elif "fallback" in line or "defer limit" in line:
            fallbacks.append(line.split("] ", 1)[-1].strip()[:120])
        elif "[HB.E2.6] load" in line:
            loads.append(line.split("load", 1)[1].strip())
    out = []
    for key in sorted(set(poi) | set(scans)):
        c = poi[key]
        kinds = " ".join(f"{k}={c[k]}" for k in ("New", "Crowded", "Kept") if c[k])
        out.append(f"{key}: scan={scans.get(key, '-')} [{heights.get(key, '')}] replace={c['replace']} ({kinds}) "
                   f"added={c['added']} died={c['died']} reset={c['reset']} perches={len(perches[key])}")
    for entry in loads:
        out.append("load " + entry)
    out.append(f"violations={len(violations)} fallbacks={len(fallbacks)}")
    out.extend("  ! " + v for v in (violations + fallbacks)[:8])
    return out, bool(violations or fallbacks)


if __name__ == "__main__":
    text, bad = summarize(open(sys.argv[1], errors="replace").read().splitlines())
    print("\n".join(text))
    sys.exit(1 if bad else 0)
