"""Console experiment: python -m src.cli --output result.json."""
from __future__ import annotations
import argparse
import json
import sys
from pathlib import Path

try:
    from .engine import DEFAULTS, ValidationError, analyze, load_data
except ImportError:
    from engine import DEFAULTS, ValidationError, analyze, load_data


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--user-id", default=DEFAULTS["userId"])
    parser.add_argument("--neighbors", type=int, default=DEFAULTS["kNeighbors"])
    parser.add_argument("--clusters", type=int, default=DEFAULTS["nClusters"])
    parser.add_argument("--alpha", type=float, default=DEFAULTS["alpha"])
    parser.add_argument("--top-n", type=int, default=DEFAULTS["topN"])
    parser.add_argument("--seed", type=int, default=DEFAULTS["seed"])
    parser.add_argument("--test-fraction", type=float, default=DEFAULTS["testFraction"])
    parser.add_argument("--data", type=Path, help="Validate and use a custom JSON dataset without modifying bundled data")
    parser.add_argument("--output", type=Path, help="Save complete reproducible result as JSON")
    parser.add_argument("--json", action="store_true", help="Print complete JSON instead of the console table")
    args = parser.parse_args()
    payload = {"userId": args.user_id, "kNeighbors": args.neighbors, "nClusters": args.clusters,
               "alpha": args.alpha, "topN": args.top_n, "seed": args.seed, "testFraction": args.test_fraction}
    try:
        if args.data:
            payload["customData"] = load_data(args.data)
        result = analyze(payload)
    except ValidationError as exc:
        parser.error(str(exc))
    content = json.dumps(result, ensure_ascii=False, indent=2, allow_nan=False) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(content, encoding="utf-8")
    if args.json:
        print(content, end="")
        return 0
    summary, metrics, split = result["summary"], result["metrics"], result["split"]
    print("Рекомендаційна система електронних книг — модуль 1, варіант 9")
    print(f"Дані: {summary['dataset']['source']}; читачів {summary['dataset']['userCount']}; книг {summary['dataset']['itemCount']}; оцінок {summary['dataset']['ratingCount']}")
    print(f"Користувач: {summary['user']['name']} ({summary['user']['id']}); відомих оцінок {summary['userRatingCount']}; кандидатів {summary['candidateCount']}")
    print(f"Параметри: k={args.neighbors}, clusters={args.clusters}, alpha={args.alpha}, topN={args.top_n}, split seed={args.seed}")
    for index, row in enumerate(result["recommendations"], 1):
        print(f"{index}. [{row['itemId']}] {row['title']} | {', '.join(row['genres'])} | CF={row['cfPrediction']:.4f} | hybrid={row['hybridScore']:.4f} | cluster={row['clusterId']}")
    print("Найближчі читачі: " + ", ".join(f"{n['userId']} (sim={n['similarity']:.4f}, common={n['coRatedCount']})" for n in result["neighbors"]))
    print(f"Holdout: train={split['trainRatingCount']}, test={split['testRatingCount']}, eligible={metrics['eligibleUsers']}, relevant={metrics['testPositives']}, disjoint={split['disjoint']}")
    for name, row in metrics["models"].items():
        print(f"{name:10s} Precision@{metrics['k']}={row['precision']:.6f} Recall@{metrics['k']}={row['recall']:.6f} hits={row['hits']}")
    print(metrics["limitation"]["uk"])
    if args.output:
        print(f"Повний результат: {args.output.resolve()}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
