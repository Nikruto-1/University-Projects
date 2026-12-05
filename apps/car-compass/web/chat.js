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
    const localized = (uk, en) => document.documentElement.lang === 'en' ? en : uk;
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
    document.querySelector('#language').addEventListener('click', () => {
        opener.textContent = localized('💬 Чат', '💬 Chat');
        document.querySelector('#chatTitle').textContent = localized('Підбір авто в чаті', 'Find a car in chat');
        document.querySelector('#chatLabel').textContent = localized('Опишіть, яке авто шукаєте', 'Describe the car you want');
        document.querySelector('#chatSend').textContent = localized('Надіслати', 'Send');
    });
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const message = input.value.trim();
        if (!message) return;
        input.value = '';
        add(localized('Ви', 'You'), message);
        const query = message.toLowerCase();
        const fields = document.querySelector('#preferences').elements;
        const changes = {};
        const budget = query.match(/(?:до|up to|бюджет)\s*[:=]?\s*(?:£\s*)?(\d+(?:[ ,.]\d{3})*)(?:\s*(тис\.?|k))?(?!\d)/i)
            ?? query.match(/£\s*(\d+(?:[ ,.]\d{3})*)/);
        if (budget) {
            changes.maxPrice = Number(budget[1].replace(/[ ,.]/g, '')) * (budget[2] ? 1000 : 1);
            if (changes.maxPrice <= Number(fields.minPrice.value)) changes.minPrice = 0;
        }
        const brand = Array.from(fields.brand.options).find(option =>
            option.value && query.includes(option.value.toLowerCase()));
        if (brand) changes.brand = brand.value;
        if (/тойот/.test(query)) changes.brand = 'Toyota';
        if (/автомат|\bautomatic\b/.test(query)) changes.transmission = 'Automatic';
        if (/механік|механіч|\bmanual\b/.test(query)) changes.transmission = 'Manual';
        if (/бензин|\bpetrol\b/.test(query)) changes.fuel = 'Petrol';
        if (/дизел|\bdiesel\b/.test(query)) changes.fuel = 'Diesel';
        if (/гібрид|\bhybrid\b/.test(query)) changes.fuel = 'Hybrid';
        if (!Object.keys(changes).length) {
            add('Car Compass', prompt());
            return;
        }
        if (changes.maxPrice !== undefined && (changes.maxPrice < 1 || changes.maxPrice > 300000)) {
            add('Car Compass', localized('Вкажіть бюджет від £1 до £300 000.', 'Enter a budget from £1 to £300,000.'));
            return;
        }
        for (const [key, value] of Object.entries(changes)) fields.namedItem(key).value = value;
        dirty();
        await search();
        if (!lastResult) {
            add('Car Compass', localized('Перевірте параметри форми та повторіть запит.', 'Check the form settings and try again.'));
            return;
        }
        const first = lastResult.items[0]?.car;
        const answer = first
            ? localized(
                'Знайдено ' + lastResult.eligible + '. Перший варіант: ' + first.brand + ' ' + first.model + ', ' + first.year + ', ' + money(first.price) + '. Пояснення бала є у картці.',
                lastResult.eligible + ' matches. First option: ' + first.brand + ' ' + first.model + ', ' + first.year + ', ' + money(first.price) + '. Open its card for the score explanation.')
            : localized('За цими умовами авто немає. Спробуйте змінити бюджет або фільтри.', 'No cars meet these filters. Try changing the budget or filters.');
        add('Car Compass', answer);
    });
})();
