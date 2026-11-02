"""Same-origin Flask API and static UI for the collaborative-filtering exercise."""
from __future__ import annotations
import argparse
import json
import os
from functools import lru_cache
from pathlib import Path

from flask import Blueprint, Flask, jsonify, request, send_from_directory
from werkzeug.exceptions import HTTPException

from engine import InputError, analyze, matrix_from, validate_data, visible_matrix

ROOT = Path(__file__).resolve().parents[1]
STATIC = Path(__file__).resolve().parent / "static"
PREFIX = os.environ.get("BOOK_PATH_BASE", "").rstrip("/")
app = Flask(__name__, static_folder=None)
app.config.update(MAX_CONTENT_LENGTH=2_000_000, JSON_SORT_KEYS=False)
app.json.ensure_ascii = False
api = Blueprint("book", __name__, url_prefix=PREFIX)


@lru_cache(maxsize=2)
def load_data(dataset: str) -> dict:
    if dataset not in ("books", "movies"):
        raise InputError("dataset must be books or movies.")
    return validate_data(json.loads((ROOT / "data" / f"{dataset}.json").read_text(encoding="utf-8")))


def summary(data: dict) -> dict:
    users, items, ratings = len(data["users"]), len(data["items"]), len(data["ratings"])
    return {"users": users, "items": items, "ratings": ratings, "density": ratings/(users*items)}


@api.get("/api/config")
def config():
    datasets = []
    for key in ("books", "movies"):
        data = load_data(key)
        datasets.append({**{k: data[k] for k in ("id", "name", "ratingMin", "ratingMax")},
                         **summary(data), "sourceUrl": data["provenance"]["sourceUrl"],
                         "provenance": data["provenance"]})
    return jsonify({"datasets": datasets,
                    "defaults": {"dataset": "books", "userId": "U001", "itemId": "B001", "k": 10, "topN": 5, "seed": 42, "testFraction": .2},
                    "limits": {"users": 120, "items": 120, "ratings": 14400, "neighbors": 100},
                    "assignment": {"en": "Run all MovieLens examples; select a different Kaggle dataset; implement user-based and item-based collaborative filtering; build a graphical data and similarity editor; report results and answer five questions.",
                                   "uk": "Перевірити всі приклади MovieLens; обрати інший датасет Kaggle; реалізувати user-based та item-based колаборативну фільтрацію; створити графічний редактор даних і матриць схожості; оформити звіт і відповісти на п’ять питань."}})


@api.get("/api/data")
def get_data():
    data = load_data(request.args.get("dataset", "books"))
    return jsonify({**data, "matrix": visible_matrix(matrix_from(data), True), "summary": summary(data)})


@api.post("/api/analyze")
def run_analysis():
    payload = request.get_json()
    if not isinstance(payload, dict):
        raise InputError("The request body must be a JSON object.")
    if "customData" in payload:
        if not isinstance(payload["customData"], dict):
            raise InputError("customData must be an object.")
        raw = {**payload["customData"], "id": "custom", "name": "Custom data", "provenance": {"syntheticRatings": None, "source": "User-supplied request; no persistent storage"}}
        data = validate_data(raw)
    else:
        key = payload.get("dataset", "books")
        if not isinstance(key, str):
            raise InputError("dataset must be books or movies.")
        data = load_data(key)
    return jsonify(analyze(data, payload))


@api.get("/api/examples")
def examples():
    path = ROOT / "data" / "example-results.json"
    if not path.exists():
        return jsonify({"error": "Run scripts/run_experiments.py to generate the reproducible example evidence."}), 503
    return jsonify(json.loads(path.read_text(encoding="utf-8")))


@api.get("/")
def home():
    return send_from_directory(STATIC, "index.html")


@api.get("/<path:name>")
def static_file(name):
    return send_from_directory(STATIC, name)


app.register_blueprint(api)


@app.after_request
def security_headers(response):
    response.headers["X-Content-Type-Options"] = "nosniff"
    response.headers["Referrer-Policy"] = "same-origin"
    if request.path.startswith(PREFIX + "/api/"):
        response.headers["Cache-Control"] = "no-store"
    return response


@app.errorhandler(InputError)
def invalid(error):
    return jsonify({"error": str(error)}), 400


@app.errorhandler(HTTPException)
def http_error(error):
    return jsonify({"error": error.description}), error.code


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=5060)
    parser.add_argument("--host", default="127.0.0.1")
    args = parser.parse_args()
    app.run(host=args.host, port=args.port, debug=False, threaded=True)
