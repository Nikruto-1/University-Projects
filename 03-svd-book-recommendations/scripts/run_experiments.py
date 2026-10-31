"""Execute the SVD handout workflow and an independent Book-Crossing experiment."""
import argparse
import json
import platform
import sys
import numpy as np
from importlib.metadata import version
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "src"))
from engine import analyze, validate_data, decompose

def execute(output=None):
    results = {}
    datasets = {}
    for key in ("books", "movies"):
        datasets[key] = validate_data(json.loads((ROOT/"data"/(key+".json")).read_text(encoding="utf-8")))
        results[key] = analyze(datasets[key], {"dataset": key, "userId": "U001", "k": 10, "seed": 42,
                                             "topN": 5, "testFraction": .2,
                                             "preprocessing": "zero" if key == "movies" else "centered"})
    source = json.loads((ROOT/"data/movie-example-source.json").read_text(encoding="utf-8"))
    movie, book = results["movies"], results["books"]
    stages = [
        {"id":"load", "en":"Load ratings.csv and inspect its first 100 records", "uk":"Завантаження ratings.csv та перегляд перших 100 записів", "details":{"rows":source["sourceRows"],"columns":source["columns"]}},
        {"id":"counts", "en":"Count users and rated movie IDs", "uk":"Підрахунок користувачів і фільмів з оцінками", "details":{"users":source["sourceUsers"],"ratedItems":source["sourceRatedItems"],"catalogItems":source["sourceCatalogItems"]}},
        {"id":"remap", "en":"Map noncontiguous movie IDs to consecutive indices", "uk":"Перенумерація movieId у послідовні індекси", "details":{"range":source["remappedRange"],"examples":source["movieIdRemapFirst20"]}},
        {"id":"sample", "en":"Select the declared real-data working sample", "uk":"Відбір зазначеної робочої вибірки справжніх даних", "details":movie["summary"]},
        {"id":"split", "en":"Split observed ratings 80/20 with seed 42", "uk":"Поділ відомих оцінок 80/20 із seed 42", "details":{"train":movie["summary"]["trainRatings"],"test":movie["summary"]["testRatings"]}},
        {"id":"matrix", "en":"Create train and test user-item matrices", "uk":"Побудова навчальної й тестової матриць оцінок", "details":{"trainShape":[120,120],"testShape":[120,120],"unknown":"zero storage; observed-value mask retained"}},
        {"id":"svd", "en":"Compute scipy.sparse.linalg.svds with k=10", "uk":"Обчислення scipy.sparse.linalg.svds із k=10", "details":{"U":[120,10],"singularValues":[10],"Sigma":[10,10],"Vt":[10,120],"basis":"training split only; zero-fill"}},
        {"id":"reconstruct", "en":"Reconstruct predictions U @ Sigma @ Vt", "uk":"Відновлення прогнозів U @ Sigma @ Vt", "details":{"shape":[120,120],"singularValues":movie["trainingModel"]["singularValues"]}},
        {"id":"rmse", "en":"Measure raw RMSE on held-out observed ratings", "uk":"Обчислення початкового RMSE на відкладених відомих оцінках", "details":movie["metrics"]}
    ]
    curve = []
    for key in ("books", "movies"):
        for k in (2, 5, 10, 20, 30):
            run = analyze(datasets[key], {"k":k,"seed":42,"testFraction":.2,"userId":"U001","preprocessing":"centered"})
            train = np.array([[0.0 if value is None else value for value in row] for row in run["trainingRatings"]])
            zero_energy = decompose(train,"zero",k,42,"training split only")["diagnostics"]["energyCaptured"]
            curve.append({"dataset":key,"k":k,"zeroRmse":run["metrics"]["zero"]["rmse"],
                          "centeredRmse":run["metrics"]["centered"]["rmse"],
                          "zeroEnergy":zero_energy,
                          "centeredEnergy":run["trainingModel"]["diagnostics"]["energyCaptured"]})
    evidence = {"executedOn":"2026-10-31","python":platform.python_version(),
                "dependencies":{name:version(name) for name in ("numpy","pandas","scipy","scikit-learn","Flask")},
                "source":source,"parameters":movie["parameters"],"workingSample":movie["summary"],
                "stages":stages,"metrics":movie["metrics"],"trainingModel":movie["trainingModel"],
                "trainingRatings":movie["trainingRatings"],"testRatings":movie["testRatings"],
                "testPredictions":movie["testPredictions"],
                "bookExperiment":{"summary":book["summary"],"parameters":book["parameters"],"metrics":book["metrics"],
                                  "diagnostics":book["trainingModel"]["diagnostics"],"recommendations":book["recommendations"]},
                "rankComparison":curve,
                "corrections":{"en":["The handout says Small but links to 20M; the official ml-latest-small archive is fixed in the manifest.",
                    "Translated Python keywords, extra closing parentheses and the MSE label are corrected; the function measures RMSE.",
                    "Classical SVD approximates a filled matrix. It is distinct from optimizing a Funk/SGD loss on observed ratings.",
                    "All numerical results refer to the declared 120x120 working samples, not the complete source datasets."],
                    "uk":["Методичка називає Small, але посилається на 20M; офіційний архів ml-latest-small зафіксовано в маніфесті.",
                    "Виправлено перекладені ключові слова Python, зайві дужки та підпис MSE: функція обчислює RMSE.",
                    "Класичне SVD наближує заповнену матрицю. Воно відрізняється від оптимізації втрат Funk/SGD лише на відомих оцінках.",
                    "Числові результати стосуються зазначених робочих вибірок 120x120, а не повних вихідних наборів."]}}
    (ROOT/"data/example-results.json").write_text(json.dumps(evidence,ensure_ascii=False,separators=(",",":")),encoding="utf-8")
    if output:
        output.mkdir(parents=True,exist_ok=True)
        for key,result in results.items():
            (output/(key+"-result.json")).write_text(json.dumps(result,ensure_ascii=False),encoding="utf-8")
        (output/"experiment-evidence.json").write_text(json.dumps(evidence,ensure_ascii=False),encoding="utf-8")
    print(json.dumps({key:{"summary":r["summary"],"metrics":r["metrics"]} for key,r in results.items()}))
    return evidence

if __name__ == "__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--output",type=Path)
    execute(parser.parse_args().output)
