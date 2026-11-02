"""Flask service for SVD factors, ratings, recommendations and evaluation."""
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
PREFIX = os.environ.get("SVD_PATH_BASE", "").rstrip("/")
app = Flask(__name__, static_folder=None)
app.config["MAX_CONTENT_LENGTH"] = 2_000_000
app.json.ensure_ascii = False
app.json.sort_keys = False
api = Blueprint("svd", __name__, url_prefix=PREFIX)

def load_data(dataset):
    if not isinstance(dataset, str) or dataset not in ("books", "movies"):
        raise InputError("dataset must be books or movies.")
    return cached_data(dataset)

@lru_cache(maxsize=2)
def cached_data(dataset):
    return validate_data(json.loads((ROOT / "data" / f"{dataset}.json").read_text(encoding="utf-8")))

def summary(data):
    users, items, ratings = len(data["users"]), len(data["items"]), len(data["ratings"])
    return {"users": users, "items": items, "ratings": ratings, "density": ratings/(users*items)}

@api.get("/api/config")
def config():
    datasets = []
    for key in ("books", "movies"):
        data = load_data(key)
        datasets.append({**{k: data[k] for k in ("id", "name", "ratingMin", "ratingMax", "provenance")},
                         "summary": summary(data)})
    return jsonify({"datasets": datasets,
                    "defaults": {"dataset": "books", "userId": "U001", "k": 10, "seed": 42,
                                 "topN": 5, "testFraction": .2, "preprocessing": "centered"},
                    "limits": {"maxK": 30, "maxUsers": 120, "maxItems": 120, "maxRatings": 14400}})

@api.get("/api/data")
def data():
    value = load_data(request.args.get("dataset", "books"))
    return jsonify({**value, "summary": summary(value), "matrix": visible_matrix(matrix_from(value), True)})

@api.post("/api/analyze")
def run():
    payload = request.get_json()
    if not isinstance(payload, dict):
        raise InputError("The request body must be a JSON object.")
    if "customData" in payload:
        if not isinstance(payload["customData"], dict):
            raise InputError("customData must be an object.")
        value = validate_data({**payload["customData"], "id": "custom", "name": "Custom data", "provenance": {}})
    else:
        value = load_data(payload.get("dataset", "books"))
    return jsonify(analyze(value, payload))

@api.get("/api/examples")
def examples():
    path = ROOT / "data/example-results.json"
    if not path.exists():
        return jsonify({"error": "Run scripts/run_experiments.py first."}), 503
    return jsonify(json.loads(path.read_text(encoding="utf-8")))

@api.get("/")
def home():
    return send_from_directory(STATIC, "index.html")

@api.get("/<path:name>")
def static_file(name):
    return send_from_directory(STATIC, name)

app.register_blueprint(api)

@app.after_request
def headers(response):
    response.headers["X-Content-Type-Options"] = "nosniff"
    response.headers["Referrer-Policy"] = "same-origin"
    if request.path.startswith(PREFIX + "/api/"):
        response.headers["Cache-Control"] = "no-store"
    return response

@app.errorhandler(InputError)
def bad_input(error):
    return jsonify({"error": str(error)}), 400

@app.errorhandler(HTTPException)
def http_error(error):
    return jsonify({"error": error.description}), error.code

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=5061)
    parser.add_argument("--host", default="127.0.0.1")
    args = parser.parse_args()
    app.run(host=args.host, port=args.port, debug=False, threaded=True)
