from decimal import Decimal
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import subprocess
import sys

root = Path(__file__).resolve().parent
spec = json.loads((root / "check.json").read_text(encoding="utf-8"))
command = [sys.executable if item == "{python}" else item for item in spec["command"]]
result = subprocess.run([*command, "sample.json"], cwd=root, check=True, capture_output=True, text=True)
report = json.loads(result.stdout)
assert all(report[key] == value for key, value in spec["expected"].items()), report
invalid = subprocess.run([*command, "check.json"], cwd=root, capture_output=True, text=True)
assert invalid.returncode == 2 and invalid.stderr, "Malformed input was accepted"
with TemporaryDirectory() as directory:
    path = Path(directory) / "tempo.json"
    path.write_text(json.dumps({"ticksPerQuarter": 1, "tempos": [[0, 60], [2, 120]],
                                "ticks": [0, 1, 2, 3, 9007199254740994, 9007199254740995],
                                "secondsToTicks": [0, 1.5, 2, 2.25, 3]}), encoding="utf-8")
    result = subprocess.run([*command, str(path)], cwd=root, check=True, capture_output=True, text=True)
    report = json.loads(result.stdout, parse_float=Decimal)
    assert report["seconds"] == [0, 1, 2, Decimal("2.5"), 4503599627370498, Decimal("4503599627370498.5")], report
    assert report["ticksFromSeconds"] == [0, 2, 2, 3, 4], report
print("Sample, invalid input, and inverse lookup checks passed.")
