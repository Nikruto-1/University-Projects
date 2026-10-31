"""Independent arithmetic checks plus held-out-data and request-boundary checks."""
from __future__ import annotations
from copy import deepcopy
import json
from math import sqrt
from pathlib import Path
import sys
import unittest

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "src"))
from engine import InputError, Model, analyze, matrix_from, validate_data, validate_similarity
from app import app, load_data


class Arithmetic(unittest.TestCase):
    def test_independent_user_and_item_weighted_predictions(self):
        ratings = np.array([[5., 3., 0.], [4., 0., 2.], [0., 1., 5.]])
        model = Model(ratings, 1, 5, k=2)
        user_01, user_02 = 20/sqrt(34*20), 3/sqrt(34*26)
        expected_user = 4 + (-user_01 + 2*user_02)/(user_01+user_02)
        item_20, item_21 = 8/sqrt(29*41), 5/sqrt(29*10)
        expected_item = (5*item_20 + 3*item_21)/(item_20+item_21)
        self.assertAlmostEqual(model.predict(0, 2, "user")[0], expected_user, places=12)
        self.assertAlmostEqual(model.predict(0, 2, "item")[0], expected_item, places=12)
        self.assertEqual(model.user_means.tolist(), [4, 3, 3])
        self.assertTrue(np.all(np.diag(model.user_similarity) == 0))
        self.assertTrue(np.all(np.diag(model.item_similarity) == 0))
        self.assertAlmostEqual(Model(ratings, 1, 5, k=1).predict(0, 2, "user")[0], 3)
        self.assertAlmostEqual(Model(ratings, 1, 5, k=1).predict(0, 2, "item")[0], 3)

    def test_masked_means_and_cold_start_fallback(self):
        model = Model(np.array([[5., 0., 0.], [0., 4., 0.], [0., 0., 0.]]), 1, 5)
        self.assertEqual(model.user_means.tolist(), [5, 4, 4.5])
        self.assertEqual(model.predict(0, 2, "user")[:2], (5, True))
        self.assertEqual(model.predict(2, 0, "item")[:2], (5, True))
        self.assertEqual(model.predict(2, 2, "user")[:2], (4.5, True))

    def test_similarity_override_rejects_invalid_entries(self):
        for values in ([[0, 1], [0, 0]], [[.5, 0], [0, 0]], [[0, float("nan")], [float("nan"), 0]], [[0, 2], [2, 0]], [[0]]):
            with self.assertRaises(InputError):
                validate_similarity(values, 2, "matrix")
        self.assertEqual(validate_similarity([[1, .4], [.4, 1]], 2, "matrix").tolist(), [[0, .4], [.4, 0]])


