import unittest
from summary import summary

START = """Version: V 3.5.0 (b16)
Overriding default user data path to /trial/user
Not started with EAC
Loaded Mod: TFP_Harmony
Loaded Mod: HitchcocksBirdsDiagnostics
[Harmony] Init done
[HB.E1a] ready hooks=12/12
[MODS] Loading done
"""
ROW = "[HB.E1a] frame=3 ms=10 poi=house_burnt_01 instance=44 area=2 private=SECRET "


class SummaryTest(unittest.TestCase):
    def test_startup(self):
        self.assertIn("GAMEPLAY NOT TESTED", summary(START))
        for bad in (START.replace("/trial/user", "/test/user"), START.replace("Not ", ""),
                    START + "Loaded Mod: Extra", START + "[HB.E1a] skip=touch"):
            self.assertEqual(summary(bad), ["STARTUP FAILED"])

    def test_missing(self):
        lines = summary(START + ROW + "side=server event=initial map=mismatch")
        self.assertIn("map=mismatch", lines[1])
        self.assertIn("added", lines[-1])
        self.assertNotIn("SECRET", str(lines))

    def test_changed(self):
        view = ROW + "side=client event=view ray=open "
        lines = summary(START + "\n".join(view + v for v in (
            "surface=stable probe=1", "surface=stable probe=1",
            "surface=changed probe=2", "surface=stable probe=2")))
        self.assertEqual(str(lines).count("FIRST_OPEN"), 2)
        self.assertIn("ray=unknown", lines[3])
        self.assertIn("FIRST_OPEN", lines[4])


if __name__ == "__main__":
    unittest.main()
