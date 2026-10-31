"""Truncated SVD on an explicitly prepared matrix; evaluation never fits test ratings."""
from __future__ import annotations
from math import isfinite
from typing import Any
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.linalg import svds, ArpackNoConvergence
from sklearn.model_selection import train_test_split
MAX_USERS = MAX_ITEMS = 120
MAX_RATINGS = MAX_USERS * MAX_ITEMS
MAX_K = 30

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


def decompose(matrix: np.ndarray, mode: str, k: int, seed: int, basis: str) -> dict:
    mask = matrix > 0
    global_mean = float(matrix[mask].mean()) if mask.any() else 0.0
    counts = mask.sum(axis=1)
    means = np.divide(matrix.sum(axis=1), counts,
                      out=np.full(matrix.shape[0], global_mean), where=counts > 0)
    prepared = np.where(mask, matrix - means[:, None], 0.0) if mode == "centered" else matrix.copy()
    norm = float(np.linalg.norm(prepared, "fro"))
    if norm < 1e-14:
        u, s, vt = np.eye(matrix.shape[0], k), np.zeros(k), np.eye(matrix.shape[1], k).T
        solver = "analytic-zero"
    else:
        try:
            u, s, vt = svds(csr_matrix(prepared), k=k, which="LM", rng=np.random.default_rng(seed),
                            tol=1e-10, maxiter=4000)
        except ArpackNoConvergence as error:
            raise InputError("SVD did not converge; choose a smaller k or different seed.") from error
        order = np.argsort(s)[::-1]
        u, s, vt = u[:, order], s[order], vt[order]
        for component in range(k):
            pivot = int(np.argmax(np.abs(u[:, component])))
            if u[pivot, component] < 0:
                u[:, component] *= -1
                vt[component] *= -1
        solver = "scipy.sparse.linalg.svds / ARPACK"
    reconstruction = (u * s) @ vt
    predictions = reconstruction + means[:, None] if mode == "centered" else reconstruction
    error = float(np.linalg.norm(prepared - reconstruction, "fro"))
    return {"basis": basis, "preprocessing": mode, "k": k, "solver": solver,
            "U": u, "Sigma": np.diag(s), "Vt": vt, "singularValues": s,
            "prepared": prepared, "reconstructed": reconstruction, "predictions": predictions,
            "rowMeans": means,
            "diagnostics": {"relativeFrobeniusError": error/norm if norm else 0.0,
                "frobeniusError": error, "preparedNorm": norm,
                "energyCaptured": min(1.0, float(np.sum(s*s))/(norm*norm)) if norm else 0.0,
                "uOrthogonalityError": float(np.linalg.norm(u.T @ u - np.eye(k), "fro")),
                "vOrthogonalityError": float(np.linalg.norm(vt @ vt.T - np.eye(k), "fro")),
                "rankBound": k, "finalRankBound": min(min(matrix.shape), k + (mode == "centered"))}}


def serial_model(model: dict) -> dict:
    return {key: np.round(value, 10).tolist() if isinstance(value, np.ndarray) else value
            for key, value in model.items()}


def errors(actual: np.ndarray, predicted: np.ndarray, lower: float, upper: float) -> dict:
    clipped = np.clip(predicted, lower, upper)
    return {"rmse": float(np.sqrt(np.mean((actual-predicted)**2))),
            "mae": float(np.mean(np.abs(actual-predicted))),
            "clippedRmse": float(np.sqrt(np.mean((actual-clipped)**2))),
            "clippedMae": float(np.mean(np.abs(actual-clipped))), "testCount": int(actual.size)}


