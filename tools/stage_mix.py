"""stage_mix.py CONFIG_DIR [SPAWNER] [STAGES...] : bird tier mix of a vanilla gamestage spawner (E7.1).

Reads the installed gamestages.xml + entitygroups.xml in place (nothing copied) and prints, for each sample
gamestage, the expected share of each bird tier after the mod's mapping (variant suffix -> tier, E5.2):
the nearest <gamestage stage> <= sample, each <spawn group num> weighted by num, group entries by p.
"""
import sys
import xml.etree.ElementTree as ET

TIERS = ["Base", "Feral", "Radiated", "Charged", "Infernal"]
RANGED = {"Radiated", "Charged", "Infernal"}   # tiers mapped to the ranged (vomit) vulture line


def tier(name):
    for t in reversed(TIERS[1:]):
        if name.endswith(t):
            return t
    return "Base"


def groups(path):
    out = {}
    for g in ET.parse(path).getroot().iter("entitygroup"):
        rows = []
        for e in g.findall("e"):
            p = float(e.get("p", "1"))
            if e.get("n") and e.get("n") != "none" and p > 0:
                rows.append((e.get("n"), p))
        if not rows and (g.text or "").strip():   # legacy "name, p" text format
            for part in (g.text or "").replace("\n", ",").split(","):
                bits = part.strip().split()
                if bits and bits[0] != "none":
                    rows.append((bits[0], float(bits[1]) if len(bits) > 1 else 1.0))
        out[g.get("name")] = rows
    return out


def stages(path, spawner):
    for s in ET.parse(path).getroot().iter("spawner"):
        if s.get("name") == spawner:
            res = []
            for gs in s.findall("gamestage"):
                res.append((int(gs.get("stage")), [(sp.get("group"), int(sp.get("num", "1"))) for sp in gs.findall("spawn")]))
            return sorted(res)
    raise SystemExit("no spawner " + spawner)


def mix(stage_list, group_rows, sample):
    chosen = None
    for st, spawns in stage_list:
        if st <= sample:
            chosen = spawns
    if chosen is None:
        chosen = stage_list[0][1]
    share = dict((t, 0.0) for t in TIERS)
    total = 0.0
    for group, num in chosen:
        rows = group_rows.get(group, [])
        weight = sum(p for _, p in rows)
        for name, p in rows:
            share[tier(name)] += num * p / weight
        total += num if rows else 0
    return dict((t, (v / total if total else 0.0)) for t, v in share.items()), total


if __name__ == "__main__":
    cfg = sys.argv[1]
    spawner = sys.argv[2] if len(sys.argv) > 2 else "BloodMoonHorde"
    samples = [int(x) for x in sys.argv[3:]] or [1, 25, 50, 100, 150, 200, 300]
    st, gr = stages(cfg + "/gamestages.xml", spawner), groups(cfg + "/entitygroups.xml")
    for s in samples:
        m, n = mix(st, gr, s)
        ranged = sum(m[t] for t in RANGED)
        print("GS%-4d n=%-4d " % (s, n) + " ".join("%s=%.0f%%" % (t, 100 * m[t]) for t in TIERS) + " ranged=%.0f%%" % (100 * ranged))
