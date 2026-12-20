import unittest
from general_summary import summarize

LOG = """
1 INF [HB.E2.3] scan poi=house#1@0,0,0r0 state=Done candidates=10 h0-2=1 h3-5=2 h6-11=3 h12+=4 open=9 covered=1 edge=5 vehicle=0 work=99
2 INF [HB.E2.5] replace slot=house#1@0,0,0r0/v0i0g0 original=zombieYo alloc=New perch=(1,2,3) bird=animalZombieVulture
3 INF [HB.E2.5] added id=5 slot=house#1@0,0,0r0/v0i0g0
4 INF [HB.E2.5] replace slot=house#1@0,0,0r0/v0i0g0 original=zombieYo alloc=Kept perch=(1,2,3) bird=animalZombieVulture
5 INF [HB.E2.5] died id=5 slot=house#1@0,0,0r0/v0i0g0
6 INF [HB.E2.6] load source=main slots=3 contexts=2
"""


class GeneralSummaryTest(unittest.TestCase):
    def test_counts(self):
        out, bad = summarize(LOG.splitlines())
        self.assertFalse(bad)
        self.assertIn("replace=2 (New=1 Kept=1) added=1 died=1 reset=0 perches=1", out[0])
        self.assertIn("candidates=10", out[0])
        self.assertEqual("load source=main slots=3 contexts=2", out[1])

    def test_violation_fails(self):
        out, bad = summarize(["9 WRN [HB.E2.5] violation humanoid id=7 class=zombieYo poi=x"])
        self.assertTrue(bad)
        self.assertIn("humanoid", out[-1])


if __name__ == "__main__":
    unittest.main()
