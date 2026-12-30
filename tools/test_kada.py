"""Slingshot package data: model conversion, item XML, starter items against the installed game."""
import os
import re
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

import kada

GAME = Path(os.environ["GAME_DIR"]) / "Data/Config" if os.environ.get("GAME_DIR") else None
ITEMS = ET.parse(kada.ROOT / "xml/kada_items.xml").getroot()
KADAS, BALLS = ["hbKada", "hbKadaHunter", "hbKadaTactical"], ["hbAmmoIronBall", "hbAmmoSteelBall"]


def prop(node, name):
    return next(p.get("value") for p in node.findall("property") if p.get("name") == name)


class Primitive(unittest.TestCase):
    SOURCE, HEIGHT, RISE = "Assets/HBKada", .235, .046

    @classmethod
    def setUpClass(cls):
        cls.mesh = kada.convert((kada.ART / cls.SOURCE / "HB_Kada.fbx").read_bytes())

    def test_file_round_trip(self):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "m"
            kada.write_mesh(path, self.mesh)
            raw = path.read_bytes()
        n, idx = len(self.mesh[0]), len(self.mesh[1])
        self.assertLess(n, 65536)
        shapes = sum(4 + 14 * len(self.mesh[2][s]) for s in ("Draw", "Release"))
        self.assertEqual((raw[:4], len(raw)), (b"HBK1", 4 + 8 + 36 + 32 * n + 2 * idx + shapes))

    def test_no_triangle_against_its_normals(self):
        """A concave face split as a fan leaves triangles over the gap in the fork, wound against the face."""
        v, idx = self.mesh[0], self.mesh[1]
        wrong = 0
        for i in range(0, len(idx), 3):
            a, b, c = (v[k][0] for k in idx[i:i + 3])
            u, w = [b[k] - a[k] for k in range(3)], [c[k] - a[k] for k in range(3)]
            n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
            if sum(n[q] * sum(v[k][1][q] for k in idx[i:i + 3]) for q in range(3)) < 0:
                wrong += sum(q * q for q in n) ** .5 / 2
        self.assertLess(wrong, 1e-5)   # 0.1 cm2

    def test_pouch_stays_on_the_band(self):
        """The pouch position and offsets come from this model's own vertices."""
        pouch, draw = self.mesh[3], self.mesh[4]
        near = [i for i, v in enumerate(self.mesh[0]) if max(abs(v[0][a] - pouch[a]) for a in range(3)) < .02]
        self.assertTrue(near)
        far = max(self.mesh[2]["Draw"].get(i, (0, 0, 0))[2] * -1 for i in near)
        self.assertAlmostEqual(far, -draw[2], delta=.002)

    def test_size_and_grip(self):
        ys = [v[0][1] for v in self.mesh[0]]
        self.assertAlmostEqual(max(ys) - min(ys), self.HEIGHT, delta=.01)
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
        self.assertAlmostEqual(draw[1], self.RISE, places=3)
        self.assertGreater(release[2], .1)
        self.assertLess(max(abs(c) for c in self.mesh[3]), .2)

    def test_only_the_band_moves(self):
        moving = self.mesh[2]["Draw"]
        self.assertLess(len(moving), len(self.mesh[0]) / 2)


class Split(unittest.TestCase):
    def test_concave_face_keeps_its_area(self):
        fork = [(0, 0, 0), (3, 0, 0), (3, 4, 0), (2, 4, 0), (2, 1, 0), (1, 1, 0), (1, 4, 0), (0, 4, 0)]
        for face in (fork, fork[::-1], fork[3:] + fork[:3]):
            tris = kada.split(face)
            area = [((face[b][0] - face[a][0]) * (face[c][1] - face[a][1]) - (face[b][1] - face[a][1]) * (face[c][0] - face[a][0])) / 2 for a, b, c in tris]
            self.assertEqual(len(tris), len(face) - 2)
            self.assertAlmostEqual(sum(map(abs, area)), 9)
            self.assertAlmostEqual(abs(sum(area)), 9)

    def test_convex_face_is_a_fan(self):
        self.assertEqual(kada.split([(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)]), [(0, 1, 2), (0, 2, 3)])


