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
        Vauxhall: ['vauxhall', 'воксхолл', 'воксголл'],
        Volkswagen: ['volkswagen', 'vw', 'фольксваген', 'фолькс']
    };
    const hasAlias = (query, alias) => {
        const escaped = alias.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
        return new RegExp('(?:^|[^\\p{L}\\p{N}])' + escaped + '(?=$|[^\\p{L}\\p{N}])', 'u').test(query);
    };
    const prompt = () => localized(
        'Наприклад: Toyota, автомат, бензин, до £12 000. Можна уточнювати параметри наступними повідомленнями.',
        'For example: Toyota, automatic, petrol, up to £12,000. You can refine your filters in the next message.');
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
        const query = message.toLowerCase();
        const fields = preferences.elements;
        const changes = {};
        if (/(?:₴|€|\$|\b(?:uah|eur|usd)\b|грн|євро|долар)/iu.test(query)) {
            add('Car Compass', localized('Ціни в каталозі у фунтах. Напишіть бюджет у GBP, наприклад «до £5 000».', 'Catalogue prices are in pounds. Enter a GBP budget, for example “up to £5,000”.'));
            return;
        }
        const quantity = '(\\d{1,3}(?:[ ,.]\\d{3})+|\\d+(?:[.,]\\d+)?)(?:\\s*(тисяч|тис\\.?|k))?';
        const toNumber = match => match[2]
            ? Number(match[1].replace(/,/g, '.').replace(/ /g, '')) * 1000
            : Number(match[1].replace(/[ ,.]/g, ''));
        const mileagePattern = new RegExp('(?:до\\s+|up to\\s+)?' + quantity + '\\s*(?:км|km)(?![\\p{L}])', 'u');
        const mileage = query.match(mileagePattern);
        if (mileage) changes.maxMileageKm = toNumber(mileage);
        const year = query.match(/(?:від|from|не раніше|year)\s+(19\d{2}|20\d{2})(?!\d)/u);
        if (year) changes.minYear = Number(year[1]);
        const budgetQuery = query.replace(mileagePattern, '').replace(year?.[0] ?? '', '');
        const budget = budgetQuery.match(new RegExp('(?:до|up to|бюджет|budget|£)\\s*[:=]?\\s*(?:£\\s*)?' + quantity, 'u'));
        if (budget) {
            changes.maxPrice = toNumber(budget);
            changes.minPrice = 0;
        }
        const makes = Object.entries(makeAliases).filter(([, aliases]) => aliases.some(alias => hasAlias(query, alias)));
        if (makes.length > 1 || /(?:^|\s)(?:не|not|без)\s+(?:ауді|audi|тойот|toyota|автомат|automatic|бензин|petrol)/u.test(query)) {
            add('Car Compass', localized('Уточніть одну марку й потрібні характеристики, наприклад «Audi, автомат, бензин».', 'Specify one make and the required features, for example “Audi, automatic, petrol”.'));
            return;
        }
        if (makes.length === 1) changes.brand = makes[0][0];
        if (/напівавтомат|semi[- ]auto/.test(query)) changes.transmission = 'Semi-Auto';
        else if (/автомат|\bautomatic\b/.test(query)) changes.transmission = 'Automatic';
        else if (/механік|механіч|\bmanual\b/.test(query)) changes.transmission = 'Manual';
        if (/бензин|\bpetrol\b/.test(query)) changes.fuel = 'Petrol';
        if (/дизел|\bdiesel\b/.test(query)) changes.fuel = 'Diesel';
        if (/гібрид|\bhybrid\b/.test(query)) changes.fuel = 'Hybrid';
        if (/електро|\belectric\b/.test(query)) changes.fuel = 'Electric';
        if (/будь-яка марка|any (?:make|brand)/u.test(query)) changes.brand = '';
        if (!Object.keys(changes).length) {
            add('Car Compass', prompt());
            return;
        }
        if (changes.maxPrice !== undefined && (changes.maxPrice < 1 || changes.maxPrice > 300000)) {
            add('Car Compass', localized('Вкажіть бюджет від £1 до £300 000.', 'Enter a budget from £1 to £300,000.'));
            return;
        }
        if (!hasChatProfile) {
            const initial = {
                minPrice: 0, maxPrice: 300000, minYear: 1980,
                maxMileageKm: 1609344, brand: '', fuel: '', transmission: ''
            };
            for (const [key, value] of Object.entries(initial)) fields.namedItem(key).value = value;
        }
        for (const [key, value] of Object.entries(changes)) fields.namedItem(key).value = value;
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
        const summary = [
            applied.brand || localized('будь-яка марка', 'any make'),
            applied.transmission ? t(applied.transmission) : localized('будь-яка коробка', 'any transmission'),
            applied.fuel ? t(applied.fuel) : localized('будь-яке пальне', 'any fuel'),
            money(applied.minPrice) + '–' + money(applied.maxPrice),
            localized('рік від ', 'year from ') + applied.minYear,
            localized('пробіг до ', 'mileage up to ') + number(applied.maxMileageKm) + ' ' + t('km')
        ];
        add('Car Compass', localized('Застосовано: ', 'Applied: ') + summary.join(' · '));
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
