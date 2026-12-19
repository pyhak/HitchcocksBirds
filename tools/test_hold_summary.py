import os
from pathlib import Path
import tempfile
import threading
import unittest

from hold_summary import READY, TAG, decide, watch
from test_early_summary import BOOT

START = BOOT.replace("[MODS]", READY + "\n[MODS]")
KEY = "instance=3138 area=2 reset=0 id=180 index=2"
SELECTED = TAG + "event=selected " + KEY + "\n"


def sample(ms, present=1, key=KEY, wall=None, ticks=None, frame=None):
    kind = "begin" if ms == 0 else "sample"
    wall = ms if wall is None else wall
    ticks = ms // 50 if ticks is None else ticks
    frame = 100 + ms * 60 // 1000 if frame is None else frame
    return (f"{TAG}event={kind} {key} activeMs={ms} wallMs={wall} frame={frame} "
            f"ticks={ticks} present={present} timer={900-ticks} pending=1\n")


# Verbatim E1c.3 user-run lines (ID 176): two spaces after event=selected.
REAL = ("2026-12-19T18:36:13 247.942 INF [HB.E1c.3] event=selected  instance=3138 area=2 reset=0 id=176 index=0\n"
        "2026-12-19T18:36:14 248.188 INF [HB.E1c.3] event=begin instance=3138 area=2 reset=0 id=176 index=0 "
        "activeMs=0 wallMs=0 frame=14891 ticks=0 present=1 timer=896 pending=1\n")
REAL_KEY = "instance=3138 area=2 reset=0 id=176 index=0"
GAP = (" reason=clock-gap cond=wall,drift frameDelta=1 wallMs=612 activeMs=333 tickAgeMs=40"
       " driftMs=-279 measuredMs=12000")


def track(seconds):
    return START + SELECTED + "".join(sample(i * 1000) for i in range(seconds + 1))


class HoldSummaryTest(unittest.TestCase):
    def test_persistent(self):
        self.assertIn("HOLD PASS", decide(track(60)))
        self.assertIn("activeMs=60000", decide(track(60)))
        self.assertIn("HOLD INCONCLUSIVE", decide(track(59)))

    def test_missing(self):
        result = decide(track(45) + sample(46288, present=0))
        self.assertIn("HOLD FAIL", result)
        self.assertIn("missing cause=unknown", result)
        self.assertIn("HOLD INCONCLUSIVE", decide(START + SELECTED + sample(0, present=0)))

    def test_interruptions(self):
        for reason in ("pause", "player-respawn", "player-dead-or-spectator",
                       "pause-or-loading", "distance", "touch", "bird-death", "reset", "map"):
            log = track(30) + TAG + "event=interrupt " + KEY + " reason=" + reason + "\n"
            log += "".join(sample(i * 1000) for i in range(31, 61))
            self.assertEqual(decide(log), "HOLD INCONCLUSIVE | " + reason)

    def test_gap_and_clock(self):
        for bad in (sample(32000), sample(31000, wall=32000), sample(31000, frame=100),
                    sample(31000, ticks=599), sample(31000, present=0, wall=34600)):
            self.assertIn("HOLD INCONCLUSIVE", decide(track(30) + bad))
        self.assertIn("HOLD INCONCLUSIVE", decide(track(1) + sample(60000)))

    def test_real_selected_format(self):
        tail = "".join(sample(i * 1000, key=REAL_KEY, frame=14891 + i * 60) for i in range(1, 61))
        self.assertIn("HOLD PASS", decide(START + REAL + tail))
        self.assertIn("id=176", decide(START + REAL + tail))
        self.assertIn("HOLD PASS", decide(track(60)))
        old = REAL + TAG + "event=interrupt " + REAL_KEY + " reason=clock-gap\n"
        self.assertEqual(decide(START + old), "HOLD INCONCLUSIVE | clock-gap")

    def test_clock_gap_detail(self):
        result = decide(track(12) + TAG + "event=interrupt " + KEY + GAP + "\n")
        self.assertEqual(result, "HOLD INCONCLUSIVE | clock-gap" + GAP.split(" reason=clock-gap")[1])
        for bad in (GAP.replace("cond=wall,drift", "cond=SECRET"), GAP + " extra=1"):
            self.assertEqual(decide(track(1) + TAG + "event=interrupt " + KEY + bad + "\n"),
                             "HOLD INCONCLUSIVE | clock-gap")

    def test_tick_stall_alone_is_not_gap(self):
        log = START + SELECTED + sample(0) + sample(1000, ticks=0)
        log += "".join(sample(i * 1000) for i in range(2, 61))
        self.assertIn("HOLD PASS", decide(log))

    def test_load_hitch_lags_game_time(self):
        log = START + SELECTED + sample(0) + sample(1000, wall=1235)
        log += "".join(sample(i * 1000, wall=i * 1000 + 235) for i in range(2, 61))
        self.assertIn("HOLD PASS", decide(log))
        for bad in (sample(31000, wall=35500), sample(31000, wall=36500), sample(31000, wall=30400)):
            self.assertIn("HOLD INCONCLUSIVE", decide(track(30) + bad))

    def test_identity_change(self):
        for key in (KEY.replace("id=180", "id=188"), KEY.replace("reset=0", "reset=1"),
                    KEY.replace("index=2", "index=1"), KEY.replace("instance=3138", "instance=1")):
            self.assertIn("identity-change", decide(track(30) + sample(31000, key=key)))

    def test_live_reader_waits_for_complete_record(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "client.log"
            final = sample(60000)
            path.write_text(track(59) + final[:40])
            def append():
                with path.open("a") as stream:
                    stream.write(final[40:])
            timer = threading.Timer(.1, append)
            timer.start()
            try:
                self.assertIn("HOLD PASS", watch(path, os.getpid()))
            finally:
                timer.join()

    def test_no_evidence_or_privacy(self):
        for log in ("", BOOT, START, START + SELECTED, START + SELECTED + sample(1000)):
            self.assertIn("HOLD INCONCLUSIVE", decide(log))
        self.assertIn("startup-or-hold-marker", decide(track(60) + "Loaded Mod: Extra"))
        self.assertEqual(decide(track(1) + TAG + "event=interrupt " + KEY + " reason=SECRET\n"),
                         "HOLD INCONCLUSIVE | interrupted")


if __name__ == "__main__":
    unittest.main()
