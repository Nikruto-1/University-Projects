"""Save and print the exact default experiment; no fabricated observations."""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from src.cli import main

if __name__ == "__main__":
    if "--output" not in sys.argv:
        sys.argv.extend(["--output", str(ROOT / "result.json")])
    raise SystemExit(main())
