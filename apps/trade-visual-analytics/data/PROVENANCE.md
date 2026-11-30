# Походження даних

Завантажено 30 листопада 2026 року. Автор похідної обробки — Микола Космачевський. Числа не синтезовані. Оригінальні джерела:

- [World Bank World Development Indicators](https://datacatalog.worldbank.org/search/dataset/0037712/world-development-indicators): NE.TRD.GNFS.ZS, TX.VAL.MRCH.CD.WT, TM.VAL.MRCH.CD.WT.
- [Trade (% of GDP)](https://data.worldbank.org/indicator/NE.TRD.GNFS.ZS): торгівля товарами й послугами щодо ВВП.
- [World Integrated Trade Solution API](https://wits.worldbank.org/witsapiintro.aspx), Trade Stats, WITS – UNSD Comtrade: XPRT-TRD-VL, Total, reporter→partner, 2023. Джерело одиниць і структури — [офіційна документація](https://wits.worldbank.org/data/public/WITSAPI_UserGuide.pdf).
- Метадані країн: `https://api.worldbank.org/v2/country?format=json&per_page=400`.

WDI розповсюджується за [CC BY 4.0 та додатковими умовами World Bank](https://datacatalog.worldbank.org/public-licenses). Дані WITS зберігають походження WITS–UNSD Comtrade; [умови й пояснення провайдерів](https://wits.worldbank.org/faqs.html) застосовуються окремо. Ліцензія D3 не поширюється на статистичні дані. Автори даних не схвалювали цей застосунок.

Зміни: вилучення агрегатів, зіставлення кодів країн, об’єднання WDI за ключем країна–рік, збереження null, WITS × 1000 для переведення тисяч доларів у долари. Поточна класифікація доходів використана для всієї історії. Охоплення WITS — 17 доступних із 20 запитаних експортерів; BGD, RWA, NPL повернули 404. Сума потоків не є світовим підсумком.

`snapshot.json` містить усі очищені спостереження, дату, URL і SHA-256 кожної успішної сирої відповіді та опис недоступних reporter/year. SHA-256 знімка й незалежна перевірка наведені в `../evidence/independent-data-check.json`. Повторне завантаження поточних API може відрізнятися через перегляд статистики.
