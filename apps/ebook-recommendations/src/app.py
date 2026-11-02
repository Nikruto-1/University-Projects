"""Flask interface. Run: python -m src.app --port 5062."""
from __future__ import annotations
import argparse
import json
import os
from pathlib import Path

from flask import Flask, jsonify, redirect, request, send_from_directory
from werkzeug.exceptions import BadRequest, RequestEntityTooLarge

try:
    from .engine import DEFAULTS, LIMITS, ROOT, ValidationError, analyze, dataset_summary, load_data
except ImportError:
    from engine import DEFAULTS, LIMITS, ROOT, ValidationError, analyze, dataset_summary, load_data


def create_app(path_base: str | None = None) -> Flask:
    base = (os.environ.get("EBOOK_PATH_BASE", "") if path_base is None else path_base).strip().rstrip("/")
    if base and (not base.startswith("/") or ".." in base or "?" in base or "#" in base):
        raise ValueError("EBOOK_PATH_BASE must be an absolute URL path")
    app = Flask(__name__, static_folder=None)
    app.config["MAX_CONTENT_LENGTH"] = 4 * 1024 * 1024
    app.json.ensure_ascii = False
    data = load_data()

    @app.get(base + "/")
    def home():
        return send_from_directory(ROOT / "static", "index.html")

    if base:
        @app.get("/")
        def root_redirect():
            return redirect(base + "/")

        @app.get(base)
        def base_redirect():
            return redirect(base + "/")

    @app.get(base + "/static/<path:filename>")
    def assets(filename):
        return send_from_directory(ROOT / "static", filename)

    @app.get(base + "/api/config")
    def config():
        return jsonify({"defaults": DEFAULTS, "limits": LIMITS, "dataset": dataset_summary(data),
                        "pathBase": base, "datasetManifest": json.loads((ROOT / "data" / "manifest.json").read_text(encoding="utf-8"))})

    @app.get(base + "/api/data")
    def get_data():
        return jsonify(data)

    @app.post(base + "/api/analyze")
    def do_analyze():
        if not request.is_json:
            raise ValidationError("Content-Type must be application/json")
        return jsonify(analyze(request.get_json(), data))

    @app.get(base + "/api/examples")
    def examples():
        path = ROOT / "result.json"
        if path.is_file():
            return jsonify(json.loads(path.read_text(encoding="utf-8")))
        return jsonify(analyze({}, data))

    @app.get(base + "/health")
    def health():
        return jsonify({"status": "ok", "service": "ebook-recommendations", "pathBase": base})

    @app.errorhandler(ValidationError)
    @app.errorhandler(BadRequest)
    def invalid(exc):
        return jsonify({"error": "validation_error", "message": str(exc)}), 400

    @app.errorhandler(RequestEntityTooLarge)
    def too_large(exc):
        return jsonify({"error": "validation_error", "message": "Request exceeds the 4 MB limit"}), 413

    @app.after_request
    def headers(response):
        response.headers["X-Content-Type-Options"] = "nosniff"
        if "/api/" in request.path:
            response.headers["Cache-Control"] = "no-store"
        return response

    return app


app = create_app()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=int(os.environ.get("PORT", "5062")))
    parser.add_argument("--path-base", default=os.environ.get("EBOOK_PATH_BASE", ""))
    args = parser.parse_args()
    create_app(args.path_base).run(host=args.host, port=args.port, debug=False)


if __name__ == "__main__":
    main()
