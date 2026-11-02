"""User-based collaborative filtering and genre-only KMeans for electronic books.

All evaluation objects are fitted on the training partition. Book metadata is
available for all candidates, but held-out rating values never enter fitting.
"""
from __future__ import annotations
import json
import math
import re
from pathlib import Path
from typing import Any

import numpy as np
from sklearn.cluster import KMeans

ROOT = Path(__file__).resolve().parents[1]
DEFAULTS = {"userId": "u001", "kNeighbors": 8, "nClusters": 6, "alpha": .7,
            "topN": 5, "seed": 42, "testFraction": .2}
LIMITS = {"kNeighbors": [1, 30], "nClusters": [1, 12], "alpha": [0, 1],
          "topN": [1, 30], "seed": [0, 2147483647], "testFraction": [.1, .4],
          "users": [2, 120], "books": [2, 120], "genres": [1, 12], "ratings": [5, 14400]}


class ValidationError(ValueError):
    """An input that can safely be described to a user."""


def _text(value: Any, name: str, maximum: int = 200) -> str:
    if not isinstance(value, str) or not value.strip() or len(value) > maximum:
        raise ValidationError(f"{name}: expected non-empty text up to {maximum} characters")
    return value.strip()


def _identifier(value: Any, name: str) -> str:
    if not isinstance(value, str) or not re.fullmatch(r"[A-Za-z0-9_-]{1,40}", value):
        raise ValidationError(f"{name}: use 1–40 ASCII letters, numbers, underscores or hyphens")
    return value


def validate_data(raw: Any) -> dict:
    if not isinstance(raw, dict) or set(raw) != {"users", "books", "ratings"}:
        raise ValidationError("Dataset must contain exactly users, books and ratings arrays")
    for field, low, high in (("users", 2, 120), ("books", 2, 120), ("ratings", 5, 14400)):
        if not isinstance(raw[field], list) or not low <= len(raw[field]) <= high:
            raise ValidationError(f"{field}: expected {low}–{high} records")
    users, books, ratings = [], [], []
    for row in raw["users"]:
        if not isinstance(row, dict) or set(row) != {"id", "name"}:
            raise ValidationError("Each user requires exactly id and name")
        users.append({"id": _identifier(row["id"], "user.id"), "name": _text(row["name"], "user.name", 100)})
    for row in raw["books"]:
        if not isinstance(row, dict) or set(row) != {"id", "title", "author", "genres"}:
            raise ValidationError("Each book requires exactly id, title, author and genres")
        if not isinstance(row["genres"], list) or not 1 <= len(row["genres"]) <= 12:
            raise ValidationError("book.genres: expected 1–12 genre labels")
        genres = [_text(g, "book.genre", 60) for g in row["genres"]]
        if len(genres) != len(set(genres)):
            raise ValidationError("Repeated genre in a book")
        books.append({"id": _identifier(row["id"], "book.id"), "title": _text(row["title"], "book.title"),
                      "author": _text(row["author"], "book.author"), "genres": genres})
    user_ids, book_ids = {u["id"] for u in users}, {b["id"] for b in books}
    if len(user_ids) != len(users) or len(book_ids) != len(books):
        raise ValidationError("User IDs and book IDs must each be unique")
    if not 1 <= len({g for b in books for g in b["genres"]}) <= 12:
        raise ValidationError("Dataset must contain 1–12 unique genre labels")
    pairs = set()
    for row in raw["ratings"]:
        if not isinstance(row, dict) or set(row) != {"userId", "bookId", "rating"}:
            raise ValidationError("Each rating requires exactly userId, bookId and rating")
        user_id = _identifier(row["userId"], "rating.userId")
        book_id = _identifier(row["bookId"], "rating.bookId")
        if user_id not in user_ids or book_id not in book_ids:
            raise ValidationError("Rating references an unknown reader or book")
        value = row["rating"]
        if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value) or value != int(value) or not 1 <= value <= 5:
            raise ValidationError("Ratings must be integers from 1 to 5")
        pair = (user_id, book_id)
        if pair in pairs:
            raise ValidationError("Duplicate user/book rating")
        pairs.add(pair)
        ratings.append({"userId": pair[0], "bookId": pair[1], "rating": int(value)})
    return {"users": users, "books": books, "ratings": ratings}


def load_data(path: Path | str | None = None) -> dict:
    try:
        return validate_data(json.loads(Path(path or ROOT / "data" / "ebooks.json").read_text(encoding="utf-8-sig")))
    except (OSError, json.JSONDecodeError) as exc:
        raise ValidationError(f"Cannot read dataset JSON: {exc}") from exc


def dataset_summary(data: dict, source: str = "synthetic") -> dict:
    return {"userCount": len(data["users"]), "itemCount": len(data["books"]),
            "ratingCount": len(data["ratings"]), "genres": sorted({g for b in data["books"] for g in b["genres"]}),
            "source": source, "density": len(data["ratings"]) / (len(data["users"]) * len(data["books"]))}


