'use strict';
(() => {
  const $ = selector => document.querySelector(selector);
  const $$ = selector => [...document.querySelectorAll(selector)];
  const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  const copy = value => JSON.parse(JSON.stringify(value));
  const dictionary = {
    en: {
      skip:'Skip to content',brandSub:'A LEARNING RECOMMENDER',workLabel:'RECOMMENDATION SYSTEMS / 01',eyebrow:'FROM INTEREST TO NEXT STEP',headline:'Find your next programming skill.',intro:'Choose a learning profile, tune your interests and discover how a recommendation is calculated. Every result comes with an explanation.',assignmentEyebrow:'THE ASSIGNMENT',assignmentTitle:'Develop a recommendation system concept',assignmentText:'Choose a domain; define at least five resource types and five user types; build a preference matrix; describe the algorithms mathematically; create use case, class, component and sequence UML diagrams.',synthetic:'Educational demonstration. The learning resources, preference matrix and vote counts are illustrative data, not a survey or a real course marketplace.',tabRecommendations:'Recommendations',tabMatrix:'Interests & ratings',tabConcept:'Concept & UML',loading:'Loading the learning catalog…',retry:'Try again',settingsEyebrow:'YOUR LEARNING DIRECTION',settingsTitle:'Make it yours',profile:'Learning profile',algorithm:'Ranking method',hybrid:'Blended score',content:'Interest match',popularity:'Smoothed popularity',alpha:'Popularity weight α',alphaHint:'0 = personal interests · 1 = popularity',topN:'Number of results',preferences:'Preferences',editMatrix:'Edit matrix ↗',coldStart:'No interests yet',coldStartHint:'Cold start: use popularity until preferences are known.',completed:'Completed materials',completedHint:'Selected materials are removed from the candidate list.',run:'Build my learning list',running:'Calculating…',runHint:'Calculated by the C# service using the current matrix. No model training or account is required.',resultsEyebrow:'A CLEAR NEXT STEP',resultsTitle:'Your learning shortlist',waiting:'Ready when you are',exportHint:'Save the request, scores and explanations.',matrixEyebrow:'FIVE PROFILES × FIVE CATEGORIES',matrixTitle:'Category-interest matrix P',matrixIntro:'Each row represents a user type. Set interest in each category from 1 (low) to 5 (high). These are direct category preferences, not observed ratings of individual courses.',reset:'Restore defaults',matrixCaption:'P · explicit category interests · values from 1 to 5',matrixHint:'Changes apply to the next calculation. Previous results are cleared when inputs change.',backToRanking:'Use this matrix',umlEyebrow:'FOUR VIEWS OF ONE SYSTEM',umlTitle:'From concept to implementation',umlIntro:'The diagrams describe the same browser, API, catalog and recommendation engine used in this application.',author:'Created by Mykola Kosmachevskyi',footerNote:'Tech Path · Recommendation Systems · Work 01',ready:'Catalog ready. Choose your settings and build a learning list.',updated:'Inputs changed. Run the calculation to refresh the results.',complete:'Recommendations calculated.',requestError:'The service could not complete the request. Please try again.',invalidMatrix:'Every matrix cell must be a whole number from 1 to 5.',emptyTitle:'Your interests set the direction.',emptyText:'Start with a profile or edit the matrix. The server will rank learning materials and show why each one fits.',staleTitle:'Your preferences have changed.',staleText:'Build the list again to see results for the current inputs.',emptyCandidates:'Nothing left in the candidate list.',emptyCandidatesText:'Uncheck one or more completed materials to include them again.',ranked:'Results ready',resultCount:'Materials selected',candidates:'Available candidates',effectiveMethod:'Effective method',rankPoints:'RANK POINTS',personal:'Personal fit',baseline:'Popularity',rawFit:'Preference fit',why:'Why this material?',markCompleted:'Mark as completed',contributionHint:'Category contributions sum to the raw preference fit on the 1–5 scale. Ranking points are not a probability of success.',weight:'weight',preference:'interest',votes:'Illustrative positive votes',coldNote:'Cold start is active: ranking uses smoothed popularity, regardless of the selected method.',contentExplanation:'The utility score matches your explicit category interests to the features of each learning block.',popularityExplanation:'The ranking uses the same smoothed popularity baseline for every profile.',hybridExplanation:'The blended score combines explicit-interest utility and smoothed popularity. It does not use collaborative filtering.',matrixProfile:'User type',openSvg:'Open SVG ↗',diagramHint:'Use horizontal scrolling on smaller screens. The source diagram opens at full size.',calcStatus:'The C# service is calculating recommendations…',downloaded:'Export downloaded.',language:'Language',currentPreferences:'Current preferences',scoreScale:'Scores are shown on a 0–100 ranking scale.',resetDone:'Default preferences restored. Calculate a new list.'
    },
    uk: {
      skip:'Перейти до вмісту',brandSub:'РЕКОМЕНДАЦІЇ ДЛЯ НАВЧАННЯ',workLabel:'РЕКОМЕНДАЦІЙНІ СИСТЕМИ / 01',eyebrow:'ВІД ІНТЕРЕСУ ДО НАСТУПНОГО КРОКУ',headline:'Знайдіть наступну навичку в програмуванні.',intro:'Оберіть навчальний профіль, налаштуйте інтереси й дізнайтеся, як обчислюється рекомендація. Кожен результат містить пояснення.',assignmentEyebrow:'УМОВА ЗАВДАННЯ',assignmentTitle:'Розробка концепції рекомендаційної системи',assignmentText:'Оберіть предметну область; визначте щонайменше п’ять типів матеріалів і п’ять типів користувачів; побудуйте матрицю переваг; математично опишіть алгоритми; створіть UML-діаграми варіантів використання, класів, компонентів та послідовності.',synthetic:'Навчальна демонстрація. Матеріали, матриця переваг і кількість голосів — ілюстративні дані, а не результати опитування чи каталог реальних курсів.',tabRecommendations:'Рекомендації',tabMatrix:'Інтереси й оцінки',tabConcept:'Концепція та UML',loading:'Завантаження навчального каталогу…',retry:'Спробувати ще раз',settingsEyebrow:'ВАШ НАВЧАЛЬНИЙ НАПРЯМ',settingsTitle:'Налаштуйте під себе',profile:'Навчальний профіль',algorithm:'Метод ранжування',hybrid:'Змішаний бал',content:'Відповідність інтересам',popularity:'Згладжена популярність',alpha:'Вага популярності α',alphaHint:'0 = особисті інтереси · 1 = популярність',topN:'Кількість результатів',preferences:'Переваги',editMatrix:'Змінити матрицю ↗',coldStart:'Інтереси ще невідомі',coldStartHint:'Холодний старт: використовуємо популярність, доки немає переваг.',completed:'Опрацьовані матеріали',completedHint:'Позначені матеріали вилучаються зі списку кандидатів.',run:'Побудувати навчальний список',running:'Обчислення…',runHint:'Сервіс C# використовує поточну матрицю. Навчання моделі чи обліковий запис не потрібні.',resultsEyebrow:'ЗРОЗУМІЛИЙ НАСТУПНИЙ КРОК',resultsTitle:'Ваш навчальний список',waiting:'Готово до запуску',exportHint:'Збережіть запит, оцінки та пояснення.',matrixEyebrow:'П’ЯТЬ ПРОФІЛІВ × П’ЯТЬ КАТЕГОРІЙ',matrixTitle:'Матриця інтересів до напрямів P',matrixIntro:'Кожен рядок — тип користувача. Задайте інтерес до категорії від 1 (низький) до 5 (високий). Це прямі переваги щодо категорій, а не спостережені оцінки окремих курсів.',reset:'Відновити початкові',matrixCaption:'P · явні інтереси до напрямів · значення від 1 до 5',matrixHint:'Зміни застосовуються під час наступного обчислення. Після редагування попередні результати очищуються.',backToRanking:'Використати цю матрицю',umlEyebrow:'ЧОТИРИ ПОГЛЯДИ НА ОДНУ СИСТЕМУ',umlTitle:'Від концепції до реалізації',umlIntro:'Діаграми описують той самий браузер, API, каталог і механізм рекомендацій, які працюють у застосунку.',author:'Виконав Микола Космачевський',footerNote:'Tech Path · Рекомендаційні системи · Робота 01',ready:'Каталог завантажено. Оберіть параметри та побудуйте навчальний список.',updated:'Параметри змінено. Запустіть обчислення, щоб оновити результати.',complete:'Рекомендації обчислено.',requestError:'Сервіс не зміг виконати запит. Спробуйте ще раз.',invalidMatrix:'Кожне значення матриці має бути цілим числом від 1 до 5.',emptyTitle:'Ваші інтереси задають напрям.',emptyText:'Почніть із профілю або змініть матрицю. Сервер упорядкує навчальні матеріали та пояснить відповідність.',staleTitle:'Ваші переваги змінилися.',staleText:'Побудуйте список повторно, щоб побачити результат для поточних параметрів.',emptyCandidates:'У списку кандидатів нічого не залишилося.',emptyCandidatesText:'Зніміть позначку з одного чи кількох опрацьованих матеріалів.',ranked:'Результат готовий',resultCount:'Відібрано матеріалів',candidates:'Доступно кандидатів',effectiveMethod:'Застосований метод',rankPoints:'БАЛ РАНЖУВАННЯ',personal:'Особиста відповідність',baseline:'Популярність',rawFit:'Відповідність перевагам',why:'Чому цей матеріал?',markCompleted:'Позначити опрацьованим',contributionHint:'Внески категорій у сумі дорівнюють відповідності перевагам за шкалою 1–5. Бал ранжування не є ймовірністю успіху.',weight:'вага',preference:'інтерес',votes:'Навчальні позитивні голоси',coldNote:'Активний холодний старт: ранжування використовує згладжену популярність незалежно від обраного методу.',contentExplanation:'Функція корисності зіставляє явні інтереси до напрямів з ознаками кожного навчального блоку.',popularityExplanation:'Ранжування використовує однакову згладжену популярність для всіх профілів.',hybridExplanation:'Змішаний бал поєднує корисність за явними інтересами та згладжену популярність. Колаборативна фільтрація не використовується.',matrixProfile:'Тип користувача',openSvg:'Відкрити SVG ↗',diagramHint:'На вузькому екрані прокручуйте діаграму горизонтально. Оригінал відкривається в повному розмірі.',calcStatus:'Сервіс C# обчислює рекомендації…',downloaded:'Експорт завантажено.',language:'Мова',currentPreferences:'Поточні переваги',scoreScale:'Оцінки відображено як бали ранжування від 0 до 100.',resetDone:'Початкові переваги відновлено. Обчисліть новий список.'
    }
  };
  Object.assign(dictionary.en, {
    brandSub:'YOUR C# LEARNING COMPASS',eyebrow:'ONE FOUNDATION. SIX DIRECTIONS.',headline:'Choose your path with C#.',intro:'Build a shared C# foundation, then explore web, desktop, security, mobile, machine learning or DevOps. Follow prerequisites, track your progress and understand every recommendation.',synthetic:'A learning prototype with curated C# topics. Preference values and popularity votes are illustrative data. Topic links point to official learning resources.',matrixEyebrow:'SEVEN PROFILES × SIX DIRECTIONS',tabRoadmap:'C# roadmaps',tabRecommendations:'Find my direction',ready:'Roadmap ready. Choose a direction or explore your recommendations.',footerNote:'Tech Path · Personalized C# Roadmaps · Work 01',emptyText:'Choose a profile or edit the matrix. The C# service will rank learning topics and explain their fit.',completed:'Topics excluded from ranking',completedHint:'These topic cards are removed from the shortlist. Roadmap completion is tracked separately by individual skills.',markCompleted:'Exclude this topic',openRoadmap:'Explore this roadmap',roadmapHeading:'Where will you take C#?',roadmapIntro:'Six specializations share the same starting point. Choose a direction to see its ordered learning path.',roadmapLocal:'Progress stays in this browser. The C# API checks prerequisite dependencies; no account is required.',foundation:'Shared C# foundation',specialization:'Your specialization',completedNode:'Completed',availableNode:'Ready to learn',lockedNode:'Prerequisites needed',markLearned:'Mark as learned',undoLearned:'Undo completion',requirements:'Prerequisites',noneRequired:'No prerequisites — start here.',openResource:'Read official material ↗',progress:'Learning progress',skillsCompleted:'skills completed',nextStep:'Next step',allDone:'Path completed',allDoneText:'You have marked every skill in this path as learned. Explore another direction or revisit a topic.',jumpNext:'Go to next skill ↓',resetProgress:'Reset all progress',exportProgress:'Export progress JSON ↓',foundationHint:'These six skills are shared across every direction. Completing them once unlocks all six specializations.',branchHint:'Follow the prerequisite links before marking a skill as learned.',roadmapLoading:'Checking your learning path…',roadmapSaved:'Learning progress updated.',roadmapReset:'All local learning progress has been reset.',roadmapError:'The learning path could not be updated.',routeCount:'6 directions',skillCount:'42 connected skills',branchSkills:'6 shared + 6 specialist skills',prereqModel:'A skill is available when all its prerequisites are completed.',learningScope:'Marking a skill is a personal study record, not a certificate or an automated assessment.',roadmapUnavailable:'The roadmap catalog is not available. Reload after the service has been updated.',topic:'Topic details',profile:'Learner profile'
  });
  Object.assign(dictionary.uk, {
    brandSub:'ВАШ НАВЧАЛЬНИЙ КОМПАС C#',eyebrow:'СПІЛЬНА БАЗА. ШІСТЬ НАПРЯМІВ.',headline:'Оберіть свій шлях із C#.',intro:'Опануйте спільну базу C#, а потім перейдіть до вебу, desktop, кібербезпеки, мобільної розробки, машинного навчання чи DevOps. Враховуйте передумови, відстежуйте прогрес і розумійте кожну рекомендацію.',synthetic:'Навчальний прототип із добіркою тем C#. Значення переваг і голоси популярності є ілюстративними. Посилання тем ведуть на офіційні навчальні матеріали.',matrixEyebrow:'СІМ ПРОФІЛІВ × ШІСТЬ НАПРЯМІВ',tabRoadmap:'Маршрути C#',tabRecommendations:'Обрати напрям',ready:'Маршрут готовий. Оберіть напрям або перегляньте рекомендації.',footerNote:'Tech Path · Персоналізовані C#-маршрути · Робота 01',emptyText:'Оберіть профіль або змініть матрицю. Сервіс C# упорядкує навчальні теми та пояснить їх відповідність.',completed:'Теми, виключені з рейтингу',completedHint:'Ці картки тем не потрапляють до рекомендацій. Прогрес маршруту ведеться окремо для конкретних навичок.',markCompleted:'Виключити цю тему',openRoadmap:'Переглянути цей маршрут',roadmapHeading:'Куди ви підете з C#?',roadmapIntro:'Шість спеціалізацій починаються зі спільної бази. Оберіть напрям, щоб побачити послідовний навчальний шлях.',roadmapLocal:'Прогрес зберігається в цьому браузері. API на C# перевіряє залежності між темами; обліковий запис не потрібен.',foundation:'Спільна база C#',specialization:'Ваша спеціалізація',completedNode:'Опановано',availableNode:'Можна вивчати',lockedNode:'Потрібні передумови',markLearned:'Позначити опанованим',undoLearned:'Скасувати позначку',requirements:'Передумови',noneRequired:'Передумов немає — почніть тут.',openResource:'Офіційний матеріал ↗',progress:'Навчальний прогрес',skillsCompleted:'навичок опановано',nextStep:'Наступний крок',allDone:'Маршрут завершено',allDoneText:'Усі навички цього маршруту позначені як опановані. Оберіть інший напрям або поверніться до теми.',jumpNext:'До наступної навички ↓',resetProgress:'Скинути весь прогрес',exportProgress:'Експорт прогресу JSON ↓',foundationHint:'Ці шість навичок спільні для всіх напрямів. Опанувавши їх один раз, ви відкриєте спеціалізації.',branchHint:'Враховуйте зв’язки передумов, перш ніж позначати навичку як опановану.',roadmapLoading:'Перевіряємо навчальний маршрут…',roadmapSaved:'Навчальний прогрес оновлено.',roadmapReset:'Увесь локальний навчальний прогрес скинуто.',roadmapError:'Не вдалося оновити навчальний маршрут.',routeCount:'6 напрямів',skillCount:'42 пов’язані навички',branchSkills:'6 спільних + 6 фахових навичок',prereqModel:'Навичку можна вивчати, коли опановані всі її передумови.',learningScope:'Позначка про опанування — особистий запис про навчання, а не сертифікат чи автоматична перевірка знань.',roadmapUnavailable:'Каталог маршрутів ще недоступний. Оновіть сторінку після оновлення сервісу.',topic:'Про тему',profile:'Профіль навчання'
  });
  let lang = 'en';
  try { lang = new URLSearchParams(location.search).get('lang') || localStorage.getItem('tech-path-language') || 'en'; } catch { /* Storage is optional. */ }
  lang = lang === 'uk' ? 'uk' : 'en';
  const t = key => dictionary[lang][key] ?? dictionary.en[key] ?? key;
  const localize = value => typeof value === 'string' ? value : value?.[lang] ?? value?.en ?? '';
  const number = (value, digits = 2) => new Intl.NumberFormat(lang === 'uk' ? 'uk-UA' : 'en-GB', {maximumFractionDigits:digits}).format(value);
  const state = {config:null,matrix:[],profileId:'beginner',algorithm:'hybrid',alpha:.25,topN:5,coldStart:false,excluded:new Set(),response:null,request:null,view:'roadmap',busy:false,version:0,stale:false,status:'loading',trackId:'web',completedNodes:new Set(),roadmapResponse:null,roadmapBusy:false,roadmapVersion:0};
  const method = value => t(value === 'content' ? 'content' : value === 'popularity' ? 'popularity' : 'hybrid');
  function setStatus(key) { state.status = key; $('#status').textContent = t(key); }
  function showError(message) { $('#error').textContent = message; $('#error').hidden = false; }
  function clearError() { $('#error').hidden = true; $('#error').textContent = ''; }
  function setView(view) {
    state.view = view;
    $$('.view-panel').forEach(panel => panel.hidden = panel.id !== `view-${view}`);
    $$('[data-view]').forEach(button => { const active = button.dataset.view === view; button.classList.toggle('active',active); if(active) button.setAttribute('aria-current','page'); else button.removeAttribute('aria-current'); });
  }
  function applyLanguage() {
    document.documentElement.lang = lang;
    document.title = lang === 'uk' ? 'Tech Path · Навчальні маршрути C#' : 'Tech Path · C# Learning Roadmaps';
    $$('[data-i18n]').forEach(element => { element.textContent = t(element.dataset.i18n); });
    $$('[data-language]').forEach(button => button.setAttribute('aria-pressed',String(button.dataset.language === lang)));
    $('.language-switch').setAttribute('aria-label',t('language'));
    $('#profile-preview').setAttribute('aria-label',t('currentPreferences'));
    $('#status').textContent = t(state.status);
    renderConcept();
    if(state.config) { renderControls(); renderMatrix(); renderProfiles(); renderRoadmap(); }
    renderResults();
    updateBusy();
  }
  function renderControls() {
    const c = state.config;
    $('#profile').innerHTML = c.profiles.map(profile => `<option value="${esc(profile.id)}">${esc(localize(profile.name))}</option>`).join('');
    $('#profile').value = state.profileId;
    $('#algorithm').value = state.algorithm;
    $('#alpha').value = state.alpha;
    $('#alpha-value').textContent = number(state.alpha,2);
    $('#top-n').innerHTML = c.resources.map((_, index) => `<option value="${index+1}">${index+1}</option>`).join('');
    $('#top-n').value = state.topN;
    $('#cold-start').checked = state.coldStart;
    $('#excluded-count').textContent = String(state.excluded.size);
    $('#excluded-list').innerHTML = c.resources.map(resource => `<label class="resource-check"><input type="checkbox" data-exclude="${esc(resource.id)}"${state.excluded.has(resource.id) ? ' checked' : ''}><span>${esc(localize(resource.title))}</span></label>`).join('');
    const profileIndex = c.profiles.findIndex(profile => profile.id === state.profileId);
    $('#profile-description').textContent = localize(c.profiles[profileIndex].description);
    $('#profile-preview').innerHTML = c.categories.map((category,index) => {
      const value = state.matrix[profileIndex][index];
      return `<div class="interest-row"><span>${esc(localize(category.name))}</span><span class="interest-track"><i style="width:${Number.isFinite(value) ? value/5*100 : 0}%"></i></span><b>${Number.isFinite(value) ? value : '—'}</b></div>`;
    }).join('');
    ['profile','algorithm','top-n','cold-start','reset-matrix'].forEach(id => $(`#${id}`).disabled = false);
    $('#alpha').disabled = state.algorithm !== 'hybrid' || state.coldStart;
  }
  function renderMatrix() {
    const c = state.config;
    $('#preference-table thead').innerHTML = `<tr><th scope="col">${t('matrixProfile')}</th>${c.categories.map(category => `<th scope="col">${esc(localize(category.name))}</th>`).join('')}</tr>`;
    $('#preference-table tbody').innerHTML = c.profiles.map((profile,row) => `<tr class="${profile.id === state.profileId ? 'selected-profile' : ''}"><th scope="row">${esc(localize(profile.name))}</th>${c.categories.map((category,column) => `<td><input type="number" min="1" max="5" step="1" inputmode="numeric" data-matrix-row="${row}" data-matrix-column="${column}" value="${Number.isFinite(state.matrix[row][column]) ? state.matrix[row][column] : ''}" aria-label="${esc(`${localize(profile.name)} · ${localize(category.name)}`)}"></td>`).join('')}</tr>`).join('');
    renderExampleRatings();
  }
  function renderExampleRatings() {
    const example = state.config?.exampleRatings;
    const area = $('#rating-example');
    if(!example) { area.innerHTML = ''; return; }
    const uk = lang === 'uk';
    const title = uk ? 'Матриця оцінок R: користувач × матеріал' : 'Rating matrix R: users × items';
    const description = uk ? 'Окремий навчальний приклад явних оцінок 1–5. «—» означає невідомо (JSON null), а не нуль. P описує інтереси до напрямів; R — оцінки конкретних блоків; C і H — обчислені бали. Це різні дані.' : 'A separate teaching example of explicit 1–5 ratings. “—” means unknown (JSON null), not zero. P holds category interests; R holds ratings of individual blocks; C and H are calculated scores. These are different data.';
    const codes = example.resourceIds.map((id,index)=>({id,code:'A'+String(index+1).padStart(2,'0')}));
    const rows = example.users.map((user,row)=> {
      const profile = state.config.profiles.find(item=>item.id===user.profileId);
      return `<tr><th scope="row">${esc(user.id)}<small>${esc(localize(profile?.name??user.profileId))}</small></th>${example.values[row].map(value=>`<td class="${value===null?'unknown-rating':''}">${value===null?'—':esc(value)}</td>`).join('')}</tr>`;
    }).join('');
    const legend = codes.map(({id,code})=>`<li><b>${code}</b> ${esc(localize(state.config.resources.find(item=>item.id===id)?.title??id))}</li>`).join('');
    area.innerHTML = `<article class="panel rating-example"><p class="eyebrow">R / 7 × 13</p><h2>${title}</h2><p>${description}</p><p class="field-note">${esc(localize(example.assumptions))}</p><div class="table-scroll" tabindex="0" aria-label="${esc(title)}"><table class="ratings-table"><caption>${title}</caption><thead><tr><th scope="col">${uk?'Умовний користувач / тип':'Illustrative user / type'}</th>${codes.map(({id,code})=>`<th scope="col"><abbr title="${esc(localize(state.config.resources.find(item=>item.id===id)?.title??id))}">${code}</abbr></th>`).join('')}</tr></thead><tbody>${rows}</tbody></table></div><ul class="ratings-legend">${legend}</ul></article>`;
  }
  function renderProfiles() {
    $('#profile-cards').innerHTML = state.config.profiles.map((profile,index) => `<article class="profile-card"><span>0${index+1}</span><h3>${esc(localize(profile.name))}</h3><p>${esc(localize(profile.description))}</p></article>`).join('');
  }
  function updateBusy() {
    $('#run').disabled = !state.config || state.busy;
    $('#run span:first-child').textContent = t(state.busy ? 'running' : 'run');
    $('#results-area').setAttribute('aria-busy',String(state.busy));
  }
  function invalidate() {
    state.version++; state.response = null; state.request = null; state.busy = false; state.stale = true;
    clearError(); setStatus('updated'); renderResults(); updateBusy();
  }
  function emptyMarkup(title,text) { return `<div class="empty-state"><span class="empty-symbol" aria-hidden="true">&lt;/&gt;</span><h3>${esc(t(title))}</h3><p>${esc(t(text))}</p></div>`; }
  function renderResults() {
    const response = state.response;
    $('#export-bar').hidden = !response;
    $('#download-json').disabled = !response;
    $('#download-csv').disabled = !response;
    $('#result-badge').textContent = t(response ? 'ranked' : 'waiting');
    $('#result-badge').classList.toggle('ready',Boolean(response));
    if(!response || !state.config) { $('#results').innerHTML = emptyMarkup(state.stale ? 'staleTitle' : 'emptyTitle',state.stale ? 'staleText' : 'emptyText'); return; }
    const summary = `<div class="result-summary"><div><small>${t('resultCount')}</small><strong>${response.results.length} / ${state.request.topN}</strong></div><div><small>${t('candidates')}</small><strong>${response.candidateCount}</strong></div><div><small>${t('effectiveMethod')}</small><strong class="method">${esc(method(response.effectiveAlgorithm))}</strong></div></div>`;
    const explanation = state.request.coldStart ? t('coldNote') : t(`${response.effectiveAlgorithm}Explanation`);
    if(!response.results.length) { $('#results').innerHTML = summary + emptyMarkup('emptyCandidates','emptyCandidatesText'); return; }
    $('#results').innerHTML = summary + `<p class="status-note">${esc(explanation)} ${esc(t('scoreScale'))}</p><div class="ranking-list">` + response.results.map(result => {
      const resource = state.config.resources.find(item => item.id === result.resourceId);
      const contributions = result.contributions.filter(contribution => contribution.weight > 0);
      const tags = contributions.map(contribution => { const category = state.config.categories.find(item => item.id === contribution.categoryId); return `<span class="category-tag">${esc(localize(category.name))} · ${number(contribution.weight,1)}</span>`; }).join('');
      const bars = contributions.map(contribution => { const category = state.config.categories.find(item => item.id === contribution.categoryId); return `<div class="contribution-row"><span>${esc(localize(category.name))}</span><span class="interest-track"><i style="width:${Math.max(0,Math.min(100,contribution.contribution/5*100))}%"></i></span><b>${number(contribution.contribution,3)}</b></div>`; }).join('');
      const terms = contributions.map(contribution => `${number(contribution.preference,1)} × ${number(contribution.weight,1)}`).join(' + ');
      return `<article class="resource-card"><span class="rank-number">${String(result.rank).padStart(2,'0')}</span><div><div class="resource-title-row"><h3>${esc(localize(resource.title))}</h3><span class="score-pill">${number(result.score*100,2)}<small>${t('rankPoints')}</small></span></div><p class="resource-description">${esc(localize(resource.description))}</p><div class="category-tags">${tags}</div><div class="score-components"><span>${t('personal')}: <b>${number(result.contentScore*100,2)}</b></span><span>${t('baseline')}: <b>${number(result.popularityScore*100,2)}</b></span><span>${t('rawFit')}: <b>${number(result.preferenceScore,3)} / 5</b></span></div><details><summary>${t('why')}</summary><div class="explanation">${bars}<p>(${esc(terms)}) / ${number(contributions.reduce((total,item) => total+item.weight,0),1)} = ${number(result.preferenceScore,3)}</p><p>${t('votes')}: ${resource.positiveVotes} / ${resource.totalVotes}; p₀ = ${number(response.globalPrior,3)}; m = ${response.priorWeight}.</p><p>${t('contributionHint')}</p></div></details><button type="button" class="roadmap-link" data-resource-track="${esc(resource.trackId||state.trackId)}">${t('openRoadmap')} ↗</button><button type="button" class="complete-button" data-complete="${esc(resource.id)}">${t('markCompleted')}</button></div></article>`;
    }).join('') + '</div>';
  }
  function renderConcept() {
    const uk = lang === 'uk';
    const purpose = uk ? ['Призначення системи','Tech Path рекомендує навчальні теми й персоналізовані маршрути C# для шести напрямів: веб, desktop, кібербезпека, мобільна розробка, машинне навчання та DevOps. Усі маршрути починаються зі спільної бази C#.','Сім шаблонів профілів та шість напрямів утворюють матрицю явних інтересів P 7 × 6. Окремий приклад R 7 × 13 містить синтетичні оцінки конкретних матеріалів; null означає невідому оцінку. Ранжований список допомагає обрати напрям, а граф передумов визначає доступний наступний крок.','Дані та межі','Каталог містить 13 карток навчальних тем і 42 вузли маршрутів. Технічні теми мають посилання на офіційні матеріали. Матриця інтересів і голоси популярності є навчальними прикладами, а не результатами опитування.'] : ['Purpose of the system','Tech Path recommends learning topics and personalized C# roadmaps in six directions: web, desktop, cybersecurity, mobile, machine learning and DevOps. Every roadmap begins with a shared C# foundation.','Seven profile templates and six directions form the explicit-interest matrix P, 7 × 6. A separate example R, 7 × 13, contains synthetic ratings of individual learning blocks; null means unknown. The ranked shortlist helps choose a direction, while a prerequisite graph determines the available next step.','Data and scope','The catalog contains 13 learning-topic cards and 42 roadmap nodes. Technical topics link to official learning materials. Interest values and popularity votes are educational fixtures, not survey results.'];
    const architecture = uk ? ['Структура та логіка','Браузер зберігає мову й прогрес локально. API перевіряє запити; RecommendationEngine ранжує теми з ResourceCatalog, а RoadmapService перевіряє граф RoadmapCatalog і визначає наступну доступну навичку.','Передумови та прогрес','Маршрут — орієнтований ациклічний граф G = (V, E). Вузол v доступний, коли всі його передумови входять до множини опанованих C: Pred(v) ⊆ C. Наступним є перший доступний неопанований вузол у порядку маршруту. Прогрес дорівнює |C ∩ Vмаршруту| / |Vмаршруту|.','Скасування позначки також вилучає залежні опановані вузли. Прогрес не надсилається до бази даних: API обчислює відповідь без збереження. Позначка не є перевіркою знань. У напрямі ML вивчається ML.NET; сам рекомендаційний прототип використовує прозорі формули без навчання моделі.'] : ['Structure and interaction','The browser stores language and progress locally. The API validates requests; RecommendationEngine ranks topics from ResourceCatalog, while RoadmapService checks the RoadmapCatalog graph and determines the next available skill.','Prerequisites and progress','A roadmap is a directed acyclic graph G = (V, E). A node v is available when every prerequisite belongs to the completed set C: Pred(v) ⊆ C. The next step is the first available incomplete node in route order. Progress is |C ∩ Vroute| / |Vroute|.','Undoing completion also removes completed dependent nodes. The API calculates a response without storing progress in a database. A completion mark is not a knowledge assessment. The ML direction covers ML.NET; this recommendation prototype uses transparent formulas without model training.'];
    const math = uk ? ['Математична модель','Нехай pᵤⱼ ∈ {1,2,3,4,5} — перевага профілю u для категорії j, а xᵢⱼ ≥ 0 — вага категорії j у матеріалі i. Основна категорія має вагу 1; додаткова може мати вагу 0,5.','Ознакова функція корисності','Зважена середня перевага cᵤᵢ належить [1,5]. Нормалізована оцінка Cᵤᵢ належить [0,1]. Внесок категорії pᵤⱼxᵢⱼ / Σⱼxᵢⱼ показано в поясненні.','Згладжена популярність','vᵢ — позитивні голоси, nᵢ — усі голоси. p₀ = Σᵢvᵢ / Σᵢnᵢ — спільна апріорна частка; m = 10 — вага апріорних спостережень. Це одна неперсональна базова оцінка для всіх профілів.','Змішаний бал','α ∈ [0,1] задає вагу популярності. За холодного старту використовується Bᵢ незалежно від обраного методу. Опрацьовані матеріали відкидаються до ранжування. За рівних оцінок застосовується порядкове порівняння ідентифікаторів. Обираються перші min(N, кількість кандидатів) результатів.'] : ['Mathematical model','Let pᵤⱼ ∈ {1,2,3,4,5} be the preference of profile u for category j, and xᵢⱼ ≥ 0 the weight of category j in resource i. A primary category has weight 1; a secondary category may have weight 0.5.','Feature-based utility score','The weighted preference cᵤᵢ lies in [1,5]. Its normalized score Cᵤᵢ lies in [0,1]. Each category contribution pᵤⱼxᵢⱼ / Σⱼxᵢⱼ is visible in the explanation.','Smoothed popularity','vᵢ is the positive vote count and nᵢ the total count. p₀ = Σᵢvᵢ / Σᵢnᵢ is the global prior; m = 10 is its pseudo-observation weight. This is the same non-personalized baseline for every profile.','Blended score','α ∈ [0,1] controls popularity weight. Cold start uses Bᵢ regardless of the selected method. Completed resources are filtered before ranking. Equal scores are ordered by ordinal resource ID. The first min(N, candidate count) results are selected.'];
    const classification = uk ? ['Класифікація за лекціями','Це система на основі знань і явних вимог (knowledge-based / utility-based) з ознаками навчальних матеріалів. Шаблон профілю дає групову рекомендацію; власне редагування інтересів і прогрес уточнюють результат для користувача. Профіль не навчається з історії оцінок.','Змішаний бал H поєднує відповідність інтересам і популярність. Це не контентно-колаборативний гібрид із лекції: колаборативний компонент не реалізований. Приклад R не використовується для навчання або обчислення балів.'] : ['Classification used in the lectures','This is a knowledge-based / utility-based system using explicit requirements and learning-resource features. A preset profile gives a group recommendation; personal interest edits and progress tailor the result. The profile is not learned from rating history.','Blended score H combines interest matching and popularity. It is not the content-collaborative hybrid described in the lectures: there is no collaborative component. Example R is not used for training or score computation.'];
    $('#concept-content').innerHTML = `<div class="concept-grid"><article class="concept-card full"><p class="eyebrow">${uk ? 'МЕТОД РЕКОМЕНДАЦІЙ' : 'RECOMMENDATION METHOD'}</p><h2>${classification[0]}</h2><p>${classification[1]}</p><p>${classification[2]}</p></article><article class="concept-card"><p class="eyebrow">01 / ${uk ? 'ПРЕДМЕТНА ОБЛАСТЬ' : 'DOMAIN'}</p><h2>${purpose[0]}</h2><p>${purpose[1]}</p><p>${purpose[2]}</p><h3>${purpose[3]}</h3><p>${purpose[4]}</p></article><article class="concept-card"><p class="eyebrow">02 / ${uk ? 'АРХІТЕКТУРА' : 'ARCHITECTURE'}</p><h2>${architecture[0]}</h2><p>${architecture[1]}</p><h3>${architecture[2]}</h3><p>${architecture[3]}</p><p>${architecture[4]}</p></article><article class="concept-card full"><p class="eyebrow">03 / ${uk ? 'АЛГОРИТМИ' : 'ALGORITHMS'}</p><h2>${math[0]}</h2><p>${math[1]}</p><div class="model-steps"><div><h3>${math[2]}</h3><div class="formula">cᵤᵢ = Σⱼ(pᵤⱼ · xᵢⱼ) / Σⱼxᵢⱼ<br>Cᵤᵢ = (cᵤᵢ − 1) / 4</div><p>${math[3]}</p></div><div><h3>${math[4]}</h3><div class="formula">p₀ = Σᵢvᵢ / Σᵢnᵢ<br>Bᵢ = (vᵢ + m · p₀) / (nᵢ + m)</div><p>${math[5]}</p></div><div><h3>${math[6]}</h3><div class="formula">Hᵤᵢ = (1 − α) · Cᵤᵢ + α · Bᵢ<br>${uk ? 'Бал = 100 · оцінка' : 'Points = 100 · score'}</div><p>${math[7]}</p></div></div></article></div>`;
    const diagrams = uk ? [ ['use-case','Діаграма варіантів використання','Користувач обирає напрям, редагує інтереси, переглядає маршрут, позначає навички й отримує пояснені рекомендації.'], ['class','Діаграма класів','Два каталоги та два сервіси працюють із навчальними темами, запитами рекомендацій і графом передумов.'], ['components','Діаграма компонентів','Браузер із локальним сховищем звертається до двох API: ранжування та маршруту. Обчислення виконують сервіси C#.'], ['sequence','Діаграма послідовності','API перевіряє множину опанованих тем, обчислює доступність і наступний крок; браузер зберігає лише прийнятий прогрес.'] ] : [ ['use-case','Use case diagram','A learner chooses a direction, edits interests, explores a roadmap, marks skills and receives explained recommendations.'], ['class','Class diagram','Two catalogs and two services work with learning topics, recommendation requests and the prerequisite graph.'], ['components','Component diagram','The browser and its local storage call the ranking and roadmap APIs. C# services perform the calculations.'], ['sequence','Sequence diagram','The API validates the completed set, calculates availability and the next step; the browser stores only accepted progress.'] ];
    $('#uml-diagrams').innerHTML = diagrams.map(([id,title,description],index) => `<figure class="uml-card"><figcaption class="uml-caption"><div><p class="eyebrow">0${index+1} / UML</p><h3>${title}</h3><p>${description}</p></div><a href="diagrams/${id}-${lang}.svg" target="_blank" rel="noopener noreferrer">${t('openSvg')}</a></figcaption><div class="diagram-scroll"><img src="diagrams/${id}-${lang}.svg" alt="${esc(title)}" loading="lazy"></div><p class="uml-legend">${t('diagramHint')}</p></figure>`).join('');
  }
  const trackIcons = { web:'&lt;/&gt;', desktop:'▣', security:'◇', mobile:'▯', ml:'∑', devops:'∞' };
  function cleanCompleted(ids) {
    const nodes = state.config?.roadmap?.nodes ?? [];
    const known = new Map(nodes.map(node => [node.id,node]));
    const result = new Set(Array.isArray(ids) ? ids.filter(id => typeof id === 'string' && known.has(id)) : []);
    let changed = true;
    while(changed) {
      changed = false;
      for(const id of [...result]) if(known.get(id).prerequisiteIds.some(prerequisite => !result.has(prerequisite))) { result.delete(id); changed = true; }
    }
    return result;
  }
  function persistProgress() {
    try { localStorage.setItem('tech-path-roadmap-v2',JSON.stringify({completedNodeIds:[...state.completedNodes],trackId:state.trackId})); } catch { /* Progress remains available in this tab. */ }
  }
  function renderRoadmap() {
    const catalog = state.config?.roadmap;
    const area = $('#roadmap-content');
    if(!catalog) { area.innerHTML = `<p class="status-note">${esc(t('roadmapUnavailable'))}</p>`; return; }
    const track = catalog.tracks.find(item => item.id === state.trackId) ?? catalog.tracks[0];
    const response = state.roadmapResponse?.trackId === state.trackId ? state.roadmapResponse : null;
    const records = new Map((response?.orderedNodes ?? []).map(item => [item.id,item]));
    const nodeMap = new Map(catalog.nodes.map(node => [node.id,node]));
    const next = nodeMap.get(response?.nextNodeId);
    const progress = Math.max(0,Math.min(100,(response?.progress ?? 0)*100));
    const cards = catalog.tracks.map((item,index) => `<button type="button" class="track-card track-${esc(item.id)} ${item.id===state.trackId?'selected':''}" data-track="${esc(item.id)}" aria-pressed="${item.id===state.trackId}"${state.roadmapBusy?' disabled':''}><span class="track-icon" aria-hidden="true">${trackIcons[item.id]??'C#'}</span><span><small>0${index+1} / C#</small><strong>${esc(localize(item.title))}</strong></span><i aria-hidden="true">↗</i></button>`).join('');
    function nodeCard(id,index) {
      const node = nodeMap.get(id);
      if(!node) return '';
      const record = records.get(id) ?? {status:'locked',unmetPrerequisiteIds:node.prerequisiteIds};
      const completed = record.status === 'completed';
      const available = record.status === 'available';
      const statusText = t(completed?'completedNode':available?'availableNode':'lockedNode');
      const prerequisiteNames = node.prerequisiteIds.map(prerequisite => esc(localize(nodeMap.get(prerequisite)?.title ?? prerequisite))).join(' · ');
      const safeUrl = /^https:\/\/(?:learn\.microsoft\.com|dotnet\.microsoft\.com|owasp\.org|roadmap\.sh)\//.test(node.url) ? node.url : null;
      return `<article class="roadmap-node ${completed?'node-completed':available?'node-available':'node-locked'} ${response?.nextNodeId===id?'node-next':''}" id="skill-${esc(id)}"><span class="node-step" aria-hidden="true">${completed?'✓':String(index+1).padStart(2,'0')}</span><div class="node-body"><div class="node-title"><h3>${esc(localize(node.title))}</h3><span class="node-status">${esc(statusText)}</span></div><p class="node-description">${esc(localize(node.description))}</p><details class="node-details"><summary>${t('topic')}</summary><p><strong>${t('requirements')}:</strong> ${prerequisiteNames||esc(t('noneRequired'))}</p>${safeUrl?`<a href="${esc(safeUrl)}" target="_blank" rel="noopener noreferrer">${t('openResource')}</a>`:''}</details><button type="button" class="node-action" data-node="${esc(id)}"${state.roadmapBusy||(!completed&&!available)?' disabled':''}>${t(completed?'undoLearned':'markLearned')}<span aria-hidden="true">${completed?'↶':'✓'}</span></button></div></article>`;
    }
    area.setAttribute('aria-busy',String(state.roadmapBusy));
    area.innerHTML = `<div class="roadmap-heading"><div><p class="eyebrow">C# / .NET</p><h2>${t('roadmapHeading')}</h2><p>${t('roadmapIntro')}</p></div><div class="roadmap-count"><strong>${catalog.tracks.length}</strong><span>${t('routeCount')}<br>${catalog.nodes.length} ${lang==='uk'?'навички':'skills'}</span></div></div><div class="track-grid" aria-label="${t('specialization')}">${cards}</div><div class="roadmap-local"><span aria-hidden="true">⌁</span><p>${t('roadmapLocal')}</p></div><div class="roadmap-layout"><aside class="route-overview"><span class="route-icon track-${esc(track.id)}" aria-hidden="true">${trackIcons[track.id]??'C#'}</span><p class="eyebrow">${t('specialization')}</p><h2>${esc(localize(track.title))}</h2><p>${esc(localize(track.description))}</p><div class="route-progress"><div><span>${t('progress')}</span><strong>${number(progress,0)}%</strong></div><div class="progress-track" role="progressbar" aria-label="${t('progress')}" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${Math.round(progress)}"><i style="width:${progress}%"></i></div><small>${response?.completedCount??0} / ${catalog.foundationIds.length+track.nodeIds.length} ${t('skillsCompleted')}</small></div><div class="next-skill"><small>${t(!response?'roadmapLoading':next?'nextStep':'allDone')}</small><strong>${!response?t('roadmapLoading'):next?esc(localize(next.title)):t('allDoneText')}</strong>${next?`<button type="button" data-jump-node="${esc(next.id)}">${t('jumpNext')}</button>`:''}</div><div class="route-tools"><button type="button" class="secondary-button" data-export-progress${!response||state.roadmapBusy?' disabled':''}>${t('exportProgress')}</button><button type="button" class="text-button" data-reset-progress${!state.completedNodes.size||state.roadmapBusy?' disabled':''}>${t('resetProgress')}</button></div><p class="learning-scope">${t('learningScope')}</p></aside><div class="route-map"><section class="roadmap-group foundation-group"><div class="roadmap-group-heading"><span class="group-mark">C#</span><div><p class="eyebrow">01 / ${lang==='uk'?'СПІЛЬНА ОСНОВА':'SHARED START'}</p><h2>${t('foundation')}</h2><p>${t('foundationHint')}</p></div></div><div class="roadmap-nodes">${catalog.foundationIds.map(nodeCard).join('')}</div></section><div class="route-connector" aria-hidden="true"><span>↓</span><small>${esc(localize(track.title))}</small></div><section class="roadmap-group branch-group track-${esc(track.id)}"><div class="roadmap-group-heading"><span class="group-mark">${trackIcons[track.id]??'C#'}</span><div><p class="eyebrow">02 / ${t('specialization')}</p><h2>${esc(localize(track.title))}</h2><p>${t('branchHint')}</p></div></div><div class="roadmap-nodes">${track.nodeIds.map((id,index)=>nodeCard(id,index+catalog.foundationIds.length)).join('')}</div></section></div></div>`;
  }
  async function updateRoadmap(nextCompleted = state.completedNodes, statusKey = 'roadmapSaved') {
    if(!state.config?.roadmap) return;
    const version = ++state.roadmapVersion;
    const trackId = state.trackId;
    state.roadmapBusy = true; clearError(); renderRoadmap();
    try {
      const response = await readResponse(await fetch('api/roadmap',{method:'POST',headers:{'Content-Type':'application/json',Accept:'application/json'},body:JSON.stringify({trackId,completedNodeIds:[...nextCompleted]})}));
      if(version !== state.roadmapVersion) return;
      state.completedNodes = new Set(nextCompleted); state.roadmapResponse = response; persistProgress(); setStatus(statusKey);
    } catch(error) { if(version===state.roadmapVersion) showError(error.message||t('roadmapError')); }
    finally { if(version===state.roadmapVersion) { state.roadmapBusy = false; renderRoadmap(); } }
  }
  async function readResponse(response) {
    let data;
    try { data = await response.json(); } catch { throw new Error(t('requestError')); }
    if(!response.ok) throw new Error(data.error || t('requestError'));
    return data;
  }
  async function load() {
    clearError(); $('#retry').hidden = true; setStatus('loading');
    try {
      state.config = await readResponse(await fetch('api/config',{headers:{Accept:'application/json'}}));
      state.matrix = copy(state.config.preferenceMatrix);
      const defaults = state.config.defaultRequest;
      state.profileId = defaults.profileId; state.algorithm = defaults.algorithm; state.alpha = defaults.alpha; state.topN = defaults.topN; state.coldStart = defaults.coldStart; state.excluded = new Set(defaults.excludedResourceIds);
      if(state.config.roadmap) {
        let saved;
        try { saved = JSON.parse(localStorage.getItem('tech-path-roadmap-v2')||'null'); } catch { saved = null; }
        state.completedNodes = cleanCompleted(saved?.completedNodeIds);
        if(state.config.roadmap.tracks.some(track=>track.id===saved?.trackId)) state.trackId=saved.trackId;
      }
      renderControls(); renderMatrix(); renderProfiles(); updateBusy(); renderRoadmap(); setStatus('ready');
      if(state.config.roadmap) await updateRoadmap(state.completedNodes,'ready');
    } catch(error) { showError(error.message || t('requestError')); $('#retry').hidden = false; }
  }
  async function run(event) {
    event.preventDefault();
    if(!state.config || state.busy) return;
    if(!state.matrix.every(row => row.every(value => Number.isInteger(value) && value >= 1 && value <= 5))) { showError(t('invalidMatrix')); setView('matrix'); return; }
    clearError(); state.busy = true; updateBusy(); setStatus('calcStatus');
    const version = ++state.version;
    const request = {profileId:state.profileId,preferenceMatrix:copy(state.matrix),algorithm:state.algorithm,alpha:state.alpha,topN:state.topN,coldStart:state.coldStart,excludedResourceIds:[...state.excluded]};
    try {
      const response = await readResponse(await fetch('api/recommend',{method:'POST',headers:{'Content-Type':'application/json',Accept:'application/json'},body:JSON.stringify(request)}));
      if(version !== state.version) return;
      state.request = request; state.response = response; state.stale = false; renderResults(); setStatus('complete');
    } catch(error) { if(version === state.version) { showError(error.message || t('requestError')); setStatus('ready'); } }
    finally { if(version === state.version) { state.busy = false; updateBusy(); } }
  }
  function download(name,type,content) {
    const url = URL.createObjectURL(new Blob([content],{type}));
    const a = document.createElement('a'); a.href = url; a.download = name; document.body.appendChild(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(url),1000); setStatus('downloaded');
  }
  $('#recommendation-form').addEventListener('submit',run);
  $('#roadmap-content').addEventListener('click',event => {
    const track = event.target.closest('[data-track]');
    if(track&&!state.roadmapBusy) { state.trackId=track.dataset.track; updateRoadmap(); return; }
    const nodeButton = event.target.closest('[data-node]');
    if(nodeButton&&!state.roadmapBusy) {
      const id=nodeButton.dataset.node, next=new Set(state.completedNodes);
      if(next.has(id)) { next.delete(id); updateRoadmap(cleanCompleted([...next])); }
      else if(state.roadmapResponse?.orderedNodes.some(node=>node.id===id&&node.status==='available')) { next.add(id); updateRoadmap(next); }
      return;
    }
    if(event.target.closest('[data-reset-progress]')&&!state.roadmapBusy) { updateRoadmap(new Set(),'roadmapReset'); return; }
    const jump=event.target.closest('[data-jump-node]');
    if(jump) { const node=document.getElementById('skill-'+jump.dataset.jumpNode); node?.scrollIntoView({behavior:'smooth',block:'center'}); node?.querySelector('summary')?.focus({preventScroll:true}); return; }
    if(event.target.closest('[data-export-progress]')&&state.roadmapResponse) download('csharp-roadmap-progress.json','application/json',JSON.stringify({schemaVersion:state.config.schemaVersion,trackId:state.trackId,completedNodeIds:[...state.completedNodes],response:state.roadmapResponse},null,2));
  });
  $('#profile').addEventListener('change',event => { state.profileId = event.target.value; invalidate(); renderControls(); renderMatrix(); });
  $('#algorithm').addEventListener('change',event => { state.algorithm = event.target.value; invalidate(); renderControls(); });
  $('#alpha').addEventListener('input',event => { state.alpha = Number(event.target.value); $('#alpha-value').textContent = number(state.alpha,2); invalidate(); });
  $('#top-n').addEventListener('change',event => { state.topN = Number(event.target.value); invalidate(); });
  $('#cold-start').addEventListener('change',event => { state.coldStart = event.target.checked; invalidate(); renderControls(); });
  $('#excluded-list').addEventListener('change',event => { const id = event.target.dataset.exclude; if(!id) return; if(event.target.checked) state.excluded.add(id); else state.excluded.delete(id); $('#excluded-count').textContent = String(state.excluded.size); invalidate(); });
  $('#results').addEventListener('click',event => { const route=event.target.closest('[data-resource-track]'); if(route) { state.trackId=route.dataset.resourceTrack; setView('roadmap'); updateRoadmap(); return; } const button = event.target.closest('[data-complete]'); if(!button) return; state.excluded.add(button.dataset.complete); invalidate(); renderControls(); });
  $('#preference-table').addEventListener('input',event => { const input = event.target; if(input.dataset.matrixRow === undefined) return; state.matrix[Number(input.dataset.matrixRow)][Number(input.dataset.matrixColumn)] = input.value === '' ? null : Number(input.value); invalidate(); renderControls(); });
  $('#reset-matrix').addEventListener('click',() => { state.matrix = copy(state.config.preferenceMatrix); invalidate(); renderMatrix(); renderControls(); setStatus('resetDone'); });
  $$('[data-view]').forEach(button => button.addEventListener('click',() => setView(button.dataset.view)));
  $$('[data-open-matrix]').forEach(button => button.addEventListener('click',() => setView('matrix')));
  $$('[data-open-recommendations]').forEach(button => button.addEventListener('click',() => setView('recommendations')));
  $$('[data-language]').forEach(button => button.addEventListener('click',() => { lang = button.dataset.language; try { localStorage.setItem('tech-path-language',lang); const url = new URL(location.href); url.searchParams.set('lang',lang); history.replaceState(null,'',url); } catch { /* Preference persistence is optional. */ } applyLanguage(); }));
  $('#retry').addEventListener('click',load);
  $('#download-json').addEventListener('click',() => { if(!state.response) return; download('tech-path-recommendations.json','application/json',JSON.stringify({schemaVersion:state.config.schemaVersion,generatedAt:new Date().toISOString(),dataNote:dictionary.en.synthetic,request:state.request,response:state.response,catalog:{categories:state.config.categories,profiles:state.config.profiles,resources:state.config.resources}},null,2)); });
  $('#download-csv').addEventListener('click',() => {
    if(!state.response) return;
    const rows = [['rank','resourceId','title','profileId','requestedAlgorithm','effectiveAlgorithm','alpha','score','contentScore','preferenceScore','popularityScore','globalPrior','priorWeight','contributionsJson'],...state.response.results.map(item => [item.rank,item.resourceId,localize(state.config.resources.find(resource => resource.id === item.resourceId).title),state.request.profileId,state.request.algorithm,state.response.effectiveAlgorithm,state.request.alpha,item.score,item.contentScore,item.preferenceScore,item.popularityScore,state.response.globalPrior,state.response.priorWeight,JSON.stringify(item.contributions)])];
    download('tech-path-recommendations.csv','text/csv;charset=utf-8','\ufeff'+rows.map(row => row.map(value => '"'+String(value).replace(/"/g,'""')+'"').join(',')).join('\r\n'));
  });
  applyLanguage(); load();
})();
