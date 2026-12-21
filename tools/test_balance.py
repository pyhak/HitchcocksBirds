"""alpha.3 balance XML (xml/loot.xml, xml/gameevents.xml): offline checks.

Without the game: the probabilities, simulated with the V3.5 LootContainer.SpawnLootItemsFromList rules
(each count iteration ends after one spawned entry; force_prob entries roll on their own; unique_items
skips spawned entries). With GAME_DIR: every XPath target, item, group, bag class and event value exists
in the installed XML with the vanilla shape the patch assumes."""
import math
import os
import random
import re
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LOOT = ET.parse(ROOT / "xml/loot.xml").getroot()
EVENTS = ET.parse(ROOT / "xml/gameevents.xml").getroot()
GAME = Path(os.environ["GAME_DIR"]) / "Data/Config" if os.environ.get("GAME_DIR") else None

MEDS = {"Yellow": (.15, .05), "Blue": (.20, .10), "Red": (.20, .20)}
CLASS = {"Reg": "Regular"}  # bag entity class suffix where it differs from the zPack name
BAGS = {"Reg": "Yellow", "Nurse": "Yellow", "Lab": "Yellow", "Utility": "Yellow", "Soldier": "Yellow",
        "Thug": "Yellow", "Strong": "Blue", "Boss": "Red"}


def spawn(entries, count, unique, rng):
    """entries: (name, prob, forced). Returns spawned names (V3.5 algorithm, no requirements)."""
    total = sum(p for _, p, f in entries if not f)
    spawned, out = set(), []
    for _ in range(count):
        r, cum = rng.random(), 0.0
        for i, (name, p, forced) in enumerate(entries):
            if i in spawned and (forced or unique):
                continue
            if forced:
                ok = rng.random() <= p
            else:
                cum += p / total
                ok = r <= cum
            if ok:
                spawned.add(i)
                out.append(name)
                if unique:
                    total -= p
                break
    return out


def container(name):
    for c in LOOT.iter("lootcontainer"):
        if c.get("name") == name:
            return c
    raise KeyError(name)


