"""Transparent memory-based collaborative filtering; no fitting on test ratings."""
from __future__ import annotations

from dataclasses import dataclass
from math import isfinite
from typing import Any

import numpy as np
from sklearn.metrics import mean_squared_error
from sklearn.metrics.pairwise import cosine_similarity
from sklearn.model_selection import train_test_split

MAX_USERS = MAX_ITEMS = 120
MAX_RATINGS = MAX_USERS * MAX_ITEMS


class InputError(ValueError):
    pass


def integer(value: Any, name: str, low: int, high: int) -> int:
    if isinstance(value, bool) or not isinstance(value, int) or not low <= value <= high:
        raise InputError(f"{name} must be an integer from {low} to {high}.")
    return value


def numeric(value: Any, name: str, low: float, high: float) -> float:
    if isinstance(value, bool) or not isinstance(value, (int, float)) or not isfinite(value) or not low <= value <= high:
        raise InputError(f"{name} must be a finite number from {low} to {high}.")
    return float(value)


def safe_text(value: Any, name: str, maximum: int = 512) -> str:
    if not isinstance(value, str) or not value.strip() or len(value) > maximum:
        raise InputError(f"{name} must be nonempty text of at most {maximum} characters.")
    return value.strip()


def validate_data(raw: Any) -> dict:
    if not isinstance(raw, dict):
        raise InputError("customData must be an object.")
    lower = numeric(raw.get("ratingMin", 1), "ratingMin", 0.01, 100)
    upper = numeric(raw.get("ratingMax", 10), "ratingMax", lower + 0.01, 100)
    users, items, ratings = raw.get("users"), raw.get("items"), raw.get("ratings")
    if not isinstance(users, list) or not 2 <= len(users) <= MAX_USERS:
        raise InputError(f"Provide 2–{MAX_USERS} users.")
    if not isinstance(items, list) or not 2 <= len(items) <= MAX_ITEMS:
        raise InputError(f"Provide 2–{MAX_ITEMS} items.")
    clean_users, clean_items = [], []
    for index, user in enumerate(users):
        if not isinstance(user, dict):
            raise InputError("Every user must be an object.")
        uid = safe_text(user.get("id"), "user.id", 100)
        clean_users.append({"id": uid, "label": safe_text(user.get("label", uid), "user.label")})
    for item in items:
        if not isinstance(item, dict):
            raise InputError("Every item must be an object.")
        iid = safe_text(item.get("id"), "item.id", 100)
        clean = {"id": iid, "title": safe_text(item.get("title", iid), "item.title")}
        for key in ("author", "year", "isbn", "genres", "sourceId"):
            if key in item:
                if not isinstance(item[key], (str, int)) or isinstance(item[key], bool):
                    raise InputError(f"item.{key} must be text or an integer.")
                clean[key] = str(item[key])[:512]
        clean_items.append(clean)
    user_ids = [row["id"] for row in clean_users]
    item_ids = [row["id"] for row in clean_items]
    if len(set(user_ids)) != len(user_ids) or len(set(item_ids)) != len(item_ids):
        raise InputError("User IDs and item IDs must be unique within their lists.")
    if not isinstance(ratings, list) or not 5 <= len(ratings) <= MAX_RATINGS:
        raise InputError(f"Provide 5–{MAX_RATINGS} observed ratings.")
    user_set, item_set, seen, clean_ratings = set(user_ids), set(item_ids), set(), []
    for rating in ratings:
        if not isinstance(rating, dict):
            raise InputError("Each rating must be an object.")
        uid, iid = rating.get("userId"), rating.get("itemId")
        if not isinstance(uid, str) or not isinstance(iid, str) or uid not in user_set or iid not in item_set:
            raise InputError("A rating refers to an unknown user or item ID.")
        key = (uid, iid)
        if key in seen:
            raise InputError("Duplicate user–item rating; retain one explicit rating per pair.")
        seen.add(key)
        clean_ratings.append({"userId": uid, "itemId": iid,
                              "rating": numeric(rating.get("rating"), "rating", lower, upper)})
    for user in clean_users:
        user["ratingsCount"] = sum(r["userId"] == user["id"] for r in clean_ratings)
    for item in clean_items:
        item["ratingsCount"] = sum(r["itemId"] == item["id"] for r in clean_ratings)
    return {"id": str(raw.get("id", "custom"))[:100], "name": str(raw.get("name", "Custom data"))[:512],
            "ratingMin": lower, "ratingMax": upper, "users": clean_users, "items": clean_items,
            "ratings": clean_ratings, "provenance": raw.get("provenance", {})}


