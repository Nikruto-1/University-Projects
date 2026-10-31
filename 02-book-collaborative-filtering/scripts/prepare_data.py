"""Create deterministic, bounded real-data teaching samples from original archives.

Raw archives stay outside the repository. No ratings are synthesized or modified.
"""
from __future__ import annotations
import argparse
import hashlib
import io
import json
from pathlib import Path
from zipfile import ZipFile
import pandas as pd


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def choose(ratings: pd.DataFrame) -> pd.DataFrame:
    counts = ratings.groupby("sourceItem").size().rename("count").reset_index()
    item_ids = counts.sort_values(["count", "sourceItem"], ascending=[False, True]).head(120)["sourceItem"]
    rows = ratings[ratings.sourceItem.isin(item_ids)]
    users = rows.groupby("sourceUser").size().rename("count").reset_index()
    user_ids = users.sort_values(["count", "sourceUser"], ascending=[False, True]).head(120)["sourceUser"]
    return rows[rows.sourceUser.isin(user_ids)].copy()


def export(dataset: str, rows: pd.DataFrame, catalog: pd.DataFrame, provenance: dict, output: Path) -> dict:
    selected = choose(rows)
    ucounts, icounts = selected.groupby("sourceUser").size(), selected.groupby("sourceItem").size()
    source_users = sorted(ucounts.index.tolist(), key=lambda x: (-int(ucounts[x]), str(x)))
    source_items = sorted(icounts.index.tolist(), key=lambda x: (-int(icounts[x]), str(x)))
    umap = {uid: f"U{index+1:03d}" for index, uid in enumerate(source_users)}
    imap = {iid: f"{'B' if dataset == 'books' else 'M'}{index+1:03d}" for index, iid in enumerate(source_items)}
    indexed = catalog.drop_duplicates("sourceItem").set_index("sourceItem")
    items = []
    for source_id in source_items:
        item = indexed.loc[source_id]
        result = {"id": imap[source_id], "title": str(item["title"]), "sourceId": str(source_id), "ratingsCount": int(icounts[source_id])}
        for key in ("author", "year", "isbn", "genres"):
            if key in item and pd.notna(item[key]):
                result[key] = str(item[key])
        items.append(result)
    result = {"id": dataset, "name": "Book-Crossing" if dataset == "books" else "MovieLens Small",
              "ratingMin": 1 if dataset == "books" else .5, "ratingMax": 10 if dataset == "books" else 5,
              "users": [{"id": umap[uid], "label": f"{'Reader' if dataset == 'books' else 'Viewer'} {index+1:03d}",
                         "ratingsCount": int(ucounts[uid])} for index, uid in enumerate(source_users)],
              "items": items,
              "ratings": sorted([{"userId": umap[r.sourceUser], "itemId": imap[r.sourceItem], "rating": float(r.rating)}
                                 for r in selected.itertuples()], key=lambda r: (r["userId"], r["itemId"])),
              "provenance": dict(provenance,
                  selection="Keep 120 most-rated items (count descending, source ID ascending tie); then 120 users with most ratings within these items; retain every observed pair in this intersection. Remap by retained count descending and source ID string ascending.",
                  usersRemapped=True, demographicsIncluded=False, syntheticRatings=False,
                  sampleUsers=len(source_users), sampleItems=len(source_items), sampleRatings=len(selected),
                  sampleDensity=len(selected)/(len(source_users)*len(source_items)))}
    (output / f"{dataset}.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--archives", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parents[1] / "data")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    book_archive = args.archives / "book-crossing.zip"
    movie_archive = args.archives / "movielens-small.zip"
    with ZipFile(book_archive) as archive:
        ratings = pd.read_csv(io.BytesIO(archive.read("Ratings.csv")), dtype={"ISBN": str})
        books = pd.read_csv(io.BytesIO(archive.read("Books.csv")), dtype=str, low_memory=False)
    counts = {"ratings": len(ratings), "usersInRatings": int(ratings["User-ID"].nunique()),
              "itemsInRatings": int(ratings.ISBN.nunique()), "catalogItems": len(books),
              "explicitRatings": int((ratings["Book-Rating"] > 0).sum()),
              "implicitInteractionsExcluded": int((ratings["Book-Rating"] == 0).sum())}
    ratings = ratings[(ratings["Book-Rating"] >= 1) & (ratings["Book-Rating"] <= 10)].copy()
    ratings = ratings[ratings.ISBN.isin(books.ISBN)]
    counts["explicitWithCatalog"] = len(ratings)
    ratings = ratings.drop_duplicates(["User-ID", "ISBN"], keep="last")
    counts["deduplicatedExplicitWithCatalog"] = len(ratings)
    rows = ratings.rename(columns={"User-ID": "sourceUser", "ISBN": "sourceItem", "Book-Rating": "rating"})
    catalog = books.rename(columns={"ISBN": "sourceItem", "Book-Title": "title", "Book-Author": "author", "Year-Of-Publication": "year"})
    catalog["isbn"] = catalog.sourceItem
    book_data = export("books", rows, catalog,
        {"sourceUrl": "https://www.kaggle.com/datasets/arashnic/book-recommendation-dataset",
         "downloadUrl": "https://www.kaggle.com/api/v1/datasets/download/arashnic/book-recommendation-dataset",
         "sourceVersion": 3, "accessedOn": "2026-10-31", "archiveSha256": digest(book_archive),
         "license": "CC0: Public Domain (Kaggle dataset card, version 3)",
         "attribution": "Cai-Nicolas Ziegler, Book-Crossing community; Kaggle mirror by arashnic.",
         "sourceRecordCounts": counts,
         "cleaning": "Retain explicit ratings 1–10; exclude 0 implicit interactions; inner join ISBN to Books.csv; retain last duplicate pair. Users.csv, demographics and image URLs are not imported."}, args.output)
    with ZipFile(movie_archive) as archive:
        ratings = pd.read_csv(io.BytesIO(archive.read("ml-latest-small/ratings.csv")))
        movies = pd.read_csv(io.BytesIO(archive.read("ml-latest-small/movies.csv")))
        license_text = archive.read("ml-latest-small/README.txt").decode()
    mapping = {int(value): index+1 for index, value in enumerate(ratings.movieId.drop_duplicates())}
    examples_raw = {"version": "ml-latest-small, generated 2018-09-26",
                    "sourceRows": len(ratings), "sourceUsers": int(ratings.userId.nunique()),
                    "sourceRatedItems": int(ratings.movieId.nunique()), "sourceCatalogItems": len(movies),
                    "columns": ratings.columns.tolist(), "first100": ratings.head(100).to_dict(orient="records"),
                    "movieIdRemapFirst20": [{"movieId": key, "scaledMovieId": value} for key, value in list(mapping.items())[:20]],
                    "remappedRange": [1, len(mapping)]}
    rows = ratings.rename(columns={"userId": "sourceUser", "movieId": "sourceItem"})
    catalog = movies.rename(columns={"movieId": "sourceItem", "title": "title"})
    movie_data = export("movies", rows, catalog,
        {"sourceUrl": "https://grouplens.org/datasets/movielens/latest/",
         "downloadUrl": "https://files.grouplens.org/datasets/movielens/ml-latest-small.zip",
         "sourceVersion": "ml-latest-small generated 2018-09-26", "accessedOn": "2026-10-31", "archiveSha256": digest(movie_archive),
         "license": "GroupLens MovieLens research/noncommercial redistribution conditions; see MOVIELENS-LICENSE.txt",
         "attribution": "F. Maxwell Harper and Joseph A. Konstan. The MovieLens Datasets: History and Context. ACM TiiS 5(4), 2015. DOI 10.1145/2827872.",
         "sourceRecordCounts": {"ratings": len(ratings), "users": int(ratings.userId.nunique()), "ratedItems": int(ratings.movieId.nunique()), "catalogItems": len(movies)},
         "cleaning": "Keep original explicit 0.5–5 ratings. Separate catalog size from distinct rated movie IDs. Remap IDs; no rating generation."}, args.output)
    (args.output / "MOVIELENS-LICENSE.txt").write_text(license_text, encoding="utf-8")
    (args.output / "movie-example-source.json").write_text(json.dumps(examples_raw, ensure_ascii=False, indent=2), encoding="utf-8")
    manifest = {data["id"]: data["provenance"] for data in (book_data, movie_data)}
    (args.output / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({k: {n: v[n] for n in ("sampleUsers", "sampleItems", "sampleRatings", "sampleDensity")} for k, v in manifest.items()}))


if __name__ == "__main__":
    main()
