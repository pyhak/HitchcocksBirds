"""Validate the isolated startup log without copying private log contents."""
from pathlib import Path
import re
import sys

log = Path(sys.argv[1]).read_text(errors="replace").splitlines()
mods = [m[1] for line in log if (m := re.search(r"Loaded Mod: (\S+)", line))]
if mods != ["TFP_Harmony", "HitchcocksBirdsDiagnostics"]:
    sys.exit("Unexpected or missing mod")
expected = ["Overriding default user data path to /test/user", "Not started with EAC",
            "[Harmony] Init done", "[HB.E1a] ready hooks=12/12", "[MODS] Loading done"]
if "--disabled" in sys.argv:
    expected[3] = "[HB.E1a] disabled"
    if any("[HB.E1a] frame=" in line or "[HB.E1a] ready" in line for line in log):
        sys.exit("Disabled observer active")
if any("[HB.E1a] skip=" in line or "Undead-Water-III" in line for line in log):
    sys.exit("Unexpected mod or skipped probe")
start = 0
for token in expected:
    index = next((i for i in range(start, len(log)) if token in log[i]), None)
    if index is None:
        sys.exit("Missing or out of order: " + token)
    start = index + 1
print("Startup order and two-mod allowlist OK. No gameplay assertions.")