class RealData(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = load_data("books")
        cls.request = {"dataset": "books", "userId": "U001", "itemId": "B001", "seed": 42, "k": 10, "topN": 5, "testFraction": .2}
        cls.result = analyze(cls.data, cls.request)

    def test_real_source_and_rating_domain(self):
        self.assertEqual(len(self.data["ratings"]), 1822)
        self.assertFalse(self.data["provenance"]["syntheticRatings"])
        self.assertEqual(self.data["provenance"]["sourceRecordCounts"]["ratings"], 1149780)
        self.assertTrue(all(1 <= r["rating"] <= 10 for r in self.data["ratings"]))
        self.assertTrue(all("Age" not in u and "Location" not in u for u in self.data["users"]))
        self.assertEqual(len(self.data["provenance"]["archiveSha256"]), 64)

    def test_metrics_match_independent_rmse_and_partition(self):
        result = self.result
        self.assertEqual(result["summary"]["trainRatings"], 1457)
        self.assertEqual(result["summary"]["testRatings"], 365)
        train, test = result["matrices"]["train"], result["matrices"]["test"]
        for u, row in enumerate(train):
            for i, value in enumerate(row):
                self.assertFalse(value is not None and test[u][i] is not None)
        for method in ("user", "item"):
            manual = sqrt(sum((r["actual"]-r[method+"Prediction"])**2 for r in result["testPredictions"])/len(result["testPredictions"]))
            self.assertAlmostEqual(manual, result["metrics"][method]["rmse"], places=12)
            self.assertEqual(result["metrics"][method]["testCount"], 365)
            known = {r["itemId"] for r in self.data["ratings"] if r["userId"] == "U001"}
            for row in result["recommendations"][method]:
                self.assertNotIn(row["itemId"], known)
                self.assertTrue(1 <= row["score"] <= 10)
        json.dumps(result, allow_nan=False)

    def test_no_test_rating_leakage_into_predictions(self):
        changed = deepcopy(self.data)
        held_out = self.result["testPredictions"][0]
        for rating in changed["ratings"]:
            if rating["userId"] == held_out["userId"] and rating["itemId"] == held_out["itemId"]:
                rating["rating"] = 1 if rating["rating"] != 1 else 10
                break
        other = analyze(changed, self.request)
        self.assertEqual(self.result["matrices"]["userPredictions"], other["matrices"]["userPredictions"])
        self.assertEqual(self.result["matrices"]["itemPredictions"], other["matrices"]["itemPredictions"])
        self.assertEqual(self.result["evaluationSimilarities"], other["evaluationSimilarities"])

    def test_overrides_are_exploration_only_and_repeatable(self):
        request = dict(self.request, userSimilarity=np.zeros((120, 120)).tolist())
        altered = analyze(self.data, request)
        self.assertEqual(altered["metrics"], self.result["metrics"])
        self.assertTrue(altered["similarities"]["user"]["overridden"])
        self.assertTrue(all(r["fallback"] for r in altered["recommendations"]["user"]))
        repeated = analyze(self.data, self.request)
        self.assertEqual(self.result, repeated)


class API(unittest.TestCase):
    def setUp(self):
        self.client = app.test_client()

    def test_config_data_and_examples(self):
        for path in ("/api/config", "/api/data?dataset=books", "/api/data?dataset=movies", "/api/examples"):
            response = self.client.get(path)
            self.assertEqual(response.status_code, 200, path)
            self.assertIsInstance(response.json, dict)
        movies = self.client.get("/api/data?dataset=movies").json
        self.assertEqual(movies["summary"]["ratings"], 8858)
        self.assertEqual(movies["ratingMin"], .5)

    def test_bad_request_boundaries(self):
        cases = [[], None, {"dataset": []}, {"dataset": "unknown"}, {"k": True}, {"k": 101}, {"seed": -1}, {"testFraction": .9}, {"userId": "absent"}, {"customData": []}, {"userSimilarity": [[0]]}, {"customData": {}}]
        for body in cases:
            response = self.client.post("/api/analyze", data=json.dumps(body), content_type="application/json")
            self.assertEqual(response.status_code, 400, body)
            self.assertIn("error", response.json)
        self.assertEqual(self.client.post("/api/analyze", data="broken", content_type="application/json").status_code, 400)
        self.assertEqual(self.client.get("/api/data?dataset=unknown").status_code, 400)

    def test_custom_data_works_and_is_not_persisted(self):
        custom = {"ratingMin": 1, "ratingMax": 5,
                  "users": [{"id": "a"}, {"id": "b"}, {"id": "c"}],
                  "items": [{"id": "x"}, {"id": "y"}, {"id": "z"}],
                  "ratings": [{"userId": u, "itemId": i, "rating": v} for u, i, v in [("a", "x", 5), ("a", "y", 3), ("b", "x", 4), ("b", "z", 2), ("c", "y", 1), ("c", "z", 5)]]}
        response = self.client.post("/api/analyze", json={"customData": custom, "userId": "a", "itemId": "z"})
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json["dataset"]["id"], "custom")
        self.assertEqual(self.client.get("/api/data?dataset=books").json["summary"]["ratings"], 1822)
        duplicate = deepcopy(custom)
        duplicate["ratings"].append(duplicate["ratings"][0])
        self.assertEqual(self.client.post("/api/analyze", json={"customData": duplicate}).status_code, 400)


if __name__ == "__main__":
    unittest.main(verbosity=2)
