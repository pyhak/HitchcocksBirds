import os, sys, tempfile, unittest
import xml.etree.ElementTree as ET
sys.path.insert(0, os.path.dirname(__file__))
import gen_classes as g

XML = """<entity_classes>
<entity_class name="consts"><property name="hpJoe" value="100"/></entity_class>
<entity_class name="zombieJoe"><property name="ExperienceGain" value="100"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="^hpJoe"/></effect_group></entity_class>
<entity_class name="zombieJoeFeral" extends="zombieJoe"><property name="ExperienceGain" value="200"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="300"/></effect_group></entity_class>
<entity_class name="zombieJoeRadiated" extends="zombieJoe"><property name="ExperienceGain" value="300"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="400"/></effect_group></entity_class>
<entity_class name="zombieJoeCharged" extends="zombieJoe"><property name="ExperienceGain" value="600"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="800"/></effect_group></entity_class>
<entity_class name="zombieJoeInfernal" extends="zombieJoe"><property name="ExperienceGain" value="900"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="1200"/></effect_group></entity_class>
<entity_class name="animalZombieVulture"><property name="ExperienceGain" value="400"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="30"/></effect_group></entity_class>
<entity_class name="animalZombieVultureRadiated" extends="animalZombieVulture"><property name="ExperienceGain" value="1200"/>
  <effect_group><passive_effect name="HealthMax" operation="base_set" value="120"/></effect_group></entity_class>
</entity_classes>"""


class GenTests(unittest.TestCase):
    def rows(self):
        with tempfile.NamedTemporaryFile("w", suffix=".xml", delete=False) as f:
            f.write(XML)
        try:
            return {n: (e, h, x) for n, e, h, x in g.archetypes(*g.load(f.name))}
        finally:
            os.unlink(f.name)

    def test_giants_relative_to_normal_not_radiated(self):
        with tempfile.TemporaryDirectory() as d:
            xml = XML.replace('<entity_class name="animalZombieVulture">', """
                <entity_class name="parent"><property name="SizeScale" value="^size"/>
                    <property name="size" value=".7"/></entity_class>
                <entity_class name="animalZombieVulture" extends="parent">""")
            xml = xml.replace('extends="animalZombieVulture">', 'extends="animalZombieVulture"><property name="SizeScale" value="1.2"/>')
            src = os.path.join(d, "entities.xml")
            with open(src, "w") as f:
                f.write(xml)
            data = g.load(src)
            doc = ET.fromstring(g.render(g.archetypes(*data), {}, g.giant_rows(*data)))
            birds = list(doc.iter("entity_class"))
            self.assertEqual(len(birds), 5)
            for c, name, scale, hp in zip(birds[-2:], ("Titan", "Behemoth"), ("2.1", "3.5"), ("600", "1500")):
                self.assertEqual(c.get("name"), "hbVulture" + name)
                self.assertEqual(c.get("extends"), "animalZombieVultureRadiated")
                self.assertEqual(c.find("property[@name='SizeScale']").get("value"), scale)
                self.assertEqual(c.find(".//passive_effect[@name='HealthMax']").get("value"), hp)
            for c in birds[:3]:
                self.assertIsNone(c.find("property[@name='SizeScale']"))

    def test_giant_scale_missing_and_invalid(self):
        self.assertEqual([x[1] for x in g.giant_rows({}, {})], [3, 5])
        for bad in ("^missing", "-1", "0", "nan", "inf"):
            c = ET.fromstring('<entity_class><property name="SizeScale" value="%s"/></entity_class>' % bad)
            with self.assertRaises(SystemExit):
                g.giant_rows({"animalZombieVulture": c}, {})

    def test_scaled_from_vanilla_ratios(self):
        r = self.rows()
        self.assertEqual(r["hbVultureFeral"], ("animalZombieVulture", 90, 800))          # 30*3, 400*2
        self.assertEqual(r["hbVultureCharged"], ("animalZombieVultureRadiated", 240, 2400))  # 120*8/4, 1200*6/3
        self.assertEqual(r["hbVultureInfernal"], ("animalZombieVultureRadiated", 360, 3600))

    def test_render_is_valid_append_patch(self):
        root = ET.fromstring(g.render([("hbVultureFeral", "animalZombieVulture", 90, 800)]).split("\n", 1)[1])
        a = root.find("append")
        self.assertEqual(a.get("xpath"), "/entity_classes")
        c = a.find("entity_class")
        self.assertEqual((c.get("name"), c.get("extends")), ("hbVultureFeral", "animalZombieVulture"))


ITEMS = """<items>
<item name="meleeHandAnimalZombieVultureRadiated"><property class="Action1"><property name="Magazine_items" value="ammoProjectileVultureVomit"/></property></item>
<item name="ammoProjectileVultureVomit"><property class="Action1"><property name="DamageEntity" value="8"/><property name="DamageBlock" value="20"/></property></item>
<item name="ammoProjectileZombieVomit"><property class="Action1"><property name="DamageEntity" value="15"/><property name="DamageBlock" value="100"/></property></item>
<item name="ammoProjectileZombieVomitRadiated"><property name="Extends" value="ammoProjectileZombieVomit"/><property class="Action1"><property name="DamageEntity" value="25"/><property name="DamageBlock" value="240"/></property></item>
</items>"""


class AttackTests(unittest.TestCase):
    def table(self, text):
        with tempfile.NamedTemporaryFile("w", suffix=".xml", delete=False) as f:
            f.write(text)
        try:
            return g.attacks(f.name)
        finally:
            os.unlink(f.name)

    def test_ranked_verified_projectiles(self):
        t, notes = self.table(ITEMS)
        self.assertEqual(t["Infernal"], ("ammoProjectileZombieVomitRadiated", 25, 240))
        self.assertEqual(t["Charged"], ("ammoProjectileZombieVomit", 15, 100))
        self.assertIn("optional missing ammoProjectileZombieVomitFeral", notes)

    def test_missing_hand_keeps_inherited(self):
        t, notes = self.table("<items/>")
        self.assertEqual(t, {})
        self.assertTrue(notes)

    def test_raw_egg_patch(self):
        xml = g.render_items({}, True)
        root = ET.fromstring(xml.split("\n", 1)[1])
        appends = [a.get("xpath") for a in root.iter("append")]
        self.assertIn("/items/item[@name='foodEgg']/effect_group[@name='Food Tier 0']", appends)
        roll = [e for e in root.iter("triggered_effect") if e.get("cvar") == ".DiseaseRoll"]
        self.assertEqual([("set", "75")], [(e.get("operation"), e.get("value")) for e in roll])
        self.assertFalse(any(e.get("cvar") == ".DiseaseRoll" and e.get("operation") == "add" for e in root.iter("triggered_effect")))
        req = [r for r in root.iter("requirement") if r.get("name") == "RandomRoll"]
        self.assertEqual(1, len(req))
        self.assertNotIn("foodEgg", g.render_items({}, False))

    def test_hand_items_and_class_reference(self):
        t, _ = self.table(ITEMS)
        items = ET.fromstring(g.render_items(t).split("\n", 1)[1])
        names = [i.get("name") for i in items.iter("item")]
        self.assertEqual(names, ["hbHandVultureCharged", "hbHandVultureInfernal"])
        cls = ET.fromstring(g.render([("hbVultureInfernal", "animalZombieVultureRadiated", 200, 1000)], t).split("\n", 1)[1])
        hand = [q.get("value") for q in cls.iter("property") if q.get("name") == "HandItem"]
        self.assertEqual(hand, ["hbHandVultureInfernal"])


if __name__ == "__main__":
    unittest.main()
