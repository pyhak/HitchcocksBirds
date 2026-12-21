"""Generate the starter patch against installed data, after the held item exists.

V3.5 keeps the starting items as nested properties: <property class="ItemsOnEnterGame"> with one property per
game mode. playerFemale inherits playerMale. Every vanilla starter item is kept."""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

MODES = ("GameModeSurvival", "GameModeSurvivalSP", "GameModeSurvivalMP")
SLOTS = 9   # the game puts starting items in toolbelt slots 2-10


def extend(value):
    entries = [e.strip() for e in value.split(",") if e.strip()]
    if any(e.split("=")[0] == "hbKada" for e in entries):
        raise ValueError("Duplicate starter provision")
    indices = [i for i, e in enumerate(entries) if e.split("=")[0] == "resourceRockSmall"]
    if len(indices) > 1:
        raise ValueError("Review split stone stacks")
    if indices:
        n = int(entries[indices[0]].partition("=")[2] or 1)
        entries[indices[0]] = f"resourceRockSmall={max(n, 20)}"
    else:
        entries.append("resourceRockSmall=20")
    entries.append("hbKada")
    if len(entries) > SLOTS:
        raise ValueError("Starting items do not fit the toolbelt")
    return ",".join(entries)


def generate(classes, items, mod):
    if not any(i.get("name") == "resourceRockSmall" for i in items.iter("item")):
        raise ValueError("Check the installed Small Stone ID")
    if len(mod.findall(".//item[@name='hbKada']")) != 1:
        raise ValueError("Expected one implemented hbKada in the mod items patch")
    patches = ET.Element("configs")
    for entity in classes.iter("entity_class"):
        name = entity.get("name")
        if name not in ("playerMale", "playerFemale"):
            continue
        for p in entity.findall("property[@class='ItemsOnEnterGame']/property"):
            key = p.get("name")
            if key in MODES:
                xp = f"/entity_classes/entity_class[@name='{name}']/property[@class='ItemsOnEnterGame']/property[@name='{key}']/@value"
                ET.SubElement(patches, "set", xpath=xp).text = extend(p.get("value", ""))
    if not len(patches):
        raise ValueError("No matching survival properties. Inspect installed game.")
    return patches


if __name__ == "__main__":
    config = Path(sys.argv[1])
    patch = generate(*(ET.parse(p).getroot() for p in
                       [config/"entityclasses.xml", config/"items.xml", Path(sys.argv[2])]))
    print(ET.tostring(patch, encoding="unicode"))
