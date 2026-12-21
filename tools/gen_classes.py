"""gen_classes.py ENTITYCLASSES_XML OUT_XML [ITEMS_XML OUT_ITEMS_XML] : bird tier archetypes (E5.2, E7.2).

Reads the installed vanilla entityclasses.xml (never copied) and writes a mod XML patch that appends
hbVultureFeral (extends animalZombieVulture) and hbVultureCharged/hbVultureInfernal (extend
animalZombieVultureRadiated). HealthMax and ExperienceGain are the vanilla bird values scaled by the median
ratio of vanilla zombie tiers (Feral/base; Charged/Radiated, Infernal/Radiated), so no hand-picked numbers.
"""
import statistics, sys
import xml.etree.ElementTree as ET

SUFFIXES = ["Feral", "Radiated", "Charged", "Infernal"]


def load(path):
    root = ET.parse(path).getroot()
    classes = {c.get("name"): c for c in root.iter("entity_class")}
    consts = {}
    for p in root.iter("property"):
        if p.get("name") and p.get("value") is not None:
            consts.setdefault(p.get("name"), p.get("value"))
    return classes, consts


def number(value, consts):
    seen = 0
    while value and value.startswith("^") and seen < 10:
        value, seen = consts.get(value[1:]), seen + 1
    try:
        return float(value)
    except (TypeError, ValueError):
        return None


def prop(classes, consts, name, key, depth=0):
    c = classes.get(name)
    if c is None or depth > 20:
        return None
    if key == "HealthMax":
        for pe in c.iter("passive_effect"):
            if pe.get("name") == "HealthMax" and pe.get("operation") == "base_set":
                return number(pe.get("value"), consts)
    else:
        for p in c.findall("property"):
            if p.get("name") == key:
                return number(p.get("value"), consts)
    return prop(classes, consts, c.get("extends"), key, depth + 1)


def ratios(classes, consts):
    result = {}
    for s in SUFFIXES:
        health, xp = [], []
        for n in classes:
            if n.startswith("zombie") and n.endswith(s) and n[: -len(s)] in classes:
                b = n[: -len(s)]
                h0, h1 = prop(classes, consts, b, "HealthMax"), prop(classes, consts, n, "HealthMax")
                x0, x1 = prop(classes, consts, b, "ExperienceGain"), prop(classes, consts, n, "ExperienceGain")
                if h0 and h1:
                    health.append(h1 / h0)
                if x0 and x1:
                    xp.append(x1 / x0)
        if not health or not xp:
            raise SystemExit("no vanilla data for tier " + s)
        result[s] = (statistics.median(health), statistics.median(xp))
    return result


def archetypes(classes, consts):
    r = ratios(classes, consts)
    base, rad = "animalZombieVulture", "animalZombieVultureRadiated"
    for n in (base, rad):
        if n not in classes:
            raise SystemExit("missing vanilla class " + n)
    bh, bx = prop(classes, consts, base, "HealthMax"), prop(classes, consts, base, "ExperienceGain")
    rh, rx = prop(classes, consts, rad, "HealthMax"), prop(classes, consts, rad, "ExperienceGain")
    out = [("hbVultureFeral", base, bh * r["Feral"][0], bx * r["Feral"][1])]
    for s in ("Charged", "Infernal"):
        out.append(("hbVulture" + s, rad, rh * r[s][0] / r["Radiated"][0], rx * r[s][1] / r["Radiated"][1]))
    return [(n, e, int(round(h)), int(round(x))) for n, e, h, x in out]


VOMITS = ["ammoProjectileVultureVomit", "ammoProjectileZombieVomit", "ammoProjectileZombieVomitFeral",
          "ammoProjectileZombieVomitRadiated"]
RADIATED_HAND = "meleeHandAnimalZombieVultureRadiated"


def item_damage(items, name, depth=0):
    """Action1 DamageEntity/DamageBlock of an item, following Extends."""
    it = items.get(name)
    if it is None or depth > 10:
        return None
    for cls in it.findall("property"):
        if cls.get("class") == "Action1":
            vals = dict((q.get("name"), q.get("value")) for q in cls.findall("property"))
            if "DamageEntity" in vals:
                return float(vals["DamageEntity"]), float(vals.get("DamageBlock", "0"))
    for q in it.findall("property"):
        if q.get("name") == "Extends":
            return item_damage(items, q.get("value"), depth + 1)
    return None


def attacks(items_path):
    """E7.2: Charged/Infernal ranged ammo from verified vanilla vomit projectiles, ranked by entity damage.
    Returns ({tier: (ammo, entity, block)}, notes)."""
    items = dict((i.get("name"), i) for i in ET.parse(items_path).getroot().iter("item"))
    notes = []
    if RADIATED_HAND not in items:
        return {}, ["missing " + RADIATED_HAND + " - tier birds keep inherited attacks"]
    found = []
    for n in VOMITS:
        d = item_damage(items, n)
        if d is None:
            notes.append("optional missing " + n)
        else:
            found.append((d[0], d[1], n))
    found.sort()
    if not found:
        return {}, notes + ["no verified projectile - inherited attacks"]
    base = item_damage(items, VOMITS[0]) or (0, 0)
    strongest = found[-1]
    second = found[-2] if len(found) > 1 else found[-1]
    if second[0] < base[0]:
        second = strongest
    return {"Charged": (second[2], second[0], second[1]), "Infernal": (strongest[2], strongest[0], strongest[1])}, notes


RAW_EGG = "foodEgg"
RAW_EGG_GROUP = "Food Tier 0"
RAW_EGG_RISK = 75   # percent, one roll per egg eaten (WORK.md 20.12.2026 "Toored munad")