class Balance(unittest.TestCase):
    def test_cabinet_honey_40(self):
        ins = LOOT.find("insertBefore")
        honey = ins.find("item")
        self.assertEqual((honey.get("name"), honey.get("count"), honey.get("force_prob")), ("foodHoney", "1", "true"))
        p = float(honey.get("prob"))
        self.assertAlmostEqual(1 - (1 - p) ** 2, .40, places=3)
        sets = {s.get("name"): s.text for s in LOOT.findall("setattribute") if "medicineCabinet" in s.get("xpath")}
        self.assertEqual(sets, {"count": "2", "unique_items": "true"})
        rng = random.Random(1)
        runs = [spawn([("honey", p, True), ("cabinet", 1.0, False)], 2, True, rng) for _ in range(200000)]
        self.assertTrue(all(r.count("cabinet") == 1 for r in runs), "vanilla pick exactly once")
        self.assertAlmostEqual(sum("honey" in r for r in runs) / len(runs), .40, delta=.005)

    def test_bird_bags(self):
        rng = random.Random(2)
        for bag, colour in BAGS.items():
            c = container("hbBirdZPack" + bag)
            self.assertEqual((c.get("count"), c.get("unique_items"), c.get("size")), ("2", "true", "6,3"))
            med, vanilla = c.findall("item")
            self.assertEqual((med.get("group"), med.get("force_prob")), ("hbBirdMed" + colour, "true"))
            self.assertEqual(vanilla.get("group"), "groupZpack" + bag)
            q = float(med.get("prob"))
            herbal, anti = MEDS[colour]
            self.assertAlmostEqual(1 - (1 - q) ** 2, herbal + anti, places=3)
            n = 100000
            runs = [spawn([("med", q, True), ("vanilla", 1.0, False)], 2, True, rng) for _ in range(n)]
            self.assertTrue(all(r.count("vanilla") == 1 and r.count("med") <= 1 for r in runs))
            self.assertAlmostEqual(sum("med" in r for r in runs) / n, herbal + anti, delta=.006)
        for colour, (herbal, anti) in MEDS.items():
            g = [x for x in LOOT.iter("lootgroup") if x.get("name") == "hbBirdMed" + colour][0]
            self.assertEqual(g.get("count"), "1")
            w = {i.get("name"): float(i.get("prob")) for i in g.findall("item")}
            self.assertTrue(all(i.get("count") == "1" for i in g.findall("item")))
            self.assertAlmostEqual(w["drugHerbalAntibiotics"] / sum(w.values()), herbal / (herbal + anti))

    def test_bird_bag_map_matches_code(self):
        code = (ROOT / "src/Core/LootProfiles.cs").read_text()
        found = dict(re.findall(r'case "EntityLootContainer(\w+)": return "hbBirdZPack(\w+)"', code))
        self.assertEqual(found, {CLASS.get(k, k): k for k in BAGS})

    def test_stump_honey_65_bees_10(self):
        sets = [s for s in EVENTS.findall("set")]
        outer, inner = float(sets[0].text) / 100, float(sets[1].text) / 100
        self.assertIn("/requirement[@class='RandomRoll']", sets[0].get("xpath"))
        self.assertIn("/decision[@class='If']/requirement", sets[1].get("xpath"))
        self.assertAlmostEqual(outer, .65)
        self.assertAlmostEqual(outer * inner, .10, places=4)

    @unittest.skipUnless(GAME, "GAME_DIR not set")
    def test_installed_xml(self):
        loot = ET.parse(GAME / "loot.xml").getroot()
        items = {i.get("name") for i in ET.parse(GAME / "items.xml").getroot().iter("item")}
        for name in ("foodHoney", "drugHerbalAntibiotics", "drugAntibiotics"):
            self.assertIn(name, items)
        groups = {g.get("name") for g in loot.iter("lootgroup")}
        conts = {c.get("name"): c for c in loot.iter("lootcontainer")}
        cab = conts["medicineCabinet"]
        self.assertEqual((cab.get("count"), [i.get("group") for i in cab.findall("item")]), ("1", ["groupMedicineCabinet"]))
        for bag in BAGS:
            v = conts["zPack" + bag]
            self.assertEqual((v.get("count"), [i.get("group") for i in v.findall("item")]), ("1", ["groupZpack" + bag]))
            self.assertIn("groupZpack" + bag, groups)
            self.assertEqual(container("hbBirdZPack" + bag).get("loot_quality_template"), v.get("loot_quality_template"))
            self.assertNotIn("hbBirdZPack" + bag, conts)
        classes = {e.get("name"): {p.get("name"): p.get("value") for p in e.findall("property")}
                   for e in ET.parse(GAME / "entityclasses.xml").getroot().iter("entity_class")}
        mesh = {"Yellow": "zpackPrefab", "Blue": "zpackBluePrefab", "Red": "zpackRedPrefab"}
        for bag, colour in BAGS.items():
            props = classes["EntityLootContainer" + CLASS.get(bag, bag)]
            self.assertEqual(props["LootList"], "zPack" + bag)
            self.assertIn(mesh[colour], props["Mesh"])
        events = ET.parse(GAME / "gameevents.xml").getroot()
        seq = [s for s in events.iter("action_sequence") if s.get("name") == "block_tree_stump_bees"]
        self.assertEqual(len(seq), 1)
        seq = seq[0]
        val = lambda req: req.find("property[@name='value']").get("value")
        self.assertEqual(val(seq.find("requirement[@class='RandomRoll']")), "20")
        dec = seq.find("decision[@class='If']")
        self.assertEqual(val(dec.find("requirement[@class='RandomRoll']")), "50")
        self.assertEqual(dec.find("action[@class='SpawnEntity']/property[@name='entity_names']").get("value"), "animalBeeSwarm")
        honey = [a for a in seq.findall("action[@class='AddItems']")
                 if a.find("property[@name='added_items']").get("value") == "foodHoney"]
        self.assertEqual(honey[0].find("property[@name='added_item_counts']").get("value"), "1")
        blocks = {b.get("name"): {p.get("name"): p.get("value") for p in b.findall("property")}
                  for b in ET.parse(GAME / "blocks.xml").getroot().iter("block")}
        stumps = sorted(n for n, p in blocks.items() if p.get("DestroyedEvent") == "block_tree_stump_bees")
        self.assertEqual(stumps, ["treeStump", "treeStumpPOI"])


if __name__ == "__main__":
    unittest.main()
