"""Slingshot package data: model conversion, item XML, starter items against the installed game."""
import os
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

import kada

GAME = Path(os.environ["GAME_DIR"]) / "Data/Config" if os.environ.get("GAME_DIR") else None
ITEMS = ET.parse(kada.ROOT / "xml/kada_items.xml").getroot()


def prop(node, name):
    return next(p.get("value") for p in node.findall("property") if p.get("name") == name)


class Model(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.mesh = kada.convert((kada.ART / "Assets/HBKada/HB_Kada.fbx").read_bytes())

    def test_size_and_grip(self):
        ys = [v[0][1] for v in self.mesh[0]]
        self.assertAlmostEqual(max(ys) - min(ys), .235, delta=.01)
        self.assertAlmostEqual(min(ys), -.06, delta=.005)

    def test_all_triangles_kept_and_facing_out(self):
        v, idx = self.mesh[0], self.mesh[1]
        self.assertEqual(len(idx) % 3, 0)
        good = total = 0
        for i in range(0, len(idx), 3):
            a, b, c = (v[k][0] for k in idx[i:i + 3])
            u, w = [b[k] - a[k] for k in range(3)], [c[k] - a[k] for k in range(3)]
            n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
            m = [sum(v[k][1][q] for k in idx[i:i + 3]) for q in range(3)]
            total += 1
            good += sum(n[q] * m[q] for q in range(3)) > 0
        self.assertGreater(good / total, .97)

    def test_pouch_is_drawn_back_and_up(self):
        draw, release = self.mesh[4], self.mesh[5]
        self.assertAlmostEqual(draw[2], -.362, places=3)
        self.assertAlmostEqual(draw[1], .046, places=3)
        self.assertGreater(release[2], .1)
        self.assertLess(max(abs(c) for c in self.mesh[3]), .2)

    def test_only_the_band_moves(self):
        moving = self.mesh[2]["Draw"]
        self.assertLess(len(moving), len(self.mesh[0]) / 2)


class Items(unittest.TestCase):
    def setUp(self):
        self.item = {i.get("name"): i for i in ITEMS.iter("item")}

    def action(self, item):
        return {p.get("name"): p.get("value") for p in self.item[item].find("property[@class='Action0']")}

    def test_ammo_is_the_vanilla_stone(self):
        a = self.action("hbKada")
        self.assertEqual((a["Magazine_items"], a["Magazine_size"]), ("resourceRockSmall", "1"))
        self.assertEqual(prop(self.item["hbKadaStone"], "CreativeMode"), "None")

    def test_no_sound_wakes_birds(self):
        self.assertTrue(all(v == "" for k, v in self.action("hbKada").items() if k.startswith("Sound_")))
        self.assertNotIn("ranged", prop(self.item["hbKada"], "Tags").split(","))

    @unittest.skipUnless(GAME, "needs GAME_DIR")
    def test_archery_perk_applies_once(self):
        tags = set(prop(self.item["hbKada"], "Tags").split(","))
        perks = {p.get("name"): p for p in ET.parse(GAME / "progression.xml").getroot().iter("perk")}
        damage = {name: e.get("value") for name, p in perks.items() for e in p.iter("passive_effect")
                  if e.get("name") == "EntityDamage" and tags & set((e.get("tags") or "").split(","))}
        self.assertEqual(damage, {"perkArchery": ".1,.5"})

    def test_balance(self):
        a = self.action("hbKadaStone")
        self.assertEqual((a["DamageEntity"], a["DamageBlock"]), ("25", "1"))
        self.assertLess(float(a["Gravity"]), 0)
        durability = self.item["hbKada"].find("effect_group/passive_effect[@name='DegradationMax']")
        self.assertEqual(durability.get("value"), "150")


class Starter(unittest.TestCase):
    def test_vanilla_items_stay(self):
        self.assertEqual(kada.starter.extend("a=2,b"), "a=2,b,resourceRockSmall=20,hbKada")
        self.assertEqual(kada.starter.extend("resourceRockSmall=30"), "resourceRockSmall=30,hbKada")
        with self.assertRaises(ValueError):
            kada.starter.extend("hbKada")

    @unittest.skipUnless(GAME, "GAME_DIR not set")
    def test_installed_game(self):
        root = lambda n: ET.parse(GAME / n).getroot()  # noqa: E731
        classes, items = root("entityclasses.xml"), root("items.xml")
        patch = kada.starter.generate(classes, items, ITEMS)
        self.assertEqual({p.get("xpath").split("'")[-2] for p in patch}, set(kada.starter.MODES))
        self.assertTrue(all("playerMale" in p.get("xpath") for p in patch))
        names = {i.get("name") for i in items.iter("item")}
        needed = {i.get("name") for i in ET.parse(kada.ROOT / "xml/recipes.xml").iter("ingredient")}
        self.assertLessEqual(needed | {"resourceRockSmall"}, names)
        self.assertFalse({"hbKada", "hbKadaStone"} & names)


if __name__ == "__main__":
    unittest.main()
