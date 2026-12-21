"""Generate an optional patch against installed data, after the held item exists."""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

def generate(classes, items, mod):
    if not any(i.get("name") == "resourceRockSmall" for i in items.findall("item")):
        raise ValueError("Check the installed Small Stone ID")
    kada = mod.findall(".//item[@name='hbKada']")
    if len(kada) != 1:
        raise ValueError("Expected one implemented hbKada in the mod items patch")
    patches = ET.Element("configs")
    for entity in classes.findall("entity_class"):
        name = entity.get("name")
        if name not in ("playerMale", "playerFemale"):
            continue
        for p in entity.findall("property"):
            key = p.get("name")
            if key not in ("ItemsOnEnterGame.GameModeSurvival", "ItemsOnEnterGame.GameModeSurvivalSP"):
                continue
            entries = [e.strip() for e in p.get("value", "").split(",") if e.strip()]
            if any(e.split("=")[0] == "hbKada" for e in entries):
                raise ValueError("Duplicate starter provision")
            indices = [i for i, e in enumerate(entries) if e.split("=")[0] == "resourceRockSmall"]
            if len(indices) > 1:
                raise ValueError("Review split stone stacks")
            if indices:
                i = indices[0]
                n = int(entries[i].partition("=")[2] or 1)
                entries[i] = f"resourceRockSmall={max(n,20)}"
            else:
                entries.append("resourceRockSmall=20")
            entries.append("hbKada")
            xp = f"/entity_classes/entity_class[@name='{name}']/property[@name='{key}']/@value"
            ET.SubElement(patches, "set", xpath=xp).text = ",".join(entries)
    if not len(patches):
        raise ValueError("No matching survival properties. Inspect installed game.")
    return patches

if __name__ == "__main__":
    config = Path(sys.argv[1])
    patch = generate(*(ET.parse(p).getroot() for p in
                       [config/"entityclasses.xml", config/"items.xml", Path(sys.argv[2])]))
    print(ET.tostring(patch, encoding="unicode"))