def validate_parameters(payload: Any, data: dict) -> dict:
    if not isinstance(payload, dict):
        raise ValidationError("Request body must be a JSON object")
    allowed = set(DEFAULTS) | {"customData", "neighbors"}
    unknown = set(payload) - allowed
    if unknown:
        raise ValidationError(f"Unknown parameters: {', '.join(sorted(unknown))}")
    params = dict(DEFAULTS)
    params.update({key: value for key, value in payload.items() if key in DEFAULTS})
    if "neighbors" in payload and "kNeighbors" not in payload:
        params["kNeighbors"] = payload["neighbors"]
    if not isinstance(params["userId"], str) or params["userId"] not in {u["id"] for u in data["users"]}:
        raise ValidationError("Unknown userId")
    for key in ("kNeighbors", "nClusters", "topN", "seed"):
        value = params[key]
        low, high = LIMITS[key]
        if isinstance(value, bool) or not isinstance(value, int) or not low <= value <= high:
            raise ValidationError(f"{key}: expected integer {low}–{high}")
    for key in ("alpha", "testFraction"):
        value = params[key]
        low, high = LIMITS[key]
        if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value) or not low <= value <= high:
            raise ValidationError(f"{key}: expected number {low}–{high}")
        params[key] = float(value)
    unique_vectors = len({tuple(sorted(b["genres"])) for b in data["books"]})
    if params["nClusters"] > min(len(data["books"]), unique_vectors):
        raise ValidationError(f"nClusters cannot exceed the {unique_vectors} distinct genre vectors")
    return params


def genre_features(books: list[dict]) -> tuple[list[str], np.ndarray]:
    genres = sorted({g for b in books for g in b["genres"]})
    matrix = np.array([[float(g in b["genres"]) for g in genres] for b in books])
    return genres, matrix


class Recommender:
    def __init__(self, data: dict, k_neighbors: int = 8, n_clusters: int = 6, alpha: float = .7):
        self.data, self.k_neighbors, self.alpha = data, k_neighbors, alpha
        self.users, self.books = data["users"], data["books"]
        self.ui = {u["id"]: i for i, u in enumerate(self.users)}
        self.bi = {b["id"]: i for i, b in enumerate(self.books)}
        self.ratings = np.full((len(self.users), len(self.books)), np.nan)
        for row in data["ratings"]:
            self.ratings[self.ui[row["userId"]], self.bi[row["bookId"]]] = row["rating"]
        self.observed = np.isfinite(self.ratings)
        self.global_mean = float(np.mean(self.ratings[self.observed])) if self.observed.any() else 3.0
        sums = np.nansum(self.ratings, axis=1)
        counts = self.observed.sum(axis=1)
        self.user_means = np.divide(sums, counts, out=np.full(len(self.users), self.global_mean), where=counts > 0)
        self.item_means = np.divide(np.nansum(self.ratings, axis=0), self.observed.sum(axis=0),
                                    out=np.full(len(self.books), self.global_mean), where=self.observed.sum(axis=0) > 0)
        self.deviations = np.where(self.observed, self.ratings - self.user_means[:, None], 0.0)
        norms = np.linalg.norm(self.deviations, axis=1)
        denominator = norms[:, None] * norms[None, :]
        self.similarities = np.divide(self.deviations @ self.deviations.T, denominator,
                                      out=np.zeros_like(denominator), where=denominator > 0)
        self.co_rated = self.observed.astype(int) @ self.observed.astype(int).T
        self.similarities[self.co_rated < 2] = 0
        np.fill_diagonal(self.similarities, 0)
        self.genres, self.genre_matrix = genre_features(self.books)
        self.kmeans = KMeans(n_clusters=n_clusters, random_state=42, n_init=10).fit(self.genre_matrix)
        self.labels = self.kmeans.labels_
        self.cluster_preferences = np.full((len(self.users), n_clusters), .5)
        self.cluster_counts = np.zeros((len(self.users), n_clusters), dtype=int)
        self.cluster_means = np.full((len(self.users), n_clusters), np.nan)
        for u in range(len(self.users)):
            for c in range(n_clusters):
                values = self.ratings[u, (self.labels == c) & self.observed[u]]
                if len(values):
                    self.cluster_means[u, c] = float(np.mean(values))
                    self.cluster_preferences[u, c] = (float(np.mean(values)) - 1) / 4
                    self.cluster_counts[u, c] = len(values)

    def neighbor_indices(self, user_index: int) -> list[int]:
        values = self.similarities[user_index]
        return sorted([i for i, v in enumerate(values) if v > 1e-12],
                      key=lambda i: (-float(values[i]), self.users[i]["id"]))[:self.k_neighbors]

    def predict(self, user_index: int, book_index: int) -> tuple[float, int]:
        neighbors = [n for n in self.neighbor_indices(user_index) if self.observed[n, book_index]]
        if neighbors:
            weights = self.similarities[user_index, neighbors]
            prediction = self.user_means[user_index] + float(weights @ self.deviations[neighbors, book_index] / weights.sum())
        else:
            prediction = self.item_means[book_index]
        return float(np.clip(prediction, 1, 5)), len(neighbors)

    def recommend(self, user_id: str, top_n: int = 5, mode: str = "hybrid") -> list[dict]:
        if mode not in ("cf", "hybrid", "popularity"):
            raise ValidationError("Unknown recommendation mode")
        u = self.ui[user_id]
        results = []
        for b, book in enumerate(self.books):
            if self.observed[u, b]:
                continue
            prediction, count = self.predict(u, b)
            cf_normalized = (prediction - 1) / 4
            cluster = int(self.labels[b])
            preference = float(self.cluster_preferences[u, cluster])
            score = self.alpha * cf_normalized + (1 - self.alpha) * preference
            rank_score = {"cf": prediction, "hybrid": score, "popularity": float(self.item_means[b])}[mode]
            results.append({"itemId": book["id"], "title": book["title"], "author": book["author"],
                            "genres": book["genres"], "clusterId": cluster, "cfPrediction": prediction,
                            "cfNormalized": cf_normalized, "clusterPreference": preference,
                            "hybridScore": score, "neighborCount": count, "rankScore": rank_score})
        results.sort(key=lambda row: (-row["rankScore"], row["itemId"]))
        return results[:top_n]

    def neighbor_details(self, user_id: str) -> list[dict]:
        u = self.ui[user_id]
        return [{"userId": self.users[n]["id"], "name": self.users[n]["name"],
                 "similarity": float(self.similarities[u, n]), "coRatedCount": int(self.co_rated[u, n]),
                 "ratingCount": int(self.observed[n].sum())} for n in self.neighbor_indices(u)]

    def cluster_details(self) -> list[dict]:
        result = []
        for c, center in enumerate(self.kmeans.cluster_centers_):
            dominant = sorted(range(len(self.genres)), key=lambda i: (-float(center[i]), self.genres[i]))
            names = [self.genres[i] for i in dominant if center[i] >= .25]
            books = [{"itemId": b["id"], "title": b["title"], "genres": b["genres"]}
                     for i, b in enumerate(self.books) if self.labels[i] == c]
            result.append({"clusterId": c, "label": " / ".join(names), "genres": names,
                           "centroid": {g: float(center[i]) for i, g in enumerate(self.genres)},
                           "bookCount": len(books), "books": books})
        return result


