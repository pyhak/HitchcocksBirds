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


if __name__ == "__main__":
    unittest.main()
