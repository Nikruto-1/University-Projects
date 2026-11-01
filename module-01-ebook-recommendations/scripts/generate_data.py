"""Generate the public, explicitly synthetic course dataset (seed 2026)."""
from __future__ import annotations
import argparse
import hashlib
import json
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
GENRES = ["Фантастика", "Детектив", "Фентезі", "Історичний роман", "Науково-популярна", "Психологія"]
TITLES = [
    ["Код зоряного архіву", "Остання станція Оріона", "Місто двох супутників", "Сигнал із туманності", "Орбіта забутих снів", "Корабель тихого світанку", "Листи з далекої планети", "Експедиція за обрій", "Пам'ять квантового моря", "Дім на краю галактики"],
    ["Таємниця порожньої кімнати", "Слід на мокрому склі", "Справа нічного потяга", "Годинник без стрілок", "Свідок із бібліотеки", "Останній ключ", "Тінь у старому парку", "Загадка сьомого листа", "Мовчання архіваріуса", "Вечір, якого не було"],
    ["Хранителі місячного лісу", "Карта сплячих островів", "Вежа срібного вітру", "Пісня кам'яного дракона", "Ключі від осені", "Мандрівник між світами", "Сад забутих імен", "Корона ранкової роси", "Вогонь під кригою", "Легенда про тихе море"],
    ["Листи зі старого міста", "Майстер львівських дзвонів", "Дорога крізь століття", "Щоденник картографа", "Береги давньої ріки", "Скарби друкарського двору", "Міст над забутим часом", "Остання сторінка хроніки", "Ткацька майстерня", "Повернення до фортеці"],
    ["Як думає алгоритм", "Невидимі мережі природи", "Математика повсякденності", "Подорож усередину клітини", "Енергія майбутнього", "Мова нічного неба", "Дивовижна фізика води", "Історія одного атома", "Дані та людські рішення", "Геометрія живого світу"],
    ["Звички маленьких кроків", "Увага у світі шуму", "Діалог із власними думками", "Мистецтво відновлення", "Емоції та щоденні рішення", "Пам'ять без таємниць", "Час для зосередження", "Межі та взаєморозуміння", "Чому ми змінюємо думку", "Спокій у ритмі міста"],
]


def generate(seed: int = 2026) -> dict:
    rng = np.random.default_rng(seed)
    books = []
    for group, titles in enumerate(TITLES):
        for index, title in enumerate(titles):
            genres = [GENRES[group]]
            if index in (2, 7):
                genres.append(GENRES[(group + 1) % len(GENRES)])
            books.append({"id": f"b{len(books)+1:03d}", "title": title,
                          "author": f"Умовний автор {group+1}.{index+1}", "genres": genres})
    users, ratings = [], []
    for index in range(36):
        uid = f"u{index+1:03d}"
        users.append({"id": uid, "name": f"Читач {index+1:02d}"})
        primary = index % 6
        secondary = (primary + 1 + (index // 6) % 2) % 6
        affinity = np.full(6, 2.1)
        affinity[primary], affinity[secondary] = 4.7, 4.1
        affinity[(primary + 3) % 6] = 2.9
        affinity += rng.normal(0, .18, 6)
        # Sampling includes less preferred genres and realistic noisy opinions.
        selection_weights = np.array([1 + 1.3 * (affinity[i // 10] - 2) for i in range(60)])
        chosen = rng.choice(60, size=20, replace=False, p=selection_weights / selection_weights.sum())
        generosity = rng.normal(0, .16)
        for bid in sorted(chosen):
            book = books[int(bid)]
            value = .85 * affinity[int(bid) // 10] + .15 * np.mean([affinity[GENRES.index(g)] for g in book["genres"]])
            value += generosity + rng.normal(0, .55)
            rating = int(np.clip(np.floor(value + .5), 1, 5))
            ratings.append({"userId": uid, "bookId": book["id"], "rating": rating})
    return {"users": users, "books": books, "ratings": ratings}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--seed", type=int, default=2026)
    parser.add_argument("--output", type=Path, default=ROOT / "data" / "ebooks.json")
    args = parser.parse_args()
    data = generate(args.seed)
    content = (json.dumps(data, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(content)
    manifest = {"source": "synthetic", "sourceUk": "Синтетичні навчальні дані, не реальні профілі чи видання",
                "generator": "scripts/generate_data.py", "generatorSeed": args.seed,
                "command": f"python scripts/generate_data.py --seed {args.seed}",
                "sha256": hashlib.sha256(content).hexdigest(), "userCount": len(data["users"]),
                "itemCount": len(data["books"]), "ratingCount": len(data["ratings"]),
                "genres": GENRES, "ratingScale": [1, 5],
                "method": "36 anonymous fictional readers, 60 fictional books, 20 explicit noisy preference-based ratings per reader; weighted sampling without replacement.",
                "limitations": ["Synthetic preference structure does not establish performance on real readers.",
                                "No personal data or text of published books is used."]}
    (args.output.parent / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Generated {len(data['users'])} readers, {len(data['books'])} books, {len(data['ratings'])} ratings -> {args.output}")


if __name__ == "__main__":
    main()
