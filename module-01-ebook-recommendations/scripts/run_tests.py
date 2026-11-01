"""Run the actual unittest suite and preserve machine-readable test evidence."""
from datetime import datetime, timezone
from importlib.metadata import version
import json
from pathlib import Path
import sys
import time
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))


class EvidenceResult(unittest.TextTestResult):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        self.passed = []

    def addSuccess(self, test):
        self.passed.append(test.id())
        super().addSuccess(test)


if __name__ == "__main__":
    start = time.perf_counter()
    started_at = datetime.now(timezone.utc).isoformat()
    suite = unittest.defaultTestLoader.discover(str(ROOT / "tests"))
    result = unittest.TextTestRunner(verbosity=2, resultclass=EvidenceResult).run(suite)
    evidence = {"command": "python scripts/run_tests.py", "startedAtUtc": started_at,
                "durationSeconds": time.perf_counter() - start, "testsRun": result.testsRun,
                "passedCount": len(result.passed), "successful": result.wasSuccessful(),
                "passed": result.passed, "failures": [{"test": t.id(), "traceback": msg} for t, msg in result.failures],
                "errors": [{"test": t.id(), "traceback": msg} for t, msg in result.errors],
                "versions": {package: version(package) for package in ("numpy", "scipy", "scikit-learn", "Flask")}}
    (ROOT / "test-evidence.json").write_text(json.dumps(evidence, indent=2) + "\n", encoding="utf-8")
    raise SystemExit(0 if result.wasSuccessful() else 1)