def matrix_from(data: dict, ratings: list | None = None) -> np.ndarray:
    ui = {u["id"]: index for index, u in enumerate(data["users"])}
    ii = {item["id"]: index for index, item in enumerate(data["items"])}
    result = np.zeros((len(ui), len(ii)), dtype=float)
    for row in data["ratings"] if ratings is None else ratings:
        result[ui[row["userId"]], ii[row["itemId"]]] = row["rating"]
    return result


def visible_matrix(matrix: np.ndarray, missing: bool = False) -> list:
    return [[None if missing and value == 0 else round(float(value), 6) for value in row] for row in matrix]


def similarity(matrix: np.ndarray) -> np.ndarray:
    result = np.clip(cosine_similarity(matrix), 0, 1)
    np.fill_diagonal(result, 0)
    return result


def validate_similarity(raw: Any, size: int, name: str) -> np.ndarray:
    if not isinstance(raw, list) or len(raw) != size or any(not isinstance(row, list) or len(row) != size for row in raw):
        raise InputError(f"{name} must be a {size}×{size} matrix in the displayed ID order.")
    matrix = np.array([[numeric(v, name, 0, 1) for v in row] for row in raw])
    if not np.allclose(matrix, matrix.T, atol=1e-8, rtol=0):
        raise InputError(f"{name} must be symmetric.")
    if not np.all((np.diag(matrix) == 0) | (np.diag(matrix) == 1)):
        raise InputError(f"{name} diagonal must contain zero or one.")
    np.fill_diagonal(matrix, 0)  # self-neighbors never contribute
    return matrix


@dataclass
class Model:
    ratings: np.ndarray
    lower: float
    upper: float
    k: int = 10
    user_similarity: np.ndarray | None = None
    item_similarity: np.ndarray | None = None

    def __post_init__(self):
        self.mask = self.ratings > 0
        count = self.mask.sum(axis=1)
        item_count = self.mask.sum(axis=0)
        self.global_mean = float(self.ratings[self.mask].mean()) if self.mask.any() else (self.lower + self.upper) / 2
        self.user_means = np.divide(self.ratings.sum(axis=1), count, out=np.full(len(count), self.global_mean), where=count > 0)
        self.item_means = np.divide(self.ratings.sum(axis=0), item_count, out=np.full(len(item_count), self.global_mean), where=item_count > 0)
        self.user_similarity = similarity(self.ratings) if self.user_similarity is None else self.user_similarity
        self.item_similarity = similarity(self.ratings.T) if self.item_similarity is None else self.item_similarity

    def predict(self, user: int, item: int, method: str, explain: bool = False) -> tuple[float, bool, list]:
        if method == "user":
            weights = self.user_similarity[user]
            candidates = np.flatnonzero((weights > 1e-12) & self.mask[:, item])
            candidates = candidates[candidates != user]
        elif method == "item":
            weights = self.item_similarity[item]
            candidates = np.flatnonzero((weights > 1e-12) & self.mask[user])
            candidates = candidates[candidates != item]
        else:
            raise InputError("Unknown prediction method.")
        # Stable index order breaks equal-similarity ties deterministically.
        selected = sorted(candidates.tolist(), key=lambda i: (-float(weights[i]), i))[:self.k]
        denominator = float(sum(abs(weights[index]) for index in selected))
        if denominator <= 1e-12:
            # A user with no observed rating uses item mean, then global mean.
            fallback = self.user_means[user] if self.mask[user].any() else self.item_means[item]
            return float(np.clip(fallback, self.lower, self.upper)), True, []
        contributions, details = [], []
        for index in selected:
            observed = self.ratings[index, item] if method == "user" else self.ratings[user, index]
            adjusted = observed - self.user_means[index] if method == "user" else observed
            contribution = float(weights[index] * adjusted / denominator)
            contributions.append(contribution)
            if explain:
                details.append({"index": index, "similarity": round(float(weights[index]), 8),
                                "rating": float(observed), "contribution": round(contribution, 8)})
        prediction = (float(self.user_means[user]) if method == "user" else 0) + sum(contributions)
        return float(np.clip(prediction, self.lower, self.upper)), False, details

    def predict_all(self, method: str) -> np.ndarray:
        result = np.zeros(self.ratings.shape)
        for u in range(self.ratings.shape[0]):
            for i in range(self.ratings.shape[1]):
                result[u, i] = self.predict(u, i, method)[0]
        return result