class Hunter(Primitive):
    SOURCE, HEIGHT, RISE = "Tiers/Hunter", .234, .021


class Tactical(Primitive):
    SOURCE, HEIGHT, RISE = "Tiers/Tactical", .237, .021


class View(unittest.TestCase):
    def test_vanilla_renderers_are_hidden_not_destroyed(self):
        """EntityItem keeps the renderers it finds in the frame of the drop; a destroyed one throws every tick."""
        source = (kada.ROOT / "src/Kada/KadaView.cs").read_text()
        body = re.sub(r"//.*", "", source[source.index("void Build("):source.index("void Draw(")])
        self.assertNotIn("Destroy", body)
        self.assertIn("forceRenderingOff = true", body)


class Items(unittest.TestCase):
    def setUp(self):
        self.item = {i.get("name"): i for i in ITEMS.iter("item")}

    def action(self, item):
        return {p.get("name"): p.get("value") for p in self.item[item].find("property[@class='Action0']")}

    def test_ammo_is_the_vanilla_stone(self):
        a = self.action("hbKada")
        self.assertEqual((a["Magazine_items"], a["Magazine_size"]), ("resourceRockSmall", "1"))
        self.assertEqual(prop(self.item["hbKadaStone"], "CreativeMode"), "None")

    def test_items_match_the_code_table(self):
        code = (kada.ROOT / "src/Core/KadaTypes.cs").read_text()
        ammo = dict(re.findall(r'KadaAmmo (\w+) = new KadaAmmo { Item = "(\w+)"', code))
        rows = re.findall(r'Item = "(hbKada\w*)", Model = "(\w+)".*?\n\s*Ammo = new\[\] \{(.*?)\}', code)
        self.assertEqual([r[0] for r in rows], KADAS)
        for item, model, balls in rows:
            self.assertEqual(self.action(item)["Magazine_items"].split(","), [ammo[b] for b in re.findall(r"KadaAmmo\.(\w+)", balls)])
            self.assertIn(model, kada.MODELS)
        stone = self.action("hbKadaStone")
        self.assertIn("BaseDamage = %s, BaseSpeed = %s;" % (stone["DamageEntity"], stone["Velocity"]), code)

    def test_info_window_shows_the_code_values(self):
        code = (kada.ROOT / "src/Core/KadaTypes.cs").read_text()
        rows = re.findall(r'Item = "(hbKada\w*)".*?FullDraw = ([\d.]+)f?, MinDamage = \d+, MaxDamage = (\d+), Speed = (\d+)', code)
        self.assertEqual([r[0] for r in rows], KADAS)
        info = ET.parse(kada.ROOT / "xml/ui_display.xml").find(".//item_display_info[@display_type='hbKada']")
        entries = {e.get("name") for e in info}
        for item, draw, damage, speed in rows:
            self.assertEqual(prop(self.item[item], "DisplayType"), "hbKada")
            shown = {e.get("name"): [float(v) for v in e.get("value").split(",")] for e in self.item[item].iter("display_value")}
            # The real bonus: 7% at quality 2 up to 35% at quality 6.
            bonus = self.item[item].find("effect_group/passive_effect[@name='EntityDamage']")
            self.assertEqual((bonus.get("operation"), bonus.get("value"), bonus.get("tier")), ("perc_add", ".07,.35", "2,6"))
            self.assertEqual(shown, {"dHbKadaDamage": [round(int(damage) * (1 + .07 * q), 2) for q in range(6)],
                                     "dHbKadaSpeed": [float(speed)], "dHbKadaDraw": [float(draw)]})
            self.assertLessEqual(set(shown), entries)
        self.assertIn("\nstatHbKadaDraw,", (kada.ROOT / "xml/Localization.csv").read_text())

    def test_no_sound_wakes_birds(self):
        for name in KADAS:
            self.assertTrue(all(v == "" for k, v in self.action(name).items() if k.startswith("Sound_")))
            self.assertNotIn("ranged", prop(self.item[name], "Tags").split(","))

    def test_only_the_named_differences(self):
        def flat(name):
            return {(e.tag, e.get("name"), e.get("value")) for e in self.item[name].iter() if e.get("name")}
        base = flat("hbKada")
        for name in KADAS[1:]:
            changed = {k[1] for k in flat(name) ^ base} - {name, "hbKada"}
            self.assertEqual(changed, {"Material", "UnlockedBy", "CustomIcon", "DescriptionKey", "RepairTools", "EconomicValue",
                                       "Group", "Magazine_items", "DegradationMax",
                                       "dHbKadaDamage", "dHbKadaSpeed", "dHbKadaDraw"})
            self.assertEqual(prop(self.item[name], "RepairTools"), "resourceRepairKit")

    def test_steel_only_pierces_armor(self):
        effects = {n: [(e.get("name"), e.get("value")) for e in self.item[n].iter("passive_effect")] for n in BALLS}
        self.assertEqual(effects, {"hbAmmoIronBall": [], "hbAmmoSteelBall": [("TargetArmor", "-.5")]})

    def test_texts_and_icons(self):
        text = (kada.ROOT / "xml/Localization.csv").read_text().splitlines()
        keys = {line.split(",")[0] for line in text}
        for name in KADAS + BALLS:
            self.assertLessEqual({name, name + "Desc"}, keys)
            self.assertIn(name, kada.ICONS)
            icon = (kada.ART / f"Integration/ItemIcons/{name}-160.png").read_bytes()
            self.assertEqual(icon[16:24], bytes([0, 0, 0, 160] * 2))

    @unittest.skipUnless(GAME, "needs GAME_DIR")
    def test_archery_perk_applies_once(self):
        self.assertEqual({prop(self.item[n], "Tags") for n in KADAS}, {"weapon,perkArchery,hbKada"})
        tags = set(prop(self.item["hbKada"], "Tags").split(","))
        perks = {p.get("name"): p for p in ET.parse(GAME / "progression.xml").getroot().iter("perk")}
        damage = {name: e.get("value") for name, p in perks.items() for e in p.iter("passive_effect")
                  if e.get("name") == "EntityDamage" and tags & set((e.get("tags") or "").split(","))}
        self.assertEqual(damage, {"perkArchery": ".1,.5"})

    def test_balance(self):
        a = self.action("hbKadaStone")
        self.assertEqual((a["DamageEntity"], a["DamageBlock"]), ("25", "1"))
        self.assertLess(float(a["Gravity"]), 0)
        durability = [self.item[n].find("effect_group/passive_effect[@name='DegradationMax']").get("value") for n in KADAS]
        self.assertEqual(durability, ["150", "350", "600"])

    def test_quality(self):
        for name, durability in zip(KADAS, ("150,300", "350,600", "600,1000")):
            i = self.item[name]
            self.assertEqual(prop(i, "QualityMin"), "1")
            self.assertIsNone(i.find("effect_group").get("tiered"))
            rows = i.findall("effect_group/passive_effect[@name='DegradationMax']")
            # An item without quality must keep a durability: at 0 the game refuses to shoot.
            self.assertEqual([(r.get("value"), r.get("tier")) for r in rows], [(durability.split(",")[0], None), (durability, "1,6")])
            self.assertEqual(i.find("effect_group/passive_effect[@name='ModSlots']").get("value"), "0")


