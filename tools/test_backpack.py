"""Larger backpack: every patch hits the installed XML exactly where intended and the sizes add up."""
import os
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

try:
    from lxml import etree
except ImportError:
    etree = None

ROOT = Path(__file__).resolve().parents[1]
GAME = Path(os.environ["GAME_DIR"]) / "Data/Config" if os.environ.get("GAME_DIR") else None
ADDED, FREE = 15, 13


def patched(patch, game):
    root = etree.parse(str(GAME / game)).getroot()
    hits = {}
    for op in etree.parse(str(ROOT / patch)).getroot():
        if not isinstance(op.tag, str):
            continue
        nodes = root.getroottree().xpath(op.get("xpath"))
        hits[op.get("xpath")] = len(nodes)
        for n in nodes:
            if op.tag == "setattribute":
                n.set(op.get("name"), op.text)
            elif op.tag == "insertAfter":
                for child in reversed(op):
                    n.addnext(etree.fromstring(etree.tostring(child)))
    return root, hits


@unittest.skipUnless(GAME and etree, "needs GAME_DIR and lxml")
class Backpack(unittest.TestCase):
    def values(self, root, name):
        return [(e.get("operation"), e.get("value")) for e in
                root.xpath(f"entity_class[@name='playerMale']/effect_group/passive_effect[@name='{name}']")]

    def test_player_sizes(self):
        root, hits = patched("xml/backpack.xml", "entityclasses.xml")
        self.assertEqual(set(hits.values()), {1})
        vanilla = etree.parse(str(GAME / "entityclasses.xml")).getroot()
        self.assertEqual(self.values(vanilla, "BagSize"), [("base_set", "48")])
        self.assertEqual(self.values(root, "BagSize"), [("base_set", "63")])
        base = [e.get("value") for e in vanilla.xpath("entity_class[@name='playerMale']//triggered_effect[@cvar='.carryCapacityBase' and @operation='set']")]
        self.assertEqual(base, ["32"])
        self.assertEqual(int(base[0]) + FREE, 45)
        self.assertEqual(self.values(root, "CarryCapacity"), self.values(vanilla, "CarryCapacity") + [("base_add", str(FREE))])
        female = root.xpath("entity_class[@name='playerFemale']")[0]
        self.assertEqual(female.get("extends"), "playerMale")
        self.assertFalse(female.xpath(".//*[@name='BagSize' or @name='MaxBagSize' or @name='CarryCapacity']"))

    def test_largest_worn_backpack_fits_everywhere(self):
        root, _ = patched("xml/backpack.xml", "entityclasses.xml")
        most = int(root.xpath("entity_class[@name='playerMale']/property[@name='MaxBagSize']")[0].get("value"))
        items = etree.parse(str(GAME / "items.xml")).getroot()
        worn = max(int(v) for e in items.iter("passive_effect") if e.get("name") == "BagSize" for v in e.get("value").split(","))
        self.assertEqual(most, 48 + ADDED + worn)
        ui, hits = patched("xui/XUi_InGame/windows.xml", "XUi_InGame/windows.xml")
        self.assertEqual(set(hits.values()), {1})
        cells = lambda window, grid: (lambda g: int(g.get("rows")) * int(g.get("cols")))(ui.xpath(f"window[@name='{window}']//grid[@name='{grid}']")[0])
        self.assertGreaterEqual(cells("windowBackpack", "inventory"), most)
        grid = ui.xpath("window[@name='windowBackpack']//grid[@name='inventory']")[0]
        self.assertEqual((63 % int(grid.get("cols")), 63 // int(grid.get("cols"))), (0, 7))
        self.assertLessEqual(int(grid.get("cols")) * int(grid.get("cell_width")), 603 - 16 - 3)
        loot = ET.parse(ROOT / "xml/loot.xml").getroot()
        size = next(e.text for e in loot.iter("setattribute") if "playerBackpack" in e.get("xpath"))
        x, y = map(int, size.split(","))
        self.assertGreaterEqual(x * y, most + 10 + 13)
        self.assertGreaterEqual(cells("windowLooting", "queue"), x * y)

    def test_unlock_all_buffs_follow(self):
        root, hits = patched("xml/buffs.xml", "buffs.xml")
        self.assertEqual(list(hits.values()), [3, 1])
        left = {e.get("value") for e in root.iter("passive_effect") if e.get("name") == "CarryCapacity" and e.get("operation") == "base_set"}
        self.assertEqual(left, {"111", "35"})


if __name__ == "__main__":
    unittest.main()