def holdout_split(data: dict, seed: int = 42, fraction: float = .2) -> tuple[dict, list[dict]]:
    rng = np.random.default_rng(seed)
    train, test = [], []
    for user in sorted(data["users"], key=lambda u: u["id"]):
        rows = sorted([r for r in data["ratings"] if r["userId"] == user["id"]], key=lambda r: r["bookId"])
        if len(rows) < 2:
            train.extend(rows)
            continue
        count = min(len(rows) - 1, max(1, int(math.floor(len(rows) * fraction))))
        selected = set(int(i) for i in rng.choice(len(rows), size=count, replace=False))
        train.extend(row for i, row in enumerate(rows) if i not in selected)
        test.extend(row for i, row in enumerate(rows) if i in selected)
    return {"users": data["users"], "books": data["books"], "ratings": train}, test


def ranking_metrics(recommended: list[str], relevant: set[str]) -> dict:
    hits = len(set(recommended) & relevant)
    return {"precision": hits / len(recommended) if recommended else 0.0,
            "recall": hits / len(relevant) if relevant else 0.0,
            "hits": hits, "recommendedCount": len(recommended), "relevantCount": len(relevant)}


def evaluate(data: dict, params: dict) -> tuple[dict, dict]:
    train, test = holdout_split(data, params["seed"], params["testFraction"])
    model = Recommender(train, params["kNeighbors"], params["nClusters"], params["alpha"])
    relevant = {u["id"]: {r["bookId"] for r in test if r["userId"] == u["id"] and r["rating"] >= 4} for u in data["users"]}
    eligible = [uid for uid, items in relevant.items() if items]
    modes = {}
    for mode in ("cf", "hybrid", "popularity"):
        rows = [ranking_metrics([r["itemId"] for r in model.recommend(uid, params["topN"], mode)], relevant[uid]) for uid in eligible]
        modes[mode] = {"precision": float(np.mean([r["precision"] for r in rows])) if rows else 0.0,
                       "recall": float(np.mean([r["recall"] for r in rows])) if rows else 0.0,
                       "hits": sum(r["hits"] for r in rows),
                       "recommendedCount": sum(r["recommendedCount"] for r in rows),
                       "relevantCount": sum(r["relevantCount"] for r in rows)}
    train_pairs = {(r["userId"], r["bookId"]) for r in train["ratings"]}
    test_pairs = {(r["userId"], r["bookId"]) for r in test}
    split = {"seed": params["seed"], "testFraction": params["testFraction"],
             "trainRatingCount": len(train["ratings"]), "testRatingCount": len(test),
             "usersWithTest": len({r["userId"] for r in test}), "disjoint": train_pairs.isdisjoint(test_pairs),
             "trainPairs": [list(pair) for pair in sorted(train_pairs)],
             "testPairs": [list(pair) for pair in sorted(test_pairs)]}
    metrics = {"k": params["topN"], "relevanceThreshold": 4, "eligibleUsers": len(eligible),
               "testPositives": sum(len(relevant[uid]) for uid in eligible), "models": modes,
               "averaging": "macro over users with at least one relevant held-out rating",
               "baseline": "training item mean, then training global mean for unrated books",
               "limitation": {"en": "All books unseen in training are candidates. Unjudged books count as non-relevant; sparse held-out labels can underestimate ranking quality. Synthetic data does not establish real-world effectiveness.",
                              "uk": "Кандидати — усі книги без оцінки у train. Неоцінені в test книги вважаються нерелевантними; неповна розмітка може занижувати якість ранжування. Синтетичні дані не доводять ефективності для реальних читачів."}}
    return metrics, split


