import json
import sys
import unittest
from copy import deepcopy
from pathlib import Path
import numpy as np
from sklearn.model_selection import train_test_split

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/"src"))
from engine import decompose, analyze, validate_data, InputError, matrix_from
from app import app, load_data

def fixture():
    values=[[5,4,0,1],[4,0,2,1],[0,3,4,2],[2,1,5,0]]
    return validate_data({"users":[{"id":"u"+str(i)} for i in range(4)],
        "items":[{"id":"i"+str(i)} for i in range(4)],"ratingMin":1,"ratingMax":5,
        "ratings":[{"userId":"u"+str(u),"itemId":"i"+str(i),"rating":r}
                   for u,row in enumerate(values) for i,r in enumerate(row) if r]})

class SVDTests(unittest.TestCase):
    def test_known_diagonal_reconstruction(self):
        model=decompose(np.diag([9.,5.,1.]),"zero",2,42,"test")
        np.testing.assert_allclose(model["singularValues"],[9,5],atol=1e-9)
        np.testing.assert_allclose(model["reconstructed"],np.diag([9,5,0]),atol=1e-9)
        self.assertAlmostEqual(model["diagnostics"]["energyCaptured"],106/107)
        self.assertAlmostEqual(model["diagnostics"]["frobeniusError"],1)

    def test_orthogonality_and_factor_product(self):
        matrix=np.random.default_rng(12).normal(size=(8,6))
        model=decompose(matrix,"zero",3,42,"test")
        np.testing.assert_allclose(model["U"]@model["Sigma"]@model["Vt"],model["predictions"],atol=1e-10)
        np.testing.assert_allclose(model["singularValues"],np.linalg.svd(matrix,compute_uv=False)[:3],atol=1e-9)
        self.assertLess(model["diagnostics"]["uOrthogonalityError"],1e-10)
        self.assertLess(model["diagnostics"]["vOrthogonalityError"],1e-10)

    def test_centered_constant_rows_and_zero_residual(self):
        matrix=np.array([[2.,2.,2.],[3.,3.,3.],[4.,4.,4.]])
        model=decompose(matrix,"centered",2,42,"test")
        np.testing.assert_allclose(model["prepared"],0)
        np.testing.assert_allclose(model["predictions"],matrix)
        self.assertEqual(model["solver"],"analytic-zero")
        self.assertEqual(model["diagnostics"]["finalRankBound"],3)

    def test_means_ignore_unknown_values(self):
        matrix=np.array([[2.,0.,4.],[0.,0.,0.],[5.,0.,0.]])
        model=decompose(matrix,"centered",1,42,"test")
        np.testing.assert_allclose(model["rowMeans"],[3,11/3,5])
        self.assertEqual(model["prepared"][0,1],0)

    def test_holdout_values_do_not_change_training_fit(self):
        data=fixture();request={"k":2,"seed":42,"testFraction":.25}
        _,heldout=train_test_split(data["ratings"],test_size=.25,random_state=42)
        changed=deepcopy(data);target=heldout[0]
        for row in changed["ratings"]:
            if (row["userId"],row["itemId"])==(target["userId"],target["itemId"]):
                row["rating"]=1 if row["rating"]!=1 else 5
        before,after=analyze(data,request),analyze(changed,request)
        self.assertEqual(before["trainingModel"],after["trainingModel"])
        self.assertNotEqual(before["metrics"],after["metrics"])

    def test_manual_metrics_and_same_split(self):
        result=analyze(fixture(),{"k":2,"seed":42,"testFraction":.25})
        for mode in ("zero","centered"):
            truth=np.array([r["actual"] for r in result["testPredictions"]])
            pred=np.array([r[mode+"Prediction"] for r in result["testPredictions"]])
            self.assertAlmostEqual(result["metrics"][mode]["rmse"],np.sqrt(np.mean((truth-pred)**2)))
            self.assertAlmostEqual(result["metrics"][mode]["clippedRmse"],np.sqrt(np.mean((truth-np.clip(pred,1,5))**2)))
        train=np.array(result["trainingRatings"],dtype=object);test=np.array(result["testRatings"],dtype=object)
        self.assertFalse(any(a is not None and b is not None for a,b in zip(train.flat,test.flat)))

    def test_recommendations_exclude_known_and_explain_sum(self):
        data=fixture();result=analyze(data,{"k":2,"userId":"u0"})
        known={r["itemId"] for r in data["ratings"] if r["userId"]=="u0"}
        for row in result["recommendations"]:
            self.assertNotIn(row["itemId"],known)
            self.assertAlmostEqual(row["meanOffset"]+sum(c["contribution"] for c in row["components"]),row["rawScore"])
            self.assertTrue(1<=row["score"]<=5)

    def test_validation_and_determinism(self):
        data=fixture()
        for request in ({"k":0},{"k":4},{"k":True},{"seed":-1},{"preprocessing":"bad"},{"userId":[]},{"testFraction":float('nan')}):
            with self.assertRaises(InputError):analyze(data,request)
        self.assertEqual(analyze(data,{"k":2}),analyze(data,{"k":2}))

    def test_api_and_isolated_custom_data(self):
        client=app.test_client();data=fixture()
        response=client.post('/api/analyze',json={"k":2,"customData":data})
        self.assertEqual(response.status_code,200)
        self.assertEqual(response.get_json()["dataset"]["id"],"custom")
        self.assertEqual(client.get('/api/data?dataset=books').get_json()["summary"]["ratings"],1822)
        for body in (None,[],{"k":0},{"dataset":"missing"},{"dataset":[]},{"dataset":{}}):
            self.assertEqual(client.post('/api/analyze',json=body).status_code if body is not None else client.post('/api/analyze',data='null',content_type='application/json').status_code,400)

    def test_real_data_manifest(self):
        manifest=json.loads((ROOT/'data/manifest.json').read_text(encoding='utf-8'))
        self.assertFalse(manifest['books']['syntheticRatings'])
        self.assertFalse(manifest['movies']['syntheticRatings'])
        self.assertEqual(len(load_data('movies')['ratings']),8858)

if __name__=='__main__':unittest.main()
