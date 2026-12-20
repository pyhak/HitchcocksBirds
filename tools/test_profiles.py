"""Alpha profiles: conservative.cfg is exactly the shipped cfg; all-birds-test.cfg differs only in module
switches (all on) and its header, so tuning stays identical."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MODULES = ["enabled", "general", "arrival", "entry", "sources", "flocks", "scouts", "bloodmoon"]


def keys(text):
    out = {}
    for line in text.splitlines():
        m = re.match(r"^\s*([A-Za-z]+)\s*=\s*([^#\s]+)", line)
        if m:
            out[m.group(1)] = m.group(2)
    return out


class Profiles(unittest.TestCase):
    def test_conservative_is_shipped(self):
        self.assertEqual((ROOT / "profiles/conservative.cfg").read_text(), (ROOT / "HitchcocksBirds.cfg").read_text())

    def test_all_birds(self):
        shipped = keys((ROOT / "HitchcocksBirds.cfg").read_text())
        test = keys((ROOT / "profiles/all-birds-test.cfg").read_text())
        for m in MODULES:
            self.assertEqual(test.get(m), "on", m)
        self.assertEqual({k: v for k, v in test.items() if k not in MODULES},
                         {k: v for k, v in shipped.items() if k not in MODULES})
        self.assertIn("ALPHA TEST PROFILE", (ROOT / "profiles/all-birds-test.cfg").read_text())


if __name__ == "__main__":
    unittest.main()
