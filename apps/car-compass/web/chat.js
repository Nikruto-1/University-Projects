'use strict';
// This assistant recognizes explicit catalogue filters and uses the existing ranking.
(() => {
    const form = document.querySelector('#chatForm');
    const panel = document.querySelector('#carChat');
    const opener = document.querySelector('#chatOpen');
    opener.addEventListener('click', () => panel.showModal());
    document.querySelector('#chatClose').addEventListener('click', () => panel.close());
    const input = document.querySelector('#chatInput');
    const messages = document.querySelector('#chatMessages');
    const send = document.querySelector('#chatSend');
    const preferences = document.querySelector('#preferences');
    let hasChatProfile = false;
    const localized = (uk, en) => document.documentElement.lang === 'en' ? en : uk;
    const makeAliases = {
        Audi: ['audi', 'ауді', 'ауди', 'аудіо', 'аудио'],
        BMW: ['bmw', 'бмв', 'беха'],
        Ford: ['ford', 'форд'],
        Hyundai: ['hyundai', 'хюндай', 'хендай', 'хундай'],
        'Mercedes-Benz': ['mercedes-benz', 'mercedes', 'мерседес', 'мерс'],
        Skoda: ['skoda', 'škoda', 'шкода', 'шкоду'],
        Toyota: ['toyota', 'тойота', 'тойоту', 'тойоти'],
        Vauxhall: ['vauxhall', 'воксхолл', 'воксголл', 'opel', 'опель', 'опеля'],
        Volkswagen: ['volkswagen', 'vw', 'фольксваген', 'фолькс']
    };
    const hasAlias = (query, alias) => {
        const escaped = alias.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
        return new RegExp('(?:^|[^\\p{L}\\p{N}])' + escaped + '(?=$|[^\\p{L}\\p{N}])', 'u').test(query);
    };
    const opelAliases = ['opel', 'опель', 'опеля'];
    const modelAliases = {
        Astra: ['астра', 'астру'], Corsa: ['корса', 'корсу'], Insignia: ['інсігнія', 'інсигнія'],
        Golf: ['гольф'], Passat: ['пассат', 'пасат'], Octavia: ['октавія', 'октавію'],
        Focus: ['фокус'], Corolla: ['королла', 'корола'], Camry: ['камрі', 'кемрі']
    };
    const codeLetters = {а: 'a', в: 'b', с: 'c', е: 'e', і: 'i', м: 'm', о: 'o', р: 'p', х: 'x', у: 'y', т: 't', к: 'k', q: 'q'};
    const modelText = text => text.replace(/[\p{Pd}]/gu, ' ').replace(
        /(?<![\p{L}\d])([a-zа-яі]{1,2})\s*(\d{1,3})(?![\p{L}\d])/gu,
        (_, letters, digits) => [...letters].map(letter => codeLetters[letter] ?? letter).join('') + digits);
    function findModels(query) {
        const text = modelText(query);
        const matches = [];
        for (const [brand, models] of Object.entries(meta?.modelsByBrand ?? {})) {
            for (const model of models) {
                for (const alias of [model.toLowerCase(), ...(modelAliases[model] ?? [])]) {
                    const normalized = modelText(alias);
                    if ((normalized === 'up' || /^\d+$/u.test(normalized)) &&
                        ![...(makeAliases[brand] ?? []), 'модель', 'model'].some(prefix => hasAlias(text, prefix + ' ' + normalized))) continue;
                    const escaped = normalized.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
                    const suffix = normalized === 'up' ? '(?!\\s+to\\b)' : '';
                    const pattern = new RegExp('(?<![\\p{L}\\p{N}+])' + escaped + '(?![\\p{L}\\p{N}+])' + suffix, 'gu');
                    for (const match of text.matchAll(pattern)) {
                        matches.push({ brand, model, start: match.index, end: match.index + match[0].length });
                    }
                }
            }
        }
        return matches.filter(match => !matches.some(other => other.start <= match.start && other.end >= match.end &&
            (other.start < match.start || other.end > match.end)));
    }
    const quantity = '(\\d{1,3}(?:[ ,.]\\d{3})+|\\d+(?:[.,]\\d+)?)';
    const thousands = '(тисяч(?:і|а)?|тис\\.?|т\\.|[kк]|thousand)';
    const amount = (digits, scale) => {
        const grouped = /^\d{1,3}(?:[ ,.]\d{3})+$/u.test(digits);
        const value = Number(grouped ? digits.replace(/[ ,.]/g, '') : digits.replace(',', '.'));
        return value * (scale ? 1000 : 1);
    };
    function parseNumbers(query, changes) {
        const mileagePattern = new RegExp(
            '(?:\\bup to\\s+|до\\s+)?' + quantity + '\\s*' + thousands + '?\\s*(?:км|km)(?![\\p{L}])', 'gu');
        let remaining = query.replace(mileagePattern, (_, digits, scale) => {
            changes.maxMileageKm = Math.round(amount(digits, scale));
            return ' ';
        });

        remaining = remaining.replace(
            /(?<![\p{L}\d])(?:(?:від|з|from)\s+)?((?:19|20)\d{2})\s*(?:[-–—]|до|to)\s*((?:19|20)\d{2})(?!\d)(?:\s*(?:рік|року|років|years?)(?![\p{L}]))?/gu,
            (_, min, max) => { changes.minYear = Number(min); changes.maxYear = Number(max); return ' '; });
        remaining = remaining.replace(
            /(?<![\p{L}\d])((?:19|20)\d{2})(?:\s+року)?\s+(або старіше|і старіше|or older|or earlier|або новіше|і новіше|or newer|or later)(?![\p{L}])/gu,
            (_, digits, direction) => {
                if (/старіше|older|earlier/u.test(direction)) changes.maxYear = Number(digits);
                else changes.minYear = Number(digits);
                return ' ';
            });
        remaining = remaining.replace(
            /(?<![\p{L}\d])(?:(від|з|не раніше|from|since|after|після|до|не пізніше|up to|before|through|until|не старше|не новіше)\s+)?((?:19|20)\d{2})\s*(?:рік|року|році|роком|років|р\.?|model year|year)(?![\p{L}])/gu,
            (_, direction, digits) => {
                if (direction === 'before') changes.maxYear = Number(digits) - 1;
                else if (direction === 'after' || direction === 'після') changes.minYear = Number(digits) + 1;
                else if (/^(до|не пізніше|up to|through|until|не новіше)$/u.test(direction ?? '')) changes.maxYear = Number(digits);
                else if (direction) changes.minYear = Number(digits);
                else changes.minYear = changes.maxYear = Number(digits);
                return ' ';
            });
        remaining = remaining.replace(
            /(?<![\p{L}\d])(\b(?:year|model year|pre[- ]?|before|since|after|from)\s*|(?:рік|від|з|не раніше|після)\s+)((?:19|20)\d{2})(?!\d|[,.]\d|\s*(?:тисяч|тис|k\b|thousand))/gu,
            (_, direction, digits) => {
                if (/^(?:before|pre)/u.test(direction)) changes.maxYear = Number(digits) - 1;
                else if (/^(?:after|після)/u.test(direction)) changes.minYear = Number(digits) + 1;
                else if (/^(?:year|model year|рік)/u.test(direction)) changes.minYear = changes.maxYear = Number(digits);
                else changes.minYear = Number(digits);
                return ' ';
            });
        if (/будь-як(?:ий|ого) рік|без обмежень (?:по|за) року|any (?:model )?year/u.test(query)) {
            changes.minYear = 1980;
            changes.maxYear = 2020;
        }

        const moneyPattern = new RegExp(
            '(?<![\\p{L}\\d])(?:(до|up to|under|at most|no more than|бюджет(?:ом)?|budget|максимум|max|не більше|вкластися в|розраховую на)\\s*[:=]?\\s*)?' +
            '(£\\s*)?' + quantity + '\\s*' + thousands + '?(?:\\s*(gbp|фунт(?:ів|и)?|pounds?))?(?![\\p{L}\\d])', 'gu');
        const budgets = new Set();
        let ambiguousYear = false;
        for (const [phrase, limit, symbol, digits, scale, currency] of remaining.matchAll(moneyPattern)) {
            if (!limit && !symbol && !scale && !currency && phrase.trim() !== remaining.trim() && !/^\d{1,3}(?:[ ,.]\d{3})+$/u.test(digits)) continue;
            if (!symbol && !currency && !scale && /^(?:19|20)\d{2}$/u.test(digits) &&
                (!limit || /^(до|up to|under|at most|no more than|не більше)$/u.test(limit))) {
                ambiguousYear = true;
                continue;
            }
            budgets.add(amount(digits, scale));
        }
        if (ambiguousYear || budgets.size > 1) return false;
        if (budgets.size === 1) {
            changes.maxPrice = [...budgets][0];
            changes.minPrice = 0;
        }
        return true;
    }
    const prompt = () => localized(
        'Опишіть авто українською або англійською. Наприклад: «Хочу Audi A4, автомат, дизель, бюджет до £8 000». Далі можна уточнити «пробіг до 150 тис. км».',
        'Describe the car in English or Ukrainian. For example, “I want an Audi A4, automatic diesel, up to £8,000.” Then you can add “up to 150k km.”');
    const add = (author, text) => {
        const row = document.createElement('p');
        row.textContent = author + ': ' + text;
        messages.append(row);
        messages.scrollTop = messages.scrollHeight;
    };
    add('Car Compass', prompt());
    const reset = document.createElement('button');
    reset.className = 'secondary';
    reset.type = 'button';
    form.append(reset);
    const updateReset = () => reset.textContent = localized('Новий пошук', 'New search');
    updateReset();
    reset.addEventListener('click', () => {
        hasChatProfile = false;
        document.querySelector('#reset').click();
        messages.replaceChildren();
        add('Car Compass', prompt());
        input.focus();
    });
    document.querySelector('#language').addEventListener('click', () => {
        updateReset();
        opener.textContent = localized('💬 Чат', '💬 Chat');
        document.querySelector('#chatTitle').textContent = localized('Підбір авто в чаті', 'Find a car in chat');
        document.querySelector('#chatLabel').textContent = localized('Опишіть, яке авто шукаєте', 'Describe the car you want');
        document.querySelector('#chatSend').textContent = localized('Надіслати', 'Send');
    });
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const message = input.value.trim();
        if (!message || send.disabled) return;
        input.value = '';
        add(localized('Ви', 'You'), message);
        const query = message.toLowerCase().normalize('NFKC').replace(/\s+/gu, ' ');
        const fields = preferences.elements;
        const changes = {};
        if (/(?:₴|€|\$|\b(?:uah|eur|usd)\b|грн|євро|долар)/iu.test(query)) {
            add('Car Compass', localized('Ціни в каталозі у фунтах. Напишіть бюджет у GBP, наприклад «до £5 000».', 'Catalogue prices are in pounds. Enter a GBP budget, for example “up to £5,000”.'));
            return;
        }
        if (!parseNumbers(query, changes)) {
            add('Car Compass', localized('Уточніть рік і бюджет, наприклад «до 2010 року, до £25 000».', 'Clarify the year and budget, for example “up to 2010 model year, up to £25,000”.'));
            return;
        }
        const makes = Object.entries(makeAliases).filter(([, aliases]) => aliases.some(alias => hasAlias(query, alias)));
        const fuelOptions = [
            ['Petrol', /бензин|\b(?:petrol|gasoline)\b/u], ['Diesel', /дизел|\bdiesel\b/u],
            ['Hybrid', /гібрид|\bhybrid\b/u], ['Electric', /електро|\belectric\b/u]
        ].filter(([, pattern]) => pattern.test(query));
        const semiAuto = /напівавтомат|semi[- ]auto(?:matic)?/u;
        const transmissionOptions = [
            ['Semi-Auto', semiAuto.test(query)],
            ['Automatic', /автомат|акпп|\b(?:automatic|auto)\b/u.test(query.replace(semiAuto, ' '))],
            ['Manual', /механік|механіч|мкпп|\bmanual\b/u.test(query)]
        ].filter(([, matched]) => matched);
        const exclusions = [...Object.values(makeAliases).flat(), 'автомат', 'автомата', 'automatic', 'бензин', 'бензину', 'petrol', 'дизель', 'дизеля', 'diesel', 'manual'];
        const hasExclusion = exclusions.some(alias => ['не', 'без', 'крім', 'not', 'no', 'except'].some(word => hasAlias(query, word + ' ' + alias)));
        if (makes.length > 1 || fuelOptions.length > 1 || transmissionOptions.length > 1 || hasExclusion) {
            add('Car Compass', localized('Уточніть одну марку, один тип пального та одну коробку, які потрібно шукати. Наприклад «Audi, автомат, бензин».', 'Specify one make, one fuel type and one transmission to search for. For example, “Audi, automatic, petrol”.'));
            return;
        }
        const otherMake = ['honda', 'хонда', 'nissan', 'ніссан', 'ниссан', 'renault', 'рено', 'kia', 'кіа', 'peugeot', 'пежо', 'tesla', 'тесла', 'mazda', 'мазда', 'volvo', 'вольво'].find(alias => hasAlias(query, alias));
        if (otherMake) {
            add('Car Compass', localized('Цієї марки немає в каталозі. Назвіть іншу марку або напишіть «будь-яка марка».', 'That make is not in this catalogue. Name another make or say “any make”.'));
            return;
        }
        if (makes.length === 1) changes.brand = makes[0][0];
        if (transmissionOptions.length === 1) changes.transmission = transmissionOptions[0][0];
        if (fuelOptions.length === 1) changes.fuel = fuelOptions[0][0];
        if (/будь-яка марка|any (?:make|brand)/u.test(query)) changes.brand = '';
        const modelCandidates = findModels(query);
        const requestedBrand = changes.brand;
        const matchingModels = modelCandidates.filter(match => !requestedBrand || match.brand === requestedBrand);
        const modelNames = [...new Set(matchingModels.map(match => match.model))];
        if (modelNames.length > 1 || (modelCandidates.length && !matchingModels.length)) {
            add('Car Compass', localized('Уточніть одну марку та модель, наприклад «Audi A4».', 'Specify a single make and model, for example “Audi A4”.'));
            return;
        }
        if (modelNames.length === 1) {
            changes.requiredModel = modelNames[0];
            const matchingBrands = [...new Set(matchingModels.map(match => match.brand))];
            const currentBrand = hasChatProfile ? fields.namedItem('brand').value : '';
            if (requestedBrand === undefined && !matchingBrands.includes(currentBrand)) {
                changes.brand = matchingBrands.length === 1 ? matchingBrands[0] : '';
            }
        } else if (/будь-яка модель|any model/u.test(query)) {
            changes.requiredModel = '';
        } else if (/(?:^|[^\p{L}])(?:модель|model)\s+(?!рок[уі]|year)/u.test(query)) {
            add('Car Compass', localized('Не вдалося знайти цю модель. Перевірте назву у списку «Модель».', 'I could not find this model. Check the name in the Model list.'));
            return;
        }
        if (!Object.keys(changes).length) {
            add('Car Compass', prompt());
            return;
        }
        if (changes.maxPrice !== undefined && (changes.maxPrice < 1 || changes.maxPrice > 300000)) {
            add('Car Compass', localized('Вкажіть бюджет від £1 до £300 000.', 'Enter a budget from £1 to £300,000.'));
            return;
        }
        const minYear = changes.minYear ?? (hasChatProfile ? Number(fields.namedItem('minYear').value) : 1980);
        const maxYear = changes.maxYear ?? (hasChatProfile ? Number(fields.namedItem('maxYear').value) : 2020);
        if (minYear < 1980 || maxYear > 2020 || minYear > maxYear) {
            add('Car Compass', localized('У каталозі є авто 1980–2020 років. Уточніть межі року випуску.', 'The catalogue covers 1980–2020. Check the requested model year range.'));
            return;
        }
        if (!hasChatProfile) {
            const initial = {
                minPrice: 0, maxPrice: 300000, minYear: 1980, maxYear: 2020,
                maxMileageKm: 1609344, brand: '', requiredModel: '', fuel: '', transmission: ''
            };
            for (const [key, value] of Object.entries(initial)) fields.namedItem(key).value = value;
        }
        for (const [key, value] of Object.entries(changes)) {
            if (key !== 'requiredModel') fields.namedItem(key).value = value;
        }
        modelOptions(changes.requiredModel);
        send.disabled = true;
        reset.disabled = true;
        dirty();
        try {
            await search();
        } finally {
            send.disabled = false;
            reset.disabled = false;
        }
        if (!lastResult) {
            add('Car Compass', localized('Перевірте параметри форми та повторіть запит.', 'Check the form settings and try again.'));
            return;
        }
        const first = lastResult.items[0]?.car;
        hasChatProfile = true;
        const applied = lastResult.preferences;
        const usedOpelAlias = applied.brand === 'Vauxhall' && opelAliases.some(alias => hasAlias(query, alias));
        const summary = [
            usedOpelAlias ? localized('Vauxhall (британський відповідник Opel)', 'Vauxhall (UK counterpart to Opel)') : applied.brand || localized('будь-яка марка', 'any make'),
            applied.requiredModel,
            applied.transmission ? t(applied.transmission) : localized('будь-яка коробка', 'any transmission'),
            applied.fuel ? t(applied.fuel) : localized('будь-яке пальне', 'any fuel'),
            money(applied.minPrice) + '–' + money(applied.maxPrice),
            localized('рік ', 'model year ') + (applied.minYear === applied.maxYear ? applied.minYear : applied.minYear + '–' + applied.maxYear),
            localized('пробіг до ', 'mileage up to ') + number(applied.maxMileageKm) + ' ' + t('km')
        ];
        add('Car Compass', localized('Застосовано: ', 'Applied: ') + summary.filter(Boolean).join(' · '));
        const answer = first
            ? localized(
                'Знайдено ' + lastResult.eligible + '. Перший варіант: ' + first.brand + ' ' + first.model + ', ' + first.year + ', ' + money(first.price) + '. Пояснення бала є у картці.',
                lastResult.eligible + ' matches. First option: ' + first.brand + ' ' + first.model + ', ' + first.year + ', ' + money(first.price) + '. Open its card for the score explanation.')
            : localized('За цими умовами авто немає. Спробуйте змінити бюджет або фільтри.', 'No cars meet these filters. Try changing the budget or filters.');
        add('Car Compass', answer);
        const cars = lastResult.items.map(item => item.car);
        if (cars.length) {
            const results = document.createElement('details');
            results.className = 'chat-results';
            const toggle = document.createElement('summary');
            toggle.textContent = localized('Показати варіанти (' + cars.length + ')', 'Show cars (' + cars.length + ')');
            results.append(toggle);
            for (const car of cars) {
                const card = document.createElement('article');
                const name = document.createElement('strong');
                name.textContent = '🚘 ' + car.brand + ' ' + car.model;
                const specs = document.createElement('div');
                specs.textContent = [car.year, money(car.price), number(car.mileageKm) + ' ' + t('km'), t(car.fuel), t(car.transmission)].join(' · ');
                const open = document.createElement('button');
                open.type = 'button';
                open.className = 'secondary';
                open.textContent = localized('Відкрити картку', 'Open card');
                open.addEventListener('click', () => {
                    if (!lastResult?.items.some(item => item.car.id === car.id)) {
                        add('Car Compass', localized('Цей варіант із попереднього підбору. Відкрийте картку з останнього списку.', 'This car is from an earlier search. Open a card from the latest list.'));
                        return;
                    }
                    panel.close();
                    const listing = document.querySelector('.car-card[data-id="' + car.id + '"]');
                    if (listing) {
                        listing.querySelector('.explanation').open = true;
                        listing.scrollIntoView({block: 'center'});
                        listing.querySelector('summary').focus({preventScroll: true});
                    }
                });
                card.append(name, specs, open);
                results.append(card);
            }
            messages.append(results);
            messages.scrollTop = messages.scrollHeight;
        }
    });
})();
