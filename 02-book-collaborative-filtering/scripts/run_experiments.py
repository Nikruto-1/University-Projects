"""Execute every tutorial stage plus the independent Book-Crossing experiment."""
from __future__ import annotations
import argparse
import json
import platform
import sys
from importlib.metadata import version
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "src"))
from engine import analyze, validate_data


def execute(output: Path | None = None):
    results = {}
    for key in ("books", "movies"):
        data = validate_data(json.loads((ROOT / "data" / f"{key}.json").read_text(encoding="utf-8")))
        result = analyze(data, {"dataset": key, "userId": "U001", "itemId": data["items"][0]["id"], "seed": 42, "k": 10, "topN": 5, "testFraction": .2})
        results[key] = result
        if output:
            output.mkdir(parents=True, exist_ok=True)
            (output / f"{key}-result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    source = json.loads((ROOT / "data" / "movie-example-source.json").read_text(encoding="utf-8"))
    movie = results["movies"]
    shape = [movie["summary"]["users"], movie["summary"]["items"]]
    matrix_preview = lambda values: [row[:12] for row in values[:10]]
    evidence = {"executedOn": "2026-10-31", "python": platform.python_version(),
                "dependencies": {key: version(key) for key in ("numpy", "pandas", "scipy", "scikit-learn", "Flask")},
                "source": source,
                "workingSample": {**movie["summary"], "provenance": json.loads((ROOT / "data" / "movies.json").read_text(encoding="utf-8"))["provenance"]},
                "parameters": movie["parameters"],
                "stages": [
                    {"id": "load", "en": "Load ratings.csv and inspect the first 100 records", "uk": "Завантаження ratings.csv та перегляд перших 100 записів", "rows": source["sourceRows"], "columns": source["columns"]},
                    {"id": "counts", "en": "Count distinct users and rated movie IDs", "uk": "Підрахунок користувачів і фільмів з оцінками", "users": source["sourceUsers"], "ratedItems": source["sourceRatedItems"], "catalogItems": source["sourceCatalogItems"]},
                    {"id": "remap", "en": "Remap noncontiguous movie IDs to 1…n", "uk": "Перенумерація movieId у діапазон 1…n", "range": source["remappedRange"], "examples": source["movieIdRemapFirst20"]},
                    {"id": "sample", "en": "Select the explicitly declared bounded real-data working sample", "uk": "Відбір явно зазначеної обмеженої робочої вибірки справжніх даних", **movie["summary"]},
                    {"id": "split", "en": "Split observed ratings into 80% train / 20% test with seed 42", "uk": "Поділ відомих оцінок 80%/20% із seed 42", "train": movie["summary"]["trainRatings"], "test": movie["summary"]["testRatings"]},
                    {"id": "matrices", "en": "Build train and test user–item matrices; unknown values remain masked", "uk": "Побудова навчальної й тестової матриць із маскою пропусків", "trainShape": shape, "testShape": shape},
                    {"id": "similarity", "en": "Calculate cosine similarities for users and items", "uk": "Обчислення косинусної схожості користувачів і об’єктів", "userShape": [shape[0], shape[0]], "itemShape": [shape[1], shape[1]]},
                    {"id": "prediction", "en": "Calculate mean-centered user-based and weighted item-based predictions", "uk": "Прогнозування user-based із центруванням та зважене item-based", "userShape": shape, "itemShape": shape},
                    {"id": "rmse", "en": "Evaluate both methods on the identical held-out observed ratings", "uk": "Оцінювання обох методів на однакових відкладених оцінках", "metrics": movie["metrics"]}],
                "previews": {key: matrix_preview(value) for key, value in movie["matrices"].items() if isinstance(value, list) and value and isinstance(value[0], list)},
                "similarityPreviews": {key: matrix_preview(movie["evaluationSimilarities"][key]["values"]) for key in ("user", "item")},
                "matrices": movie["matrices"],
                "similarities": {key: movie["evaluationSimilarities"][key] for key in ("user", "item")},
                "similarityBasis": "training split only; custom overrides are not used for tutorial predictions or RMSE",
                "metrics": movie["metrics"], "testPredictions": movie["testPredictions"],
                "bookExperiment": {"summary": results["books"]["summary"], "parameters": results["books"]["parameters"], "metrics": results["books"]["metrics"], "recommendations": results["books"]["recommendations"]},
                "corrections": {"en": ["The handout calls the dataset Small but links to 20M; this experiment fixes the official ml-latest-small archive and its SHA-256.",
                                       "The handout code uses cosine distance as a weight; this implementation uses cosine_similarity instead.",
                                       "Malformed translated Python keywords are repaired. Means ignore missing entries; self-neighbors are excluded; divisions by zero use documented fallback predictions.",
                                       "All demonstrated operations are executed. RMSE refers to the declared 120×120 working sample, not to the complete MovieLens benchmark. No new dataset is fabricated."],
                                "uk": ["Методичка називає Small, але посилається на 20M; використано зафіксований офіційний архів ml-latest-small із SHA-256.",
                                       "У прикладі відстань підставлено як вагу схожості; реалізація використовує cosine_similarity.",
                                       "Виправлено перекладені ключові слова Python. Середні ігнорують пропуски; власний сусід виключений; нульовий знаменник має описаний резервний прогноз.",
                                       "Виконано всі показані операції. RMSE стосується зазначеної робочої вибірки 120×120, а не повного MovieLens. Оцінки не вигадані."]}}
    (ROOT / "data" / "example-results.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")
    if output:
        (output / "experiment-evidence.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({key: {"summary": value["summary"], "metrics": value["metrics"]} for key, value in results.items()}, indent=2))
    return evidence


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path)
    execute(parser.parse_args().output)
