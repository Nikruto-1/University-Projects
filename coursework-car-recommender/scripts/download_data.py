"""Download the pinned public Kaggle archive; no account or API key needed."""
from pathlib import Path
import hashlib,json,urllib.request
root=Path(__file__).resolve().parents[1]
provenance=json.loads((root/'data/provenance.json').read_text('utf-8'))
target=root/'data/raw/kaggle-uk-cars.zip';target.parent.mkdir(parents=True,exist_ok=True)
url='https://www.kaggle.com/api/v1/datasets/download/adityadesai13/used-car-dataset-ford-and-mercedes?datasetVersionNumber=3'
temporary=target.with_suffix('.download')
urllib.request.urlretrieve(url,temporary)
actual=hashlib.sha256(temporary.read_bytes()).hexdigest()
if actual!=provenance['archive_sha256']:
    temporary.unlink();raise RuntimeError('Kaggle archive checksum differs from the original version-3 snapshot; do not silently retrain on changed data.')
temporary.replace(target)
print('Downloaded verified Kaggle version 3:',target)