def raw_egg_ok(items_path):
    """The raw egg exists with the eat effect group and has no disease roll of its own (so 75 is not added to one)."""
    for item in ET.parse(items_path).getroot().iter("item"):
        if item.get("name") != RAW_EGG:
            continue
        for g in item.iter("effect_group"):
            if g.get("name") == RAW_EGG_GROUP:
                return not any(e.get("cvar") == ".DiseaseRoll" for e in g.iter("triggered_effect"))
    return False


def raw_egg_patch():
    # Same mechanism as vanilla raw meat, but a fixed risk: set (not add) the roll and do not add $MetabolismResist.
    # The trigger is the eat action, so an egg used as a recipe ingredient never rolls.
    return ['\t<append xpath="/items/item[@name=\'%s\']/effect_group[@name=\'%s\']">' % (RAW_EGG, RAW_EGG_GROUP),
            '\t\t<triggered_effect trigger="onSelfPrimaryActionEnd" action="ModifyCVar" cvar=".DiseaseRoll" operation="set" value="%d"/>' % RAW_EGG_RISK,
            '\t\t<display_value name="dDysenteryRisk" value="%g"/>' % (RAW_EGG_RISK / 100.0),
            '\t\t<triggered_effect trigger="onSelfPrimaryActionEnd" action="AddBuff" buff="buffDysenteryCatchFood">',
            '\t\t\t<requirement name="RandomRoll" seed_type="Random" min_max="1,100" operation="LTE" value="@.DiseaseRoll"/>',
            "\t\t</triggered_effect>",
            "\t</append>"]


def render_items(table, raw_egg=False):
    lines = ['<?xml version="1.0" encoding="UTF-8"?>',
             "<!-- Generated by tools/gen_classes.py from the installed game data. Do not edit. -->",
             "<configs>", '\t<append xpath="/items">']
    for tier in sorted(table):
        ammo = table[tier][0]
        lines += ['\t\t<item name="hbHandVulture%s">' % tier,
                  '\t\t\t<property name="Extends" value="%s"/>' % RADIATED_HAND,
                  '\t\t\t<property class="Action1">',
                  '\t\t\t\t<property name="Magazine_items" value="%s"/>' % ammo,
                  "\t\t\t</property>", "\t\t</item>"]
    lines += ["\t</append>"]
    if raw_egg:
        lines += raw_egg_patch()
    lines += ["</configs>", ""]
    return "\n".join(lines)


def giant_rows(classes, consts):
    # SizeScale is absolute. Measure relative to a normal bird, not the radiated parent.
    base = "animalZombieVulture"
    scale = prop(classes, consts, base, "SizeScale")
    if scale is None:
        # Distinguish an absent property (Unity unit scale) from an unsupported value.
        for _ in range(21):
            c = classes.get(base)
            if c is None:
                break
            if c.find("property[@name='SizeScale']") is not None:
                raise SystemExit("unresolved vulture SizeScale")
            base = c.get("extends")
        scale = 1.0
    if not 0 < scale < float("inf"):
        raise SystemExit("invalid vulture SizeScale")
    return [("hbVultureTitan", 3 * scale, 600), ("hbVultureBehemoth", 5 * scale, 1500)]


def render(rows, hands=None, giants=()):
    lines = ['<?xml version="1.0" encoding="UTF-8"?>',
             "<!-- Generated by tools/gen_classes.py from the installed game data. Do not edit. -->",
             "<configs>", '\t<append xpath="/entity_classes">']
    for name, extends, health, xp in rows:
        lines += ['\t\t<entity_class name="%s" extends="%s">' % (name, extends),
                  '\t\t\t<property name="ExperienceGain" value="%d"/>' % xp]
        tier = name[len("hbVulture"):]
        if hands and tier in hands:
            lines.append('\t\t\t<property name="HandItem" value="hbHandVulture%s"/>' % tier)
        lines += [
                  '\t\t\t<effect_group name="HB tier">',
                  '\t\t\t\t<passive_effect name="HealthMax" operation="base_set" value="%d"/>' % health,
                  "\t\t\t</effect_group>", "\t\t</entity_class>"]
    for name, scale, health in giants:
        lines += [f'\t\t<entity_class name="{name}" extends="animalZombieVultureRadiated">',
                  f'\t\t\t<property name="SizeScale" value="{scale:.8g}"/>',
                  '\t\t\t<effect_group name="HB giant">',
                  f'\t\t\t\t<passive_effect name="HealthMax" operation="base_set" value="{health}"/>',
                  "\t\t\t</effect_group>", "\t\t</entity_class>"]
    lines += ["\t</append>", "</configs>", ""]
    return "\n".join(lines)


if __name__ == "__main__":
    classes, consts = load(sys.argv[1])
    rows = archetypes(classes, consts)
    hands = {}
    if len(sys.argv) > 4:
        hands, notes = attacks(sys.argv[3])
        with open(sys.argv[4], "w", encoding="utf-8") as f:
            egg = raw_egg_ok(sys.argv[3])
            if not egg:
                notes.append("raw egg patch skipped: %s/%s missing or already rolls disease" % (RAW_EGG, RAW_EGG_GROUP))
            f.write(render_items(hands, egg))
        for n in notes:
            print("note: " + n)
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        f.write(render(rows, hands, giant_rows(classes, consts)))
    print(" ".join("%s:hp=%d,xp=%d" % (n, h, x) for n, _, h, x in rows))
    print(" ".join("%s:%s(entity=%g,block=%g)" % (t, a, e, b) for t, (a, e, b) in sorted(hands.items())))
