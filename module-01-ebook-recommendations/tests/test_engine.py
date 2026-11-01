"""Meaningful algorithm, leakage, validation and HTTP checks (stdlib unittest)."""
from __future__ import annotations
import copy
import hashlib
import json
import math
import sys
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from src.engine import (DEFAULTS, Recommender, ValidationError, analyze, evaluate,
                        genre_features, holdout_split, load_data, ranking_metrics,
                        validate_data, validate_parameters)


def toy_data():
    return {"users": [{"id": uid, "name": uid} for uid in ("u1", "u2", "u3")],
            "books": [{"id": bid, "title": bid, "author": "Synthetic", "genres": ["X" if bid in "ace" else "Y"]} for bid in "abcde"],
            "ratings": [{"userId": uid, "bookId": bid, "rating": value}
                        for uid, records in (("u1", {"a": 5, "b": 1, "c": 3}),
                                             ("u2", {"a": 4, "b": 2, "d": 5}),
                                             ("u3", {"a": 5, "b": 1, "d": 1}))
                        for bid, value in records.items()]}


class AlgorithmTests(unittest.TestCase):
    def test_centered_cosine_matches_independent_hand_calculation(self):
        model = Recommender(toy_data(), 2, 2, .7)
        # u1=(2,-2,0,0,0), u2=(1/3,-5/3,0,4/3,0).
        expected = 4 / (math.sqrt(8) * math.sqrt(42 / 9))
        self.assertAlmostEqual(model.similarities[0, 1], expected, places=12)
        self.assertEqual(model.co_rated[0, 1], 2)
        self.assertEqual(model.similarities[0, 0], 0)

    def test_prediction_uses_neighbor_deviations_and_target_mean(self):
        model = Recommender(toy_data(), 2, 2, .7)
        s2 = 4 / (math.sqrt(8) * math.sqrt(42 / 9))
        s3 = 8 / (math.sqrt(8) * math.sqrt(96 / 9))
        expected = 3 + (s2 * (5 - 11 / 3) + s3 * (1 - 7 / 3)) / (s2 + s3)
        prediction, contributors = model.predict(0, model.bi["d"])
        self.assertAlmostEqual(prediction, expected, places=12)
        self.assertEqual(contributors, 2)
        fallback, contributors = model.predict(0, model.bi["e"])
        self.assertEqual(fallback, 3)  # Unrated item -> global mean, all toy ratings average 3.
        self.assertEqual(contributors, 0)

    def test_one_co_rated_item_cannot_form_neighbor(self):
        data = toy_data()
        data["users"].append({"id": "u4", "name": "u4"})
        data["ratings"].extend([{"userId": "u4", "bookId": "a", "rating": 5},
                                {"userId": "u4", "bookId": "e", "rating": 1}])
        model = Recommender(data, 3, 2, .7)
        self.assertEqual(model.co_rated[0, 3], 1)
        self.assertEqual(model.similarities[0, 3], 0)
        self.assertNotIn(3, model.neighbor_indices(0))

    def test_metric_denominators_are_actual_k_and_heldout_relevance(self):
        result = ranking_metrics(["a", "b"], {"b", "d", "e"})
        self.assertEqual(result["hits"], 1)
        self.assertEqual(result["precision"], .5)
        self.assertAlmostEqual(result["recall"], 1 / 3)
        self.assertEqual(result["recommendedCount"], 2)
        self.assertEqual(result["relevantCount"], 3)

    def test_holdout_is_disjoint_reproducible_and_values_cannot_leak(self):
        data = load_data()
        train, test = holdout_split(data, 42, .2)
        train2, test2 = holdout_split(data, 42, .2)
        self.assertEqual(train, train2)
        self.assertEqual(test, test2)
        held_out = {(r["userId"], r["bookId"]) for r in test}
        training = {(r["userId"], r["bookId"]) for r in train["ratings"]}
        self.assertFalse(held_out & training)
        changed = copy.deepcopy(data)
        for row in changed["ratings"]:
            if (row["userId"], row["bookId"]) in held_out:
                row["rating"] = 6 - row["rating"]
        changed_train, _ = holdout_split(changed, 42, .2)
        self.assertEqual(train, changed_train)
        before, after = Recommender(train, 8, 6, .7), Recommender(changed_train, 8, 6, .7)
        np.testing.assert_array_equal(before.similarities, after.similarities)
        np.testing.assert_array_equal(before.cluster_preferences, after.cluster_preferences)
        self.assertEqual(before.recommend("u001"), after.recommend("u001"))
        self.assertEqual(len(train["ratings"]), 576)
        self.assertEqual(len(test), 144)

    def test_clustering_features_depend_only_on_genre_metadata(self):
        data = toy_data()
        changed = copy.deepcopy(data)
        for row in changed["ratings"]:
            row["rating"] = 6 - row["rating"]
        genres, matrix = genre_features(data["books"])
        self.assertEqual(genres, ["X", "Y"])
        np.testing.assert_array_equal(matrix, [[1, 0], [0, 1], [1, 0], [0, 1], [1, 0]])
        before, after = Recommender(data, 2, 2), Recommender(changed, 2, 2)
        np.testing.assert_array_equal(before.labels, after.labels)
        np.testing.assert_array_equal(before.kmeans.cluster_centers_, after.kmeans.cluster_centers_)

    def test_recommendations_exclude_known_items_and_blend_has_correct_endpoints(self):
        data = load_data()
        known = {r["bookId"] for r in data["ratings"] if r["userId"] == "u001"}
        for alpha in (0, 1, .7):
            model = Recommender(data, 8, 6, alpha)
            rows = model.recommend("u001", 60)
            self.assertEqual(len(rows), 40)
            self.assertFalse({r["itemId"] for r in rows} & known)
            for row in rows:
                self.assertAlmostEqual(row["hybridScore"], alpha * row["cfNormalized"] + (1 - alpha) * row["clusterPreference"])
                self.assertGreaterEqual(row["hybridScore"], 0)
                self.assertLessEqual(row["hybridScore"], 1)

    def test_invalid_dataset_and_parameters_are_rejected(self):
        invalid = toy_data()
        invalid["ratings"].append(copy.deepcopy(invalid["ratings"][0]))
        with self.assertRaisesRegex(ValidationError, "Duplicate"):
            validate_data(invalid)
        for value in (True, 0, 6, float("nan"), "5"):
            invalid = toy_data()
            invalid["ratings"][0]["rating"] = value
            with self.assertRaises(ValidationError):
                validate_data(invalid)
        for params in ({"alpha": float("nan")}, {"kNeighbors": True}, {"nClusters": 3}, {"userId": "missing"}):
            with self.assertRaises(ValidationError):
                validate_parameters(params, toy_data())

    def test_synthetic_generator_reproduces_bundled_file_and_manifest_hash(self):
        from scripts.generate_data import generate
        data_file = ROOT / "data" / "ebooks.json"
        manifest = json.loads((ROOT / "data" / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(generate(2026), load_data())
        self.assertEqual(hashlib.sha256(data_file.read_bytes()).hexdigest(), manifest["sha256"])
        self.assertEqual(manifest["source"], "synthetic")


class HttpTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from src.app import create_app
        cls.client = create_app("/apps/ebook-recommendations").test_client()
        cls.base = "/apps/ebook-recommendations"

    def test_prefixed_api_and_custom_edits_remain_isolated(self):
        response = self.client.get(self.base + "/api/config")
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["defaults"]["seed"], 42)
        original = self.client.get(self.base + "/api/data").json
        edited = copy.deepcopy(original)
        edited["ratings"][0]["rating"] = 6 - edited["ratings"][0]["rating"]
        response = self.client.post(self.base + "/api/analyze", json={"customData": edited})
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["summary"]["dataset"]["source"], "custom")
        self.assertEqual(self.client.get(self.base + "/api/data").json, original)
        self.assertTrue(response.json["split"]["disjoint"])
        self.assertEqual(response.json["metrics"]["models"]["hybrid"]["recommendedCount"], response.json["metrics"]["eligibleUsers"] * 5)

    def test_json_validation_errors_and_default_result_serialize(self):
        response = self.client.post(self.base + "/api/analyze", json={"alpha": 2})
        self.assertEqual(response.status_code, 400)
        self.assertEqual(response.json["error"], "validation_error")
        self.assertEqual(self.client.post(self.base + "/api/analyze", json=[]).status_code, 400)
        self.assertEqual(self.client.post(self.base + "/api/analyze", data="broken", content_type="application/json").status_code, 400)
        response = self.client.post(self.base + "/api/analyze", json={})
        self.assertEqual(response.status_code, 200)
        self.assertEqual(len(response.json["recommendations"]), 5)
        self.assertEqual(response.json["metrics"]["models"]["hybrid"]["hits"], 25)

    def test_nested_rating_identifiers_are_http_400_not_server_errors(self):
        for field, value in (("userId", []), ("userId", {}), ("bookId", []), ("bookId", {})):
            data = toy_data()
            data["ratings"][0][field] = value
            response = self.client.post(self.base + "/api/analyze", json={"customData": data, "userId": "u1", "nClusters": 2})
            self.assertEqual(response.status_code, 400)
            self.assertEqual(response.json["error"], "validation_error")


if __name__ == "__main__":
    unittest.main(verbosity=2)