def analyze(data: dict, request: dict) -> dict:
    users, items = data["users"], data["items"]
    k = integer(request.get("k", 10), "k", 1, min(MAX_K, len(users)-1, len(items)-1))
    seed = integer(request.get("seed", 42), "seed", 0, 2**31-1)
    top_n = integer(request.get("topN", 5), "topN", 1, 20)
    fraction = numeric(request.get("testFraction", .2), "testFraction", .1, .4)
    mode = request.get("preprocessing", "centered")
    if mode not in ("zero", "centered"):
        raise InputError("preprocessing must be zero or centered.")
    user_ids, item_ids = [u["id"] for u in users], [i["id"] for i in items]
    user_id = request.get("userId", user_ids[0])
    if not isinstance(user_id, str) or user_id not in user_ids:
        raise InputError("Choose an existing userId.")
    full = matrix_from(data)
    train_rows, test_rows = train_test_split(data["ratings"], test_size=fraction, random_state=seed)
    train, test = matrix_from(data, train_rows), matrix_from(data, test_rows)
    ui, ii = {v: j for j, v in enumerate(user_ids)}, {v: j for j, v in enumerate(item_ids)}
    positions = [(ui[r["userId"]], ii[r["itemId"]]) for r in test_rows]
    actual = np.array([r["rating"] for r in test_rows])
    trained, metric = {}, {}
    for option in ("zero", "centered"):
        trained[option] = decompose(train, option, k, seed, "training split only")
        prediction = np.array([trained[option]["predictions"][u, i] for u, i in positions])
        metric[option] = errors(actual, prediction, data["ratingMin"], data["ratingMax"])
    mean = float(train[train > 0].mean())
    metric["baseline"] = {"rmse": float(np.sqrt(np.mean((actual-mean)**2))),
                          "mae": float(np.mean(np.abs(actual-mean))), "trainMean": mean}
    complete = decompose(full, mode, k, seed, "all supplied ratings")
    user = ui[user_id]
    recs = []
    for index, item in enumerate(items):
        if full[user, index] > 0:
            continue
        raw = float(complete["predictions"][user, index])
        components = [{"component": c+1, "userFactor": float(complete["U"][user, c]),
                       "singularValue": float(complete["singularValues"][c]),
                       "itemFactor": float(complete["Vt"][c, index]),
                       "contribution": float(complete["U"][user,c]*complete["singularValues"][c]*complete["Vt"][c,index])}
                      for c in range(k)]
        recs.append({"itemId": item["id"], "title": item["title"], "author": item.get("author", ""),
                     "rawScore": raw, "score": float(np.clip(raw, data["ratingMin"], data["ratingMax"])),
                     "meanOffset": float(complete["rowMeans"][user]) if mode == "centered" else 0.0,
                     "components": components})
    recs.sort(key=lambda row: (-row["rawScore"], row["itemId"]))
    test_predictions = []
    for row, (u, i) in zip(test_rows, positions):
        entry = {"userId": row["userId"], "itemId": row["itemId"], "actual": row["rating"]}
        for option in ("zero", "centered"):
            value = float(trained[option]["predictions"][u,i])
            entry[option+"Prediction"] = value
            entry[option+"Clipped"] = float(np.clip(value, data["ratingMin"], data["ratingMax"]))
        test_predictions.append(entry)
    return {"dataset": {key: data[key] for key in ("id", "name", "ratingMin", "ratingMax")},
            "parameters": {"dataset": data["id"], "userId": user_id, "k": k, "seed": seed,
                           "topN": top_n, "testFraction": fraction, "preprocessing": mode},
            "summary": {"users": len(users), "items": len(items), "ratings": len(data["ratings"]),
                        "density": len(data["ratings"])/full.size, "trainRatings": len(train_rows), "testRatings": len(test_rows)},
            "metrics": metric, "fullModel": serial_model(complete), "trainingModel": serial_model(trained[mode]),
            "userIds": user_ids, "itemIds": item_ids,
            "trainingRatings": visible_matrix(train, True), "testRatings": visible_matrix(test, True),
            "testPredictions": test_predictions, "recommendations": recs[:top_n],
            "notes": {"en": ["Primary RMSE uses raw reconstructed predictions; clipped RMSE is reported separately.",
                "Both modes use the same held-out pairs. Training means and SVD use training ratings only.",
                "Full-data factors are used for recommendations; already rated items are excluded and ranking uses raw predictions.",
                "SVD approximates the prepared filled matrix, not an observed-only Funk/SGD loss. Zero is a missing-value assumption, not an observed rating.",
                "In centered mode the factors reconstruct residuals; adding user means can increase the final rank bound to k+1.",
                "Singular vector signs and bases for repeated singular values are not unique. Latent components have no automatic genre labels."],
                "uk": ["Основний RMSE використовує початкові відновлені прогнози; RMSE після обмеження шкалою показано окремо.",
                "Обидва режими мають однакові тестові пари. Середні й SVD для оцінювання використовують лише навчальні оцінки.",
                "Рекомендації використовують фактори за всіма даними; вже оцінені об’єкти виключені, порядок визначено початковим прогнозом.",
                "SVD наближує підготовлену заповнену матрицю, а не функцію втрат Funk/SGD лише на відомих оцінках. Нуль — припущення для пропуску, а не відома оцінка.",
                "У центрованому режимі фактори відновлюють залишки; додавання середніх може збільшити межу рангу остаточного прогнозу до k+1.",
                "Знаки сингулярних векторів і базиси для повторних сингулярних чисел не єдині. Компоненти не мають автоматичних назв жанрів."]}}