class Crafting(unittest.TestCase):
    RECIPES = {r.get("name"): r for r in ET.parse(kada.ROOT / "xml/recipes.xml").iter("recipe")}
    SKILL = ET.parse(kada.ROOT / "xml/progression.xml").getroot()

    def test_unlocks(self):
        level = {t: int(e.get("level").split(",")[0]) for e in self.SKILL.iter("passive_effect")
                 if e.get("name") == "RecipeTagUnlocked" for t in e.get("tags").split(",")}
        self.assertEqual(level, {"hbKadaHunter": 21, "hbKadaTactical": 36, "hbAmmoSteelBall": 36})
        learnable = {n for n, r in self.RECIPES.items() if "learnable" in (r.get("tags") or "").split(",")}
        self.assertEqual(learnable, set(level))
        marked = {i.get("name") for i in ITEMS.iter("item") if i.find("property[@name='UnlockedBy']") is not None}
        self.assertEqual(marked, set(level))

    @unittest.skipUnless(GAME, "needs GAME_DIR")
    def test_quality_levels_follow_the_bows(self):
        def tiers(root):
            return {e.get("tags"): (e.get("level"), e.get("value")) for e in root.iter("passive_effect") if e.get("name") == "CraftingTier"}
        ours, bows = tiers(self.SKILL), tiers(ET.parse(GAME / "progression.xml").getroot())
        self.assertEqual(ours, {"hbKada": bows["gunBowT0PrimitiveBow"], "hbKadaHunter": bows["gunBowT1IronCrossbow"],
                                "hbKadaTactical": bows["gunBowT3CompoundBow"]})

    def test_workbench_and_batches(self):
        self.assertEqual({n for n, r in self.RECIPES.items() if r.get("craft_area") == "workbench"},
                         {"hbKadaHunter", "hbKadaTactical", "hbAmmoSteelBall"})
        self.assertEqual({n: int(self.RECIPES[n].get("count")) for n in BALLS}, {"hbAmmoIronBall": 10, "hbAmmoSteelBall": 8})

    @unittest.skipUnless(GAME, "needs GAME_DIR")
    def test_installed_game(self):
        skills = ET.parse(GAME / "progression.xml").getroot()
        bows = skills.findall("./crafting_skills/crafting_skill[@name='craftingBows']")
        self.assertEqual(len(bows), 1)
        self.assertEqual(len(bows[0].findall("effect_group")), 1)
        self.assertGreaterEqual(int(bows[0].get("max_level")), 36)
        shown = {}
        for patch in self.SKILL:
            root, path = patch.get("xpath").split("[@name='craftingBows']/")
            self.assertEqual(root, "/progression/crafting_skills/crafting_skill")
            rows = bows[0].findall(path)
            self.assertEqual(len(rows), 1)
            for e in patch.iter("unlock_entry"):
                shown.update({i: int(rows[0].get("unlock_level").split(",")[int(e.get("unlock_tier")) - 1]) for i in e.get("item").split(",")})
        self.assertEqual(shown, {"hbKadaHunter": 21, "hbKadaTactical": 36, "hbAmmoSteelBall": 36})
        # A ball holds as much metal as a vanilla arrowhead of the same kind.
        units = {r.get("name"): int(r.find("ingredient[@name='unit_iron']").get("count")) for r in ET.parse(GAME / "recipes.xml").iter("recipe")
                 if r.find("ingredient[@name='unit_iron']") is not None}
        for ball, metal, head in (("hbAmmoIronBall", "resourceForgedIron", "resourceArrowHeadIron"), ("hbAmmoSteelBall", "resourceForgedSteel", "resourceArrowHeadSteelAP")):
            r = self.RECIPES[ball]
            self.assertEqual(int(r.find("ingredient").get("count")) * units[metal] / int(r.get("count")), units[head])
        names = {m.get("id") or m.get("name") for m in ET.parse(GAME / "materials.xml").iter("material")}
        self.assertLessEqual({prop(i, "Material") for i in ITEMS.iter("item")}, names)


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
        needed = {"resourceRepairKit"} | {i.get("name") for i in ET.parse(kada.ROOT / "xml/recipes.xml").iter("ingredient")}
        self.assertLessEqual(needed | {"resourceRockSmall"}, names)
        self.assertFalse({i.get("name") for i in ITEMS.iter("item")} & names)
        starters = {e.split("=")[0] for p in patch for e in p.text.split(",") if e.startswith(("hb", "resourceRockSmall"))}
        self.assertEqual(starters, {"hbKada", "resourceRockSmall"})


if __name__ == "__main__":
    unittest.main()
