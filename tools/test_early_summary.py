import unittest

from early_summary import short_summary
from test_summary import START

BOOT = START.replace("[MODS]", "[HB.E1b] prototype\n[HB.E1c.1] ready\n[MODS]")


def event(ms, name, extra="", instance=3138):
    return (f"[HB.E1a] frame={ms} ms={ms} side=server poi=house_burnt_01 "
            f"instance={instance} area=2 event={name} {extra}\n")


def identity(entity, index):
    return f"id={entity} index={index} mapIndex={index} map=match class=animalZombieVulture"


def spawn(ms, entity, index, added=True):
    return ("[HB.E1c.1] request area=2 distance=48 private=SECRET\n"
            + event(ms, "stage", "gs=1 count=0")
            + f"[HB.E1b] early replace index={index} original=-123 classId=-456\n"
            + event(ms, "spawn", f"index={index} classId=-123 accepted=True pending={entity},")
            + "[HB.E1c.1] accepted area=2 gs=1 count=1 pending=1\n"
            + (event(ms + 1, "added", identity(entity, index) +
                     " sleeper=True passive=True sleeping=True") if added else ""))


def sample(ms, entity, index, state, timer, pending):
    return (f"[HB.E1b.1] ms={ms} event=sample pos=(SECRET) despawn={timer} "
            f"pending={pending} touch=-1 map={entity}/{index}/zombieNurse/{state},\n")


class EarlySummaryTest(unittest.TestCase):
    def test_reset_separates_identity_and_events(self):
        log = (BOOT + spawn(100, 180, 2)
               + sample(110, 180, 2, "animalZombieVulture:True:True:True", 508, 1)
               + event(150, "missing", identity(180, 2))
               + sample(155, 180, 2, "missing", -1, 0)
               + event(160, "reset") + spawn(200, 188, 0)
               + event(210, "touch", "mode=update player=SECRET")
               + event(220, "cleared") + event(220, "death", identity(188, 0) + " mapped=False")
               + sample(225, 180, 2, "missing", -100, 0))
        result = short_summary(log)
        self.assertIn("reset=0 id=180 index=2", result[1])
        self.assertIn("request>stage>replace>spawn>accepted>added", result[1])
        self.assertIn("update=unseen", result[1])
        self.assertIn("missing=150ms death=unknown", result[2])
        self.assertIn("area-cleared=unknown", result[2])
        self.assertIn("timer=508 pending=1 touch=none", result[2])
        self.assertIn("first-missing=[155ms", result[2])
        self.assertIn("reset=1 id=188 index=0", result[3])
        self.assertIn("update=210ms after-add", result[3])
        self.assertIn("missing=unknown death=220ms mapped=False area-cleared=220ms", result[4])
        self.assertNotIn("SECRET", "\n".join(result))
        self.assertIn("missing cause", result[-1])

    def test_loading_only_and_startup_guards(self):
        self.assertIn("GAMEPLAY NOT TESTED", short_summary(BOOT)[1])
        self.assertEqual(short_summary(""), ["STARTUP FAILED"])
        self.assertEqual(short_summary(START), ["STARTUP FAILED"])
        self.assertEqual(short_summary(BOOT + "Loaded Mod: Extra"), ["STARTUP FAILED"])

    def test_spawn_without_added_does_not_prove_death(self):
        log = BOOT + spawn(100, 180, 2, added=False) + event(200, "death", identity(180, 2) + " mapped=False")
        result = short_summary(log)
        self.assertNotIn(">added", result[1])
        self.assertIn("add=unknown", result[1])
        self.assertIn("death=unknown", result[2])

    def test_wrong_identity_and_instance_do_not_match(self):
        log = (BOOT + spawn(100, 180, 2)
               + event(110, "death", identity(180, 1) + " mapped=False")
               + event(111, "death", identity(180, 2) + " mapped=False", instance=9)
               + event(112, "touch", "mode=activate", instance=9))
        result = short_summary(log)
        self.assertIn("activate=unseen", result[1])
        self.assertIn("death=unknown", result[2])

    def test_same_timestamp_touch_and_ambiguous_clear(self):
        log = (BOOT + event(101, "touch", "mode=update")
               + spawn(100, 180, 2) + spawn(200, 188, 0)
               + event(210, "cleared") + event(210, "death", identity(188, 0) + " mapped=False"))
        result = short_summary(log)
        self.assertIn("update=101ms before-add", result[1])
        self.assertIn("area-cleared=ambiguous", result[2])
        self.assertIn("area-cleared=ambiguous", result[4])

    def test_bound_and_id_reuse(self):
        log = BOOT
        for n in range(5):
            log += spawn(100 * n + 10, 180, 2) + event(100 * n + 90, "reset")
        result = short_summary(log)
        self.assertEqual(len(result), 8)
        self.assertIn("reset=2 id=180", result[1])
        self.assertIn("reset=4 id=180", result[5])
        self.assertIn("attempts=5 omitted=2", result[-1])


if __name__ == "__main__":
    unittest.main()