def analyze(data: dict, request: dict) -> dict:
    k = integer(request.get("k", 10), "k", 1, 100)
    top_n = integer(request.get("topN", 5), "topN", 1, 20)
    seed = integer(request.get("seed", 42), "seed", 0, 2**31 - 1)
    fraction = numeric(request.get("testFraction", .2), "testFraction", .1, .4)
    user_ids = [u["id"] for u in data["users"]]
    item_ids = [i["id"] for i in data["items"]]
    user_id, item_id = request.get("userId", user_ids[0]), request.get("itemId", item_ids[0])
    if user_id not in user_ids or item_id not in item_ids:
        raise InputError("Choose an existing userId and itemId.")
    full = matrix_from(data)
    train_rows, test_rows = train_test_split(data["ratings"], test_size=fraction, random_state=seed)
    train, test = matrix_from(data, train_rows), matrix_from(data, test_rows)
    training_model = Model(train, data["ratingMin"], data["ratingMax"], k)
    predictions = {method: training_model.predict_all(method) for method in ("user", "item")}
    ui, ii = {u: j for j, u in enumerate(user_ids)}, {v: j for j, v in enumerate(item_ids)}
    details, metrics = [], {}
    test_positions = [(ui[row["userId"]], ii[row["itemId"]]) for row in test_rows]
    actual = [row["rating"] for row in test_rows]
    for row, (u, i) in zip(test_rows, test_positions):
        record = dict(row, actual=row["rating"])
        for method in ("user", "item"):
            value, fallback, _ = training_model.predict(u, i, method)
            record[method + "Prediction"] = round(value, 8)
            record[method + "Fallback"] = fallback
        record.pop("rating")
        details.append(record)
    for method in ("user", "item"):
        values = [row[method + "Prediction"] for row in details]
        covered = [row for row in details if not row[method + "Fallback"]]
        metrics[method] = {"rmse": float(np.sqrt(mean_squared_error(actual, values))),
                           "coverage": len(covered) / len(details), "covered": len(covered),
                           "testCount": len(details), "fallbackCount": len(details) - len(covered),
                           "coveredRmse": float(np.sqrt(mean_squared_error([r["actual"] for r in covered], [r[method + "Prediction"] for r in covered]))) if covered else None}
    metrics["baseline"] = {"rmse": float(np.sqrt(mean_squared_error(actual, [training_model.global_mean] * len(actual)))),
                           "trainMean": training_model.global_mean}
    override_user = validate_similarity(request["userSimilarity"], len(user_ids), "userSimilarity") if "userSimilarity" in request else None
    override_item = validate_similarity(request["itemSimilarity"], len(item_ids), "itemSimilarity") if "itemSimilarity" in request else None
    complete_model = Model(full, data["ratingMin"], data["ratingMax"], k, override_user, override_item)
    user, selected_item = ui[user_id], ii[item_id]
    recommendations = {}
    for method in ("user", "item"):
        rows = []
        for item in range(len(item_ids)):
            if full[user, item] > 0:
                continue
            score, fallback, neighbors = complete_model.predict(user, item, method, explain=True)
            for neighbor in neighbors:
                index = neighbor.pop("index")
                entity = data["users"][index] if method == "user" else data["items"][index]
                neighbor.update({"id": entity["id"], "label": entity.get("label", entity.get("title"))})
            rows.append({"itemId": item_ids[item], "title": data["items"][item]["title"],
                         "score": round(score, 8), "neighborCount": len(neighbors), "fallback": fallback, "neighbors": neighbors})
        recommendations[method] = sorted(rows, key=lambda row: (-row["score"], row["itemId"]))[:top_n]
    def related(entities, weights, selected):
        order = sorted((j for j in range(len(entities)) if j != selected and weights[j] > 1e-12), key=lambda j: (-weights[j], j))[:top_n]
        return [dict(entities[j], similarity=round(float(weights[j]), 8)) for j in order]
    return {"dataset": {key: data[key] for key in ("id", "name", "ratingMin", "ratingMax")},
            "parameters": {"dataset": data["id"], "userId": user_id, "itemId": item_id, "k": k, "topN": top_n, "seed": seed, "testFraction": fraction},
            "summary": {"users": len(user_ids), "items": len(item_ids), "ratings": len(data["ratings"]), "density": len(data["ratings"]) / full.size,
                        "trainRatings": len(train_rows), "testRatings": len(test_rows)},
            "metrics": metrics, "recommendations": recommendations,
            "similarUsers": related(data["users"], complete_model.user_similarity[user], user),
            "similarItems": related(data["items"], complete_model.item_similarity[selected_item], selected_item),
            "similarities": {"user": {"labels": user_ids, "values": visible_matrix(complete_model.user_similarity), "overridden": override_user is not None},
                             "item": {"labels": item_ids, "values": visible_matrix(complete_model.item_similarity), "overridden": override_item is not None}},
            "evaluationSimilarities": {"basis": "training split only; no custom overrides",
                                       "user": {"labels": user_ids, "values": visible_matrix(training_model.user_similarity), "overridden": False},
                                       "item": {"labels": item_ids, "values": visible_matrix(training_model.item_similarity), "overridden": False}},
            "matrices": {"userIds": user_ids, "itemIds": item_ids, "train": visible_matrix(train, True), "test": visible_matrix(test, True),
                         "userPredictions": visible_matrix(predictions["user"]), "itemPredictions": visible_matrix(predictions["item"])},
            "testPredictions": details,
            "notes": {"en": ["RMSE includes every held-out rating, including clearly counted fallback predictions. Coverage is the fraction supported by neighbors.",
                              "Evaluation uses only the training split. Similarity overrides affect full-data recommendations, never the holdout metrics.",
                              "Recommendations are built from all supplied ratings and exclude every item already rated by the selected user.",
                              "Zero is storage for an unknown rating; means and metrics use observed entries only. Similarity is cosine similarity, not cosine distance."],
                      "uk": ["RMSE враховує кожну відкладену оцінку, включно з окремо підрахованими резервними прогнозами. Покриття — частка прогнозів із сусідами.",
                             "Оцінювання використовує лише навчальну частину. Задані матриці впливають на рекомендації за всіма даними, але не на контрольні метрики.",
                             "Рекомендації сформовано за всіма наданими оцінками; вже оцінені користувачем об’єкти виключено.",
                             "Нуль зберігає невідому оцінку; середні й метрики враховують лише відомі значення. Використано косинусну схожість, а не відстань."]}}