def analyze(payload: dict | None = None, default_data: dict | None = None) -> dict:
    payload = {} if payload is None else payload
    if not isinstance(payload, dict):
        raise ValidationError("Request body must be a JSON object")
    is_custom = "customData" in payload
    data = validate_data(payload["customData"]) if is_custom else (default_data if default_data is not None else load_data())
    params = validate_parameters(payload, data)
    model = Recommender(data, params["kNeighbors"], params["nClusters"], params["alpha"])
    u = model.ui[params["userId"]]
    clusters = model.cluster_details()
    preferences = [{"clusterId": c["clusterId"], "label": c["label"],
                    "preference": float(model.cluster_preferences[u, c["clusterId"]]),
                    "ratingCount": int(model.cluster_counts[u, c["clusterId"]]),
                    "meanRating": float(model.cluster_means[u, c["clusterId"]]) if np.isfinite(model.cluster_means[u, c["clusterId"]]) else None}
                   for c in clusters]
    metrics, split = evaluate(data, params)
    return {"parameters": params,
            "summary": {"user": model.users[u], "userRatingCount": int(model.observed[u].sum()),
                        "candidateCount": int((~model.observed[u]).sum()), "userMean": float(model.user_means[u]),
                        "dataset": dataset_summary(data, "custom" if is_custom else "synthetic")},
            "recommendations": model.recommend(params["userId"], params["topN"]),
            "neighbors": model.neighbor_details(params["userId"]), "clusters": clusters,
            "userClusterPreferences": preferences, "metrics": metrics, "split": split,
            "notes": {"en": ["Displayed recommendations fit all known ratings and exclude every book already rated by this user.",
                               "Evaluation fits a separate model only on the training partition; all methods use the same split and candidates.",
                               "User-based CF uses mean-centered cosine, at least two co-rated books and positive top-k neighbors. No SVD is used.",
                               "If no selected neighbor rated a candidate, use its training mean, or training global mean if unseen.",
                               "KMeans uses only multi-hot genres with random_state=42 and n_init=10; cluster preference uses training ratings only during evaluation.",
                               "Hybrid score = alpha * (clipped CF prediction - 1) / 4 + (1-alpha) * normalized user cluster mean; neutral cluster preference is 0.5.",
                               "A larger hybrid metric is an observed result, not a guarantee; compare all three methods."],
                      "uk": ["Показані рекомендації побудовано на всіх відомих оцінках; уже оцінені користувачем книги вилучено.",
                               "Для оцінювання створено окрему модель лише на train; усі методи мають однаковий поділ та кандидатів.",
                               "User-based CF: центрована за середнім косинусна подібність, мінімум дві спільно оцінені книги та top-k додатних сусідів. SVD не використовується.",
                               "Якщо жоден вибраний сусід не оцінив кандидата, використано середнє книги у train, а за його відсутності — глобальне середнє train.",
                               "KMeans використовує лише multi-hot жанри, random_state=42, n_init=10; в оцінюванні переваги кластерів залежать лише від train.",
                               "Гібридний бал = alpha * (CF після обмеження 1…5 - 1) / 4 + (1-alpha) * нормоване середнє оцінок кластера; без оцінок перевага = 0.5.",
                               "Поліпшення гібридної моделі не гарантоване: слід порівнювати фактичні метрики всіх трьох методів."]}}
