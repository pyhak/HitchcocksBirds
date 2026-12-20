import os, sys, tempfile, unittest
sys.path.insert(0, os.path.dirname(__file__))
import stage_mix as s

GS = """<gamestages><spawner name="BloodMoonHorde">
<gamestage stage="1"><spawn group="a" num="10"/></gamestage>
<gamestage stage="50"><spawn group="a" num="10"/><spawn group="b" num="10"/></gamestage>
</spawner></gamestages>"""
EG = """<entitygroups>
<entitygroup name="a"><e n="zombieJoe"/><e n="zombieJoeFeral"/><e n="none" p="5"/></entitygroup>
<entitygroup name="b"><e n="zombieJoeRadiated" p="3"/><e n="zombieJoeInfernal" p="1"/></entitygroup>
</entitygroups>"""


class MixTests(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.mkdtemp()
        for n, t in (("gamestages.xml", GS), ("entitygroups.xml", EG)):
            with open(os.path.join(self.d, n), "w") as f:
                f.write(t)
        self.st = s.stages(self.d + "/gamestages.xml", "BloodMoonHorde")
        self.gr = s.groups(self.d + "/entitygroups.xml")

    def test_low_stage_melee_only(self):
        m, n = s.mix(self.st, self.gr, 10)
        self.assertEqual(n, 10)
        self.assertAlmostEqual(m["Base"], .5)
        self.assertAlmostEqual(m["Feral"], .5)

    def test_high_stage_weighted(self):
        m, n = s.mix(self.st, self.gr, 60)
        self.assertEqual(n, 20)
        self.assertAlmostEqual(m["Radiated"], .375)
        self.assertAlmostEqual(m["Infernal"], .125)

    def test_tier_names(self):
        self.assertEqual(s.tier("zombieBoeCharged"), "Charged")
        self.assertEqual(s.tier("zombieScreamer"), "Base")


if __name__ == "__main__":
    unittest.main()
