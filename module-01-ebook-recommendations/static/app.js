'use strict';
(() => {
  const $ = id => document.getElementById(id);
  const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));
  const list = value => Array.isArray(value) ? value : [];
  const originalText = {};
  document.querySelectorAll('[data-t]').forEach(el => { originalText[el.dataset.t] = el.textContent; });
  const ukrainian = {
    skip:'Перейти до вмісту',brandSub:'АТЛАС КНИЖКОВИХ ВІДКРИТТІВ',edition:'МОДУЛЬ 01 · ВАРІАНТ 09',eyebrow:'ЧИТАЧІ. ЖАНРИ. НЕСПОДІВАНІ ЗВ’ЯЗКИ.',pageTitle:'Знайдіть наступну книгу.',intro:'Дослідіть, як спільні читацькі смаки та жанрові кластери поєднуються в рекомендаціях електронних книг.',stampTitle:'Два погляди. Одна полиця.',stampText:'Колаборативна фільтрація за читачами + жанрова кластеризація',synthetic:'Синтетичні навчальні дані · зерно 2026',loadingData:'Завантажуємо колекцію…',scale:'Шкала оцінок 1–5',tabRecommendations:'Рекомендації',tabData:'Дані',tabClusters:'Жанрові кластери',tabEvaluation:'Оцінювання',tabTheory:'Теорія',experiment:'ВАШ ЕКСПЕРИМЕНТ',controlsTitle:'Налаштуйте відкриття.',reader:'Читач',loading:'Завантаження…',neighbors:'Сусіди',clusters:'Кластери',blend:'Вага CF · α',genreSide:'Жанрові вподобання',cfSide:'Схожість читачів',blendHelp:'Бал = α × нормалізований CF + (1 − α) × вподобання жанрового кластера.',topN:'Кількість рекомендацій',advanced:'Оцінювання та відтворюваність',seed:'Зерно поділу',testFraction:'Частка тестових',splitHelp:'Під час оцінювання модель бачить лише тренувальну вибірку. Підсумкова полиця використовує всі надані оцінки.',run:'Побудувати рекомендації',controlNote:'Невеликий прозорий експеримент. Змініть оцінку, дослідіть сусіда або відкрийте новий жанр.',personalShelf:'ПОЛИЦЯ ДЛЯ ВАШОГО ЧИТАЧА',recommendationsTitle:'Кілька вдалих зв’язків.',exportResults:'Експорт результатів',cfKey:'Прогноз CF: 1–5',hybridKey:'Гібридний бал: 0–1',unratedOnly:'Лише книги без оцінки цього читача',runHint:'Тут з’являться ваші рекомендації.',sharedTaste:'СПІЛЬНІ СМАКИ',neighborsTitle:'Знайомтеся із сусідами.',neighborsHelp:'Косинусна схожість центрованих оцінок; щонайменше дві спільні оцінки. Враховуються лише додатні схожості.',theStartingPoint:'ТОЧКА ВІДЛІКУ',historyTitle:'Уже на полиці.',openCollection:'ВІДКРИТА КОЛЕКЦІЯ',dataTitle:'За кожною оцінкою — смак.',resetData:'Відновити дані',editHelp:'Змініть оцінку, щоб дослідити інший читацький смак. Порожня клітинка — це невідома оцінка, а не нуль. Зміни застосуються під час наступного запуску.',editedData:'ЗМІНЕНІ ДАНІ',exportData:'Експорт даних JSON',importTitle:'Додайте власну колекцію',importHelp:'Імпортуйте JSON-об’єкт із users, books і ratings. Кожній книзі потрібен щонайменше один жанр. Завантажте навчальні дані вище як готовий приклад для редагування.',chooseFile:'Виберіть JSON-файл',pasteJson:'Або вставте JSON',importButton:'Використати колекцію',provenanceTitle:'Навчальні дані з чітким походженням.',provenanceText:'Типову колекцію створено з відтворюваних жанрових уподобань, вигаданих читачів і книг із зерном генератора 2026. Це синтетичні дані, а не вибірка публічної книжкової платформи.',genreLandscape:'ЛАНДШАФТ ЖАНРІВ',clustersTitle:'Схожі полиці поруч.',clustersHelp:'K-means групує книги лише за багатокомпонентними бінарними ознаками жанрів. Оцінки визначають уподобання читача щодо груп, але не самі кластери.',beyondTheShelf:'ПЕРЕВІРКА ЗА МЕЖАМИ ПОЛИЦІ',evaluationTitle:'Чи допомагає поєднання?',heldOut:'ПЕРЕВІРКА НА ТЕСТОВИХ ДАНИХ',evaluationHelp:'Порівняйте три способи ранжування на тих самих відкладених взаємодіях і неоцінених у train книгах. Користь жанрового сигналу потрібно виміряти, а не припустити.',underTheSurface:'ЩО ПІД ПОВЕРХНЕЮ',theoryTitle:'Три ідеї пошуку рекомендацій.',theoryIntro:'Практична модель тут поєднує колаборативну фільтрацію за читачами та K-means лише за жанрами. SVD і графи нижче — відповіді на теоретичні запитання, альтернативні підходи, а не приховані кроки цієї реалізації.',practicalRecipe:'ПРАКТИЧНИЙ МЕТОД · ВАРІАНТ 09',recipe1:'Наявні оцінки',recipe2:'Схожість читачів',recipe3:'Жанрові кластери',recipe4:'Гібридне ранжування',recipeHelp:'Прогнози — оцінки моделі. Книга без оцінки означає невідоме вподобання, а не негативний приклад.',footerMethod:'Колаборативна фільтрація · Жанровий K-means · Модуль 01 / Варіант 09'
  };
  const messages = {
    config:['Loading experiment settings…','Завантаження налаштувань…'],running:['Building the genre map, ranking books, and evaluating held-out ratings…','Кластеризація жанрів, ранжування книг та оцінювання на тестових даних…'],complete:['Your atlas is ready. Recommendations and evaluation use the settings shown.','Атлас готовий. Рекомендації та оцінювання відповідають указаним налаштуванням.'],error:['Could not complete the experiment: ','Не вдалося завершити експеримент: '],stale:['Settings changed. Run the experiment to update every result.','Налаштування змінено. Запустіть експеримент для оновлення результатів.'],edited:['Ratings changed. Run the experiment to use your edited collection.','Оцінки змінено. Запустіть експеримент для оновлення результатів.'],readers:['readers','читачів'],books:['books','книг'],ratings:['ratings','оцінок'],genres:['genres','жанрів'],observed:['observed ratings','наявних оцінок'],candidates:['unrated candidates','неоцінених кандидатів'],readerMean:['Reader mean','Середнє читача'],cluster:['Cluster','Кластер'],cfPrediction:['CF prediction','Прогноз CF'],hybridScore:['Hybrid score','Гібридний бал'],whyBook:['Why this book?','Чому ця книга?'],neighborCount:['contributing neighbours','сусідів із внеском'],genrePreference:['genre-cluster preference','вподобання кластера'],normalizedCf:['normalized CF','нормалізований CF'],fallback:['No selected neighbour rated this book. CF falls back to its observed item mean (or the global mean if unrated).','Жоден обраний сусід не оцінив цю книгу. CF використовує середню оцінку книги (або глобальне середнє, якщо оцінок немає).'],shared:['shared ratings','спільних оцінок'],similarity:['similarity','схожість'],noNeighbors:['No positive-similarity neighbours qualify. Predictions use item-mean fallbacks.','Сусідів із додатною схожістю немає. Прогнози використовують середні оцінки книг.'],noHistory:['This reader has no observed ratings.','Цей читач ще не має оцінок.'],moreHistory:['more rated books in Data','інших оцінених книг у розділі «Дані»'],noRecs:['This reader has rated every book. Add books in a custom collection to create new candidates.','Цей читач оцінив усі книги. Додайте книги у власній колекції, щоб отримати нових кандидатів.'],runView:['Run the experiment to calculate this view.','Запустіть експеримент, щоб обчислити цей розділ.'],readersPage:['Readers','Читачі'],booksPage:['Books','Книги'],ratingLabel:['Rating','Оцінка'],invalidRating:['Use a rating from 1 to 5, or leave the cell empty.','Введіть оцінку від 1 до 5 або залиште клітинку порожньою.'],customSource:['User-supplied collection','Колекція користувача'],editedSource:['Edited teaching data · generator seed 2026','Змінені навчальні дані · зерно генератора 2026'],imported:['Collection loaded. Run the experiment to calculate recommendations.','Колекцію завантажено. Запустіть експеримент для обчислення рекомендацій.'],invalidImport:['Could not import JSON: ','Не вдалося імпортувати JSON: '],centroid:['Centroid · share of books carrying each genre','Центроїд · частка книг із кожним жанром'],showBooks:['Explore books in this cluster','Книги цього кластера'],clusterFeatures:['Genre features','Жанрові ознаки'],clusterOnly:['Genre vectors determine membership. Cluster IDs are labels, not ranks.','Належність визначають вектори жанрів. Номери кластерів — мітки, а не ранги.'],eligibleUsers:['Eligible readers','Читачів для оцінювання'],testPositives:['Relevant held-out ratings','Релевантних тестових оцінок'],testRatings:['Held-out ratings','Тестових оцінок'],ranker:['Ranker','Модель ранжування'],hits:['Hits','Влучання'],cfModel:['User-based CF','Колаборативна фільтрація'],cfModelHelp:['Mean-centered positive neighbours','Центровані оцінки, додатні сусіди'],hybridModel:['CF + genre clusters','CF + жанрові кластери'],hybridModelHelp:['The selected α blend','Поєднання з обраною вагою α'],popularityModel:['Popularity baseline','Базова популярність'],popularityHelp:['Training item mean','Середня оцінка книги у train'],noEligible:['No readers have relevant held-out books in this split. Ranking metrics are undefined; try a different split or collection.','У цьому поділі немає читачів із релевантними тестовими книгами. Метрики не визначено; змініть поділ або колекцію.'],blendUp:['The blend improves precision on this split.','Поєднання покращує точність на цьому поділі.'],blendDown:['The blend lowers precision on this split.','Поєднання знижує точність на цьому поділі.'],blendEqual:['The blend ties CF precision on this split.','Поєднання має ту саму точність, що й CF на цьому поділі.'],precisionDelta:['Hybrid − CF precision','Точність гібридної моделі − CF'],recallDelta:['recall','повнота'],pp:['percentage points','відсоткових пунктів'],splitTitle:['One split. Three rankers.','Один поділ. Три моделі.'],metricsTitle:['How to read the metrics','Як читати метрики'],limitsTitle:['What this test cannot tell us','Обмеження цієї перевірки'],learningTitle:['A separate final model','Окрема підсумкова модель'],customProvenanceTitle:['Your imported collection.','Ваша імпортована колекція.'],customProvenanceText:['These records were supplied in this browser session. Their provenance is defined by the imported file; results do not validate its source. Reset data restores the synthetic teaching collection.','Ці записи надано в поточному сеансі браузера. Їхнє походження визначає імпортований файл; результати не підтверджують його джерело. Відновлення даних поверне синтетичну навчальну колекцію.'],userMeanWord:['user mean','середнє читача'],of:['of','із'],prevReaders:['Previous readers','Попередні читачі'],nextReaders:['Next readers','Наступні читачі'],prevBooks:['Previous books','Попередні книги'],nextBooks:['Next books','Наступні книги'],topContributor:['Each CF prediction uses the selected neighbours who rated that book, weighted by their similarity.','Кожен прогноз CF використовує обраних сусідів, які оцінили цю книгу, зі зважуванням за схожістю.'],emptyData:['No data is available.','Дані відсутні.']
  };
  let savedLanguage = 'en';
  try { savedLanguage = localStorage.getItem('genre-atlas-language') || 'en'; } catch (_) {}
  const queryLanguage = new URLSearchParams(location.search).get('lang');
  const state = {lang:queryLanguage === 'uk' ? 'uk' : queryLanguage === 'en' ? 'en' : savedLanguage === 'uk' ? 'uk' : 'en',config:null,data:null,original:null,result:null,dirty:false,source:'synthetic',busy:false,userPage:0,bookPage:0,statusKey:'loadingData',statusError:false,statusExtra:''};
  const t = key => messages[key] ? messages[key][state.lang === 'uk' ? 1 : 0] : state.lang === 'uk' ? ukrainian[key] || originalText[key] || key : originalText[key] || key;
  const fmt = (value,digits=3) => value == null || !Number.isFinite(Number(value)) ? '—' : Number(value).toLocaleString(state.lang === 'uk' ? 'uk-UA' : 'en-GB',{maximumFractionDigits:digits});
  const pct = value => value == null || !Number.isFinite(Number(value)) ? '—' : `${fmt(Number(value)*100,1)}%`;
  const signed = value => `${value>0?'+':value<0?'−':''}${fmt(Math.abs(value),2)}`;
  const genreEnglish = {'Фантастика':'Science fiction','Фентезі':'Fantasy','Детектив':'Mystery','Історичний роман':'Historical fiction','Науково-популярна':'Popular science','Психологія':'Psychology'};
  const genreName = value => state.lang === 'en' ? genreEnglish[value] || value : value;
  const readerName = user => { const value=user?.name || user?.label || user?.id || ''; return state.lang === 'en' ? String(value).replace(/^Читач\s+/,'Reader ') : value; };
  const authorName = value => state.lang === 'en' ? String(value || '').replace(/^Умовний автор\s+/,'Fictional author ') : value || '';
  const empty = message => `<div class="empty">${esc(message)}</div>`;
  const colors = [['#e1ebed','#315f74'],['#efe5d8','#a57d51'],['#e5e9db','#728258'],['#e7e4ed','#7d7491'],['#e9e4df','#8b7368'],['#dfe9e3','#597b6a']];
  const colorStyle = value => {const pair=colors[Math.abs(Number(value)||0)%colors.length];return `--cover-bg:${pair[0]};--cover-ink:${pair[1]}`;};
  const pageUsers=7,pageBooks=8;

  function setStatus(key,error=false,extra='') {
    state.statusKey=key;state.statusError=error;state.statusExtra=extra;
    $('status-text').textContent=t(key)+extra;
    $('status').classList.toggle('error',error);
  }
  function setBusy(value) {
    state.busy=value;
    document.body.classList.toggle('busy',value);
    document.querySelectorAll('#experiment-form input,#experiment-form select,#experiment-form button,#import-data,#import-file,#reset-data').forEach(el=>{el.disabled=value;});
    $('run').setAttribute('aria-busy',String(value));
  }
  async function api(path,body) {
    const controller=new AbortController();
    const timeout=setTimeout(()=>controller.abort(),60000);
    try {
      const response=await fetch(`api/${path}`,{...(body ? {method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)} : {}),signal:controller.signal});
      let data;
      try {data=await response.json();} catch (_) {throw new Error(`HTTP ${response.status}: invalid JSON response`);}
      if(!response.ok)throw new Error(data.message || data.error || `HTTP ${response.status}`);
      return data;
    } finally {clearTimeout(timeout);}
  }
  function setLanguage(lang) {
    state.lang=lang==='uk'?'uk':'en';
    document.documentElement.lang=state.lang;
    document.title=state.lang==='uk'?'Genre Atlas · Рекомендації електронних книг':'Genre Atlas · Ebook recommendations';
    try {localStorage.setItem('genre-atlas-language',state.lang);} catch (_) {}
    const url=new URL(location.href);url.searchParams.set('lang',state.lang);history.replaceState(null,'',url);
    document.querySelectorAll('[data-t]').forEach(el=>{el.textContent=t(el.dataset.t);});
    for(const id of ['en','uk']) { $('lang-'+id).classList.toggle('active',id===state.lang);$('lang-'+id).setAttribute('aria-pressed',String(id===state.lang)); }
    $('author').textContent=state.lang==='uk'?'Микола Космачевський':'Mykola Kosmachevskyi';
    $('footer-author').textContent=state.lang==='uk'?'Виконав Микола Космачевський':'Created by Mykola Kosmachevskyi';
    for(const [id,key] of [['prev-users','prevReaders'],['next-users','nextReaders'],['prev-books','prevBooks'],['next-books','nextBooks']])$(id).setAttribute('aria-label',t(key));
    $('alpha-output').textContent=pct($('alpha').value);
    updateUserOptions();renderAll();renderTheory();setStatus(state.statusKey,state.statusError,state.statusExtra);
  }
  function normalizeData(raw) {
    if(!raw || !Array.isArray(raw.users) || !Array.isArray(raw.books) || !Array.isArray(raw.ratings))throw new Error('Expected users, books and ratings arrays.');
    return {users:raw.users.map(user=>({id:String(user.id),name:String(user.name || user.id)})),books:raw.books.map(book=>({id:String(book.id),title:String(book.title || book.id),author:String(book.author || ''),genres:list(book.genres).map(String)})),ratings:raw.ratings.map(rating=>({userId:String(rating.userId),bookId:String(rating.bookId),rating:Number(rating.rating)}))};
  }
  function updateUserOptions() {
    if(!state.data)return;
    const chosen=$('user-id').value || state.config?.defaults?.userId;
    $('user-id').innerHTML=state.data.users.map(user=>`<option value="${esc(user.id)}">${esc(readerName(user))} · ${esc(user.id)}</option>`).join('');
    if(state.data.users.some(user=>user.id===chosen))$('user-id').value=chosen;
  }
  function renderAll() {
    renderDataHeader();renderData();renderRecommendations();renderClusters();renderEvaluation();notifyHeight();
  }
  function renderDataHeader() {
    if(!state.data)return;
    const data=state.data;
    $('dataset-stats').textContent=`${fmt(data.users.length,0)} ${t('readers')} · ${fmt(data.books.length,0)} ${t('books')} · ${fmt(data.ratings.length,0)} ${t('ratings')}`;
    document.querySelector('.source-pill [data-t="synthetic"]').textContent=state.source==='custom'?t('customSource'):state.dirty?t('editedSource'):t('synthetic');
    $('edited-label').hidden=!state.dirty;
    if(state.source==='custom') {
      document.querySelector('[data-t="provenanceTitle"]').textContent=t('customProvenanceTitle');
      document.querySelector('[data-t="provenanceText"]').textContent=t('customProvenanceText');
    } else {
      document.querySelector('[data-t="provenanceTitle"]').textContent=t('provenanceTitle');
      document.querySelector('[data-t="provenanceText"]').textContent=t('provenanceText');
    }
  }
  function renderRecommendations() {
    const result=state.result,data=state.data;
    $('export-results').disabled=!result;
    if(!data)return;
    const user=data.users.find(row=>row.id===$('user-id').value);
    const ratings=data.ratings.filter(row=>row.userId===user?.id);
    const mean=ratings.length?ratings.reduce((sum,row)=>sum+row.rating,0)/ratings.length:null;
    $('reader-summary').innerHTML=`<div class="reader-summary"><span class="reader-avatar" aria-hidden="true">${esc(readerName(user).split(/\s/).map(part=>part[0]).slice(0,2).join(''))}</span><div><strong>${esc(readerName(user))}</strong><p>${fmt(ratings.length,0)} ${t('observed')} · ${fmt(data.books.length-ratings.length,0)} ${t('candidates')}</p></div><span class="reader-stats">${t('readerMean')}<br><b>${fmt(mean,2)}</b> / 5</span></div>`;
    if(!result) {
      $('recommendation-list').innerHTML=empty(t('runView'));
      $('neighbor-list').innerHTML=empty(t('runView'));
    } else {
      const alpha=Number(result.parameters?.alpha ?? $('alpha').value);
      $('recommendation-list').innerHTML=list(result.recommendations).length?result.recommendations.map((book,index)=>{
        const cluster=Number(book.clusterId),clamped=number=>Math.max(0,Math.min(1,Number(number)||0));
        const detail=Number(book.neighborCount)>0?`${fmt(book.neighborCount,0)} ${t('neighborCount')}. ${t('topContributor')}`:t('fallback');
        return `<article class="book-card" style="${colorStyle(cluster)}"><div class="book-cover" aria-hidden="true"><span class="cover-label">${esc(list(book.genres).map(genreName).join(' / '))}</span><span class="cover-circle"></span><span class="cover-lines"></span><span class="book-rank">${String(index+1).padStart(2,'0')}</span></div><div class="book-content"><span class="cluster-label"><i></i>${t('cluster')} ${fmt(cluster+1,0)}</span><h3 class="book-title">${esc(book.title)}</h3><p class="book-author">${esc(authorName(book.author))}</p><div class="genre-tags">${list(book.genres).map(genre=>`<span class="genre-tag">${esc(genreName(genre))}</span>`).join('')}</div><div class="book-scores"><div class="score-block cf"><span>${t('cfPrediction')}</span><strong>${fmt(book.cfPrediction,2)}<small> / 5</small></strong><div class="score-bar"><i style="width:${clamped((Number(book.cfPrediction)-1)/4)*100}%"></i></div></div><div class="score-block hybrid"><span>${t('hybridScore')}</span><strong>${fmt(book.hybridScore,3)}<small> / 1</small></strong><div class="score-bar"><i style="width:${clamped(book.hybridScore)*100}%"></i></div></div></div></div><details class="book-reason"><summary>${t('whyBook')}</summary><p>${esc(detail)}<br>${fmt(alpha,2)} × ${fmt(book.cfNormalized,3)} ${t('normalizedCf')} + ${fmt(1-alpha,2)} × ${fmt(book.clusterPreference,3)} ${t('genrePreference')} = <strong>${fmt(book.hybridScore,3)}</strong>.</p></details></article>`;
      }).join(''):empty(t('noRecs'));
      $('neighbor-list').innerHTML=list(result.neighbors).length?result.neighbors.map(neighbor=>`<div class="neighbor-row"><span class="neighbor-avatar" aria-hidden="true">${esc(String(neighbor.userId).replace(/^u/,'').replace(/^0+/,''))}</span><div><strong>${esc(readerName(neighbor))}</strong><small>${fmt(neighbor.coRatedCount,0)} ${t('shared')}</small></div><div class="neighbor-value">${fmt(neighbor.similarity,3)}<small>${t('similarity')}</small></div></div>`).join(''):empty(t('noNeighbors'));
    }
    const bookMap=new Map(data.books.map(book=>[book.id,book]));
    const history=ratings.slice().sort((a,b)=>b.rating-a.rating || a.bookId.localeCompare(b.bookId));
    $('history-list').innerHTML=history.length?history.slice(0,6).map(rating=>{const book=bookMap.get(rating.bookId);return `<div class="history-row"><span class="mini-spine" aria-hidden="true"></span><div><strong>${esc(book?.title || rating.bookId)}</strong><small>${esc(list(book?.genres).map(genreName).join(' · '))}</small></div><span class="history-rating">${fmt(rating.rating,1)} <span aria-hidden="true">★</span></span></div>`;}).join('')+(history.length>6?`<p class="history-more">+ ${fmt(history.length-6,0)} ${t('moreHistory')}</p>`:''):empty(t('noHistory'));
  }
  function renderData() {
    if(!state.data)return;
    const data=state.data;
    state.userPage=Math.max(0,Math.min(state.userPage,Math.ceil(data.users.length/pageUsers)-1));
    state.bookPage=Math.max(0,Math.min(state.bookPage,Math.ceil(data.books.length/pageBooks)-1));
    const users=data.users.slice(state.userPage*pageUsers,(state.userPage+1)*pageUsers),books=data.books.slice(state.bookPage*pageBooks,(state.bookPage+1)*pageBooks);
    const ratings=new Map(data.ratings.map(row=>[row.userId+'\0'+row.bookId,row.rating]));
    $('matrix-caption').textContent=`${fmt(data.users.length,0)} × ${fmt(data.books.length,0)} · ${fmt(data.ratings.length,0)} ${t('observed')}`;
    $('ratings-table').innerHTML=`<table class="rating-table"><thead><tr><th scope="col">${t('reader')} / ${t('books')}</th>${books.map(book=>`<th scope="col" title="${esc(book.title)}">${esc(book.title)}<span>${esc(book.id)}</span></th>`).join('')}</tr></thead><tbody>${users.map(user=>`<tr><th scope="row">${esc(readerName(user))}<span>${esc(user.id)}</span></th>${books.map(book=>`<td><input type="number" inputmode="decimal" min="1" max="5" step="0.1" placeholder="·" value="${ratings.get(user.id+'\0'+book.id) ?? ''}" data-user="${esc(user.id)}" data-book="${esc(book.id)}" aria-label="${esc(t('ratingLabel')+': '+readerName(user)+' / '+book.title)}"></td>`).join('')}</tr>`).join('')}</tbody></table>`;
    $('user-page').textContent=`${t('readersPage')} ${state.userPage*pageUsers+1}–${Math.min(data.users.length,(state.userPage+1)*pageUsers)} ${t('of')} ${data.users.length}`;
    $('book-page').textContent=`${t('booksPage')} ${state.bookPage*pageBooks+1}–${Math.min(data.books.length,(state.bookPage+1)*pageBooks)} ${t('of')} ${data.books.length}`;
    $('prev-users').disabled=state.userPage===0;$('next-users').disabled=(state.userPage+1)*pageUsers>=data.users.length;
    $('prev-books').disabled=state.bookPage===0;$('next-books').disabled=(state.bookPage+1)*pageBooks>=data.books.length;
  }
  function renderClusters() {
    const result=state.result;
    if(!result){$('cluster-overview').innerHTML='';$('cluster-list').innerHTML=empty(t('runView'));return;}
    const clusters=list(result.clusters),genres=list(result.summary?.dataset?.genres);
    $('cluster-overview').innerHTML=`<div class="cluster-overview"><span><strong>${fmt(clusters.length,0)}</strong> ${t('clusters').toLowerCase()}</span><span><strong>${fmt(genres.length,0)}</strong> ${t('clusterFeatures').toLowerCase()}</span><span class="overview-note">${t('clusterOnly')}</span></div>`;
    const preferences=new Map(list(result.userClusterPreferences).map(row=>[row.clusterId,row]));
    $('cluster-list').innerHTML=clusters.map(cluster=>{
      const preference=preferences.get(cluster.clusterId);
      const features=Object.entries(cluster.centroid || {}).sort((a,b)=>b[1]-a[1] || a[0].localeCompare(b[0]));
      return `<article class="cluster-card" style="${colorStyle(cluster.clusterId)}"><div class="cluster-card-top"><span class="cluster-number">${String(Number(cluster.clusterId)+1).padStart(2,'0')}</span><div><h3>${esc(list(cluster.genres).map(genreName).join(' / ') || `${t('cluster')} ${Number(cluster.clusterId)+1}`)}</h3><p>${fmt(cluster.bookCount,0)} ${t('books')} · ${t('genrePreference')} ${fmt(preference?.preference,3)}</p></div></div><p class="centroid-label">${t('centroid')}</p>${features.map(([genre,weight])=>`<div class="centroid-row"><span>${esc(genreName(genre))}</span><div class="centroid-track"><i style="width:${Math.max(0,Math.min(1,Number(weight)))*100}%"></i></div><span>${pct(weight)}</span></div>`).join('')}<details class="cluster-books"><summary>${t('showBooks')} (${fmt(cluster.bookCount,0)})</summary><ul>${list(cluster.books).map(book=>`<li>${esc(book.title)}<small>${esc(list(book.genres).map(genreName).join(' · '))}</small></li>`).join('')}</ul></details></article>`;
    }).join('');
  }
  function renderEvaluation() {
    const result=state.result;
    if(!result){$('evaluation-summary').innerHTML='';$('evaluation-table').innerHTML=empty(t('runView'));$('evaluation-delta').innerHTML='';$('evaluation-protocol').innerHTML='';return;}
    const metrics=result.metrics || {},split=result.split || {},models=metrics.models || {};
    $('evaluation-summary').innerHTML=`<div class="evaluation-metrics"><div class="metric-card"><strong>${fmt(metrics.eligibleUsers,0)}</strong><span>${t('eligibleUsers')}</span></div><div class="metric-card"><strong>${fmt(metrics.testPositives,0)}</strong><span>${t('testPositives')}</span></div><div class="metric-card"><strong>${fmt(split.testRatingCount,0)}</strong><span>${t('testRatings')}</span></div></div>`;
    const rows=[['cf','cfModel','cfModelHelp'],['hybrid','hybridModel','hybridModelHelp'],['popularity','popularityModel','popularityHelp']];
    $('evaluation-table').innerHTML=`<table class="evaluation-table"><thead><tr><th scope="col">${t('ranker')}</th><th scope="col">Precision@${fmt(metrics.k,0)}</th><th scope="col">Recall@${fmt(metrics.k,0)}</th><th scope="col">${t('hits')}</th></tr></thead><tbody>${rows.map(([id,name,help])=>{const model=models[id] || {};return `<tr class="${id}-row"><td><span class="model-indicator"></span>${t(name)}<small>${t(help)}</small></td><td>${pct(model.precision)}</td><td>${pct(model.recall)}</td><td>${fmt(model.hits,0)}</td></tr>`;}).join('')}</tbody></table>`;
    if(Number(metrics.eligibleUsers)>0&&models.hybrid&&models.cf&&models.hybrid.precision!=null&&models.cf.precision!=null) {
      const delta=(models.hybrid.precision-models.cf.precision)*100,recall=(models.hybrid.recall-models.cf.recall)*100;
      const key=delta>1e-9?'blendUp':delta< -1e-9?'blendDown':'blendEqual';
      $('evaluation-delta').innerHTML=`<div class="evaluation-delta ${delta>1e-9?'':'neutral'}"><span class="delta-symbol" aria-hidden="true">${delta>1e-9?'↗':delta< -1e-9?'↘':'→'}</span><div><strong>${t(key)}</strong><p>${t('precisionDelta')}: <b>${signed(delta)} ${t('pp')}</b>; ${t('recallDelta')}: <b>${signed(recall)} ${t('pp')}</b>. ${state.lang==='uk'?'Це результат саме цього набору даних і поділу; він не гарантує покращення для інших читачів.':'This result describes this dataset and split; it does not guarantee a gain for other readers.'}</p></div></div>`;
    } else {$('evaluation-delta').innerHTML=`<div class="evaluation-delta neutral"><p>${t('noEligible')}</p></div>`;}
    const isUk=state.lang==='uk',threshold=fmt(metrics.relevanceThreshold,0),k=fmt(metrics.k,0);
    const splitText=isUk?`Зерно ${fmt(split.seed,0)}, частка тестових ${pct(split.testFraction)}. ${fmt(split.trainRatingCount,0)} тренувальних і ${fmt(split.testRatingCount,0)} тестових оцінок. Релевантність: оцінка ≥ ${threshold}. Оцінювання усереднюють за читачами, які мають хоча б одну релевантну тестову книгу. Під час навчання тестові оцінки вилучені.`:`Seed ${fmt(split.seed,0)}, test fraction ${pct(split.testFraction)}. ${fmt(split.trainRatingCount,0)} training and ${fmt(split.testRatingCount,0)} held-out ratings. Relevant means rating ≥ ${threshold}. Metrics are macro-averaged over readers with at least one relevant held-out book. Test ratings are excluded from training.`;
    const metricText=isUk?`Precision@${k} — частка релевантних тестових книг у повернутому списку (знаменник — фактично повернута кількість, не більше ${k}). Recall@${k} — частка знайдених релевантних тестових книг серед усіх релевантних тестових книг читача. Влучання — сума знайдених релевантних книг.`:`Precision@${k} is the share of returned books that are relevant held-out books (the denominator is the actual returned list length, up to ${k}). Recall@${k} is the share of a reader’s relevant held-out books recovered. Hits is the total number of recovered relevant books.`;
    const finalText=isUk?'Підсумкові рекомендації та сусіди перебудовуються за всіма наданими оцінками. Метрики належать окремим моделям train-only. K-means використовує лише метадані жанрів; уподобання кластерів і статистики CF у тесті обчислюються лише з train.':'The displayed recommendations and neighbours are refit on all supplied ratings. Metrics come from separate training-only models. K-means uses genre metadata only; cluster preferences and CF statistics in evaluation use training ratings only.';
    const limitation=typeof metrics.limitation==='object'?metrics.limitation[state.lang]:metrics.limitation;
    $('evaluation-protocol').innerHTML=`<section class="protocol-block"><h3>${t('splitTitle')}</h3><p>${esc(splitText)}</p></section><section class="protocol-block"><h3>${t('metricsTitle')}</h3><p>${esc(metricText)}</p></section><section class="protocol-block"><h3>${t('learningTitle')}</h3><p>${esc(finalText)}</p></section><section class="protocol-block"><h3>${t('limitsTitle')}</h3><p>${esc(limitation || '')}</p></section>`;
  }

  function renderTheory() {
    const isUk=state.lang==='uk';
    const answers=isUk?[
      {number:'09',question:'У чому суть алгоритму SVD (Singular Value Decomposition) для рекомендаційних систем?',paragraphs:['SVD подає матрицю A у вигляді A = UΣVᵀ. У рекомендаціях рядки можуть відповідати читачам, а стовпці — книгам. Сингулярні вектори задають латентні напрями, а сингулярні значення — їхню вагу. Залишивши k найбільших значень, отримують низькорангову апроксимацію та прогнозують невідомі вподобання через спільні латентні ознаки. Компоненти не обов’язково відповідають зрозумілим жанрам.','Класичний чисельний SVD працює зі скінченною повністю заданою матрицею. Для розріджених оцінок спочатку обирають політику заповнення та, за потреби, центрування. Метод апроксимує також заповнені клітинки: нуль замість пропуску може змінити результат. Звичайний SVD сам по собі не ігнорує пропуски.','Матрична факторизація, яку часто називають Funk SVD, навчає фактори за функцією втрат лише на відомих оцінках Ω, зазвичай із регуляризацією та зміщеннями читача й книги. Це інша процедура оптимізації. Після навчання ранжують книги без наявної оцінки, а якість перевіряють на відкладених взаємодіях. Практична модель цієї роботи SVD не використовує.'],formula:'A ≈ U<sub>k</sub>Σ<sub>k</sub>V<sub>k</sub><sup>T</sup><small>Факторизація за відомими оцінками: min ∑<sub>(u,i)∈Ω</sub> (r<sub>ui</sub> − μ − b<sub>u</sub> − b<sub>i</sub> − p<sub>u</sub><sup>T</sup>q<sub>i</sub>)² + λ(‖P‖² + ‖Q‖² + ‖b‖²).</small>',links:[['NumPy · SVD','https://numpy.org/doc/stable/reference/generated/numpy.linalg.svd.html'],['Koren et al. · Matrix factorization','https://datajobs.com/data-science-repo/Recommender-Systems-%5BNetflix%5D.pdf']]},
      {number:'19',question:'Як можна використовувати графи в рекомендаційних системах?',paragraphs:['Побудуйте двочастковий граф: один тип вершин — читачі, інший — книги. Ребро означає спостережену взаємодію; вагу можна визначити з оцінки або сили позитивного відгуку. Для матриці взаємодій R блокова матриця суміжності має вигляд B = [0 R; Rᵀ 0]. Пропуск означає відсутнє ребро, а не автоматичну негативну реакцію. Додаткові вузли жанрів або авторів утворюють гетерогенний граф.','Рекомендації можна отримати через спільних сусідів, випадкові блукання, Personalized PageRank, графові вкладення або графові нейронні мережі. Для Personalized PageRank нормалізуйте невід’ємні ваги ребер у матрицю переходів P з одиничними сумами рядків. Вектор eᵤ зосереджує перезапуск на поточному читачеві; d ∈ (0,1) — імовірність продовження блукання, а 1 − d — імовірність перезапуску. Типове d = 0,85 — параметр, а не обов’язкова константа.','Після збіжності ранжують компоненти p, що відповідають книгам, і вилучають уже оцінені книги. Для вершин без вихідних ребер потрібна визначена політика, наприклад перехід за вектором перезапуску. Масштабування оцінок, популярність вузлів і витік тестових ребер впливають на якість; тестові взаємодії слід вилучити до побудови навчального графа. Ця практична реалізація не запускає графове ранжування.'],formula:'p = (1 − d)e<sub>u</sub> + dP<sup>T</sup>p<small>p — стовпчиковий вектор імовірностей; P — матриця переходів із нормованими рядками.</small>',links:[['NetworkX · PageRank','https://networkx.org/documentation/stable/reference/algorithms/generated/networkx.algorithms.link_analysis.pagerank_alg.pagerank.html']]},
      {number:'29',question:'Опишіть процедуру розрахунку cosine similarity для рекомендаційної системи.',paragraphs:['Спочатку визначте, що порівнюєте: вектори читачів за книгами або вектори книг за читачами. Узгодьте порядок ознак і політику пропусків. Для звичайних оцінок можна обчислювати схожість на спільно оцінених позиціях; інший явний вибір — центровані вектори з нульовими залишками для пропусків. Ці підходи мають різні знаменники й не завжди дають однаковий результат.','Обчисліть скалярний добуток x·y та евклідові норми ‖x‖₂ і ‖y‖₂. Поділіть добуток на добуток норм. Для ненульових векторів результат лежить у [−1, 1]; для невід’ємних ознак — у [0, 1]. Якщо хоча б одна норма нульова, математично схожість не визначено: потрібна явна домовленість. Тут така схожість дорівнює 0, і ця пара не є сусідами.','У цій роботі від відомих оцінок віднімають середнє читача, а пропущені залишки заповнюють нулями. Норми використовують повні вектори залишків, скалярний добуток має внески лише зі спільних позицій. Схожість зануляють, якщо спільно оцінено менше двох книг; самого читача вилучають. Беруть до k сусідів із додатною схожістю. Для книги обчислюють середнє читача плюс зважені відхилення сусідів, які її оцінили, та обмежують прогноз шкалою 1–5. Без таких сусідів використовують середнє книги, а за його відсутності — глобальне середнє.'],formula:'cos(x,y) = (x·y) / (‖x‖<sub>2</sub>‖y‖<sub>2</sub>)<small>Наприклад: x = (1, 2), y = (2, 1) → cos = 4 / 5 = 0,8. Для оцінювання середні та схожості обчислюють лише з train.</small>',links:[['scikit-learn · Cosine similarity','https://scikit-learn.org/stable/modules/generated/sklearn.metrics.pairwise.cosine_similarity.html']]}
    ]:[
      {number:'09',question:'What is the essence of SVD (Singular Value Decomposition) for recommender systems?',paragraphs:['SVD expresses a matrix as A = UΣVᵀ. In a recommender, rows can represent readers and columns can represent books. Singular vectors define latent directions and singular values give their weights. Keeping the k largest values produces a low-rank approximation, from which unknown preferences can be estimated through shared latent features. These components need not correspond to recognizable genres.','Classical numerical SVD requires a finite, fully specified matrix. Sparse ratings therefore need an explicit filling policy and, optionally, centering first. The decomposition also approximates those filled entries: replacing a missing rating with zero can change the answer. Ordinary SVD does not ignore missing entries by itself.','Observed-only matrix factorization, often called Funk SVD, instead learns factors by minimizing a loss over known ratings Ω, usually with regularization and reader/item biases. That is a different optimization procedure. After fitting, rank unobserved books and evaluate on held-out interactions. This practical application does not use SVD.'],formula:'A ≈ U<sub>k</sub>Σ<sub>k</sub>V<sub>k</sub><sup>T</sup><small>Observed-only factorization: min ∑<sub>(u,i)∈Ω</sub> (r<sub>ui</sub> − μ − b<sub>u</sub> − b<sub>i</sub> − p<sub>u</sub><sup>T</sup>q<sub>i</sub>)² + λ(‖P‖² + ‖Q‖² + ‖b‖²).</small>',links:[['NumPy · SVD','https://numpy.org/doc/stable/reference/generated/numpy.linalg.svd.html'],['Koren et al. · Matrix factorization','https://datajobs.com/data-science-repo/Recommender-Systems-%5BNetflix%5D.pdf']]},
      {number:'19',question:'How can graphs be used in recommender systems?',paragraphs:['Build a bipartite graph with readers as one node type and books as the other. An edge represents an observed interaction; its weight can encode a rating or positive feedback strength. For an interaction matrix R, the block adjacency matrix is B = [0 R; Rᵀ 0]. A missing interaction means no observed edge, not an automatic dislike. Adding genres or authors creates a heterogeneous graph.','Recommendations can use common neighbours, random walks, Personalized PageRank, graph embeddings, or graph neural networks. For Personalized PageRank, normalize nonnegative edge weights into a row-stochastic transition matrix P. A restart vector eᵤ concentrates probability on the target reader. The damping d ∈ (0,1) is the probability of continuing the walk; 1 − d is the restart probability. A common d = 0.85 is a choice, not a required constant.','After convergence, rank the book components of p and remove already observed books. Dangling nodes need a defined policy, such as redistributing through the restart vector. Rating transforms, node popularity, and leaked test edges affect results; remove held-out interactions before building the training graph. The practical implementation here does not run a graph ranker.'],formula:'p = (1 − d)e<sub>u</sub> + dP<sup>T</sup>p<small>p is a column probability vector; P has rows that each sum to one.</small>',links:[['NetworkX · PageRank','https://networkx.org/documentation/stable/reference/algorithms/generated/networkx.algorithms.link_analysis.pagerank_alg.pagerank.html']]},
      {number:'29',question:'Describe the procedure for calculating cosine similarity in a recommender system.',paragraphs:['First decide what the vectors represent: readers over books, or books over readers. Align their features and define how missing ratings are treated. One option uses only co-rated coordinates; another explicitly uses mean-centered vectors with zero residuals for missing values. These choices use different denominators and need not produce the same similarity.','Compute the dot product x·y and the Euclidean norms ‖x‖₂ and ‖y‖₂. Divide the dot product by the product of the norms. For nonzero vectors the result is in [−1, 1], or [0, 1] for nonnegative features. If either norm is zero, mathematical cosine similarity is undefined and an explicit convention is needed. Here it is set to 0, so the pair is not selected as neighbours.','This implementation subtracts each reader’s mean from observed ratings and fills missing residuals with zero. Norms use the full residual vectors, while only co-rated positions contribute to the dot product. Similarity is set to zero below two shared ratings, and self-similarity is excluded. Up to k positive-similarity neighbours are selected. For each book, CF adds their similarity-weighted rating deviations to the reader mean and clips to 1–5. If none of those neighbours rated it, CF uses the item mean, falling back to the global mean when necessary.'],formula:'cos(x,y) = (x·y) / (‖x‖<sub>2</sub>‖y‖<sub>2</sub>)<small>Example: x = (1, 2), y = (2, 1) → cos = 4 / 5 = 0.8. Evaluation computes all means and similarities from training ratings only.</small>',links:[['scikit-learn · Cosine similarity','https://scikit-learn.org/stable/modules/generated/sklearn.metrics.pairwise.cosine_similarity.html']]}
    ];
    $('theory-answers').innerHTML=answers.map(answer=>`<article class="theory-answer"><span class="question-number">${answer.number}</span><div><h3>${esc(answer.question)}</h3><p>${esc(answer.paragraphs[0])}</p><div class="formula">${answer.formula}</div>${answer.paragraphs.slice(1).map(paragraph=>`<p>${esc(paragraph)}</p>`).join('')}<div class="theory-links">${answer.links.map(([label,url])=>`<a href="${esc(url)}" target="_blank" rel="noopener noreferrer">${esc(label)} ↗</a>`).join('')}</div></div></article>`).join('');
  }

  function parameters() {
    return {userId:$('user-id').value,kNeighbors:Number($('neighbors').value),nClusters:Number($('n-clusters').value),alpha:Number($('alpha').value),topN:Number($('top-n').value),seed:Number($('seed').value),testFraction:Number($('test-fraction').value),...(state.dirty || state.source==='custom'?{customData:state.data}:{})};
  }
  async function analyze() {
    if(state.busy || !state.data)return;
    if(document.querySelector('#ratings-table input.invalid')){setStatus('invalidRating',true);return;}
    if(!$('experiment-form').reportValidity())return;
    const request=parameters();setBusy(true);setStatus('running');
    try {state.result=await api('analyze',request);renderAll();setStatus('complete');}
    catch(error){state.result=null;renderRecommendations();renderClusters();renderEvaluation();setStatus('error',true,error.name==='AbortError'?'Request timed out. Please try again.':error.message);}
    finally {setBusy(false);notifyHeight();}
  }
  function invalidate(key='stale') {
    state.result=null;renderRecommendations();renderClusters();renderEvaluation();setStatus(key);
  }
  function markDirty() {
    state.dirty=true;renderDataHeader();invalidate('edited');
    $('matrix-caption').textContent=`${fmt(state.data.users.length,0)} × ${fmt(state.data.books.length,0)} · ${fmt(state.data.ratings.length,0)} ${t('observed')}`;
  }
  function download(filename,value) {
    const url=URL.createObjectURL(new Blob([JSON.stringify(value,null,2)],{type:'application/json;charset=utf-8'}));
    const anchor=document.createElement('a');anchor.href=url;anchor.download=filename;document.body.appendChild(anchor);anchor.click();anchor.remove();setTimeout(()=>URL.revokeObjectURL(url),1000);
  }
  function importCollection(text) {
    try {
      const data=normalizeData(JSON.parse(text));
      if(data.users.length<2||data.books.length<2||data.users.length>120||data.books.length>120||data.ratings.length<5)throw new Error('Use 2–120 readers, 2–120 books and at least 5 ratings.');
      const userIds=new Set(),bookIds=new Set(),pairs=new Set(),genreVectors=new Set(),genres=new Set();
      for(const user of data.users){if(!user.id||user.id==='undefined'||userIds.has(user.id))throw new Error('Invalid or duplicate reader ID.');userIds.add(user.id);}
      for(const book of data.books){if(!book.id||book.id==='undefined'||bookIds.has(book.id))throw new Error('Invalid or duplicate book ID.');if(!book.genres.length||book.genres.some(genre=>!genre.trim()))throw new Error('Each book requires at least one nonempty genre.');bookIds.add(book.id);book.genres=[...new Set(book.genres)];book.genres.forEach(genre=>genres.add(genre));genreVectors.add(book.genres.slice().sort().join('\0'));}
      if(genres.size>12)throw new Error('Use no more than 12 distinct genre labels.');
      for(const rating of data.ratings){if(!userIds.has(rating.userId)||!bookIds.has(rating.bookId))throw new Error('A rating refers to an unknown reader or book.');if(!Number.isFinite(rating.rating)||rating.rating<1||rating.rating>5)throw new Error('Ratings must be from 1 to 5.');const pair=rating.userId+'\0'+rating.bookId;if(pairs.has(pair))throw new Error('Duplicate reader/book rating.');pairs.add(pair);}
      state.data=data;state.source='custom';state.dirty=true;state.userPage=0;state.bookPage=0;
      $('n-clusters').value=Math.min(Number($('n-clusters').value),genreVectors.size,12);
      updateUserOptions();state.result=null;renderAll();setStatus('imported');$('import-status').textContent=t('imported');
    } catch(error){$('import-status').textContent=t('invalidImport')+error.message;setStatus('invalidImport',true,error.message);}
  }
  let heightFrame;
  function notifyHeight() {
    if(window.parent===window)return;
    cancelAnimationFrame(heightFrame);
    heightFrame=requestAnimationFrame(()=>window.parent.postMessage({type:'genre-atlas:resize',height:document.documentElement.scrollHeight},'*'));
  }
  async function initialize() {
    setLanguage(state.lang);setBusy(true);setStatus('config');
    try {
      state.config=await api('config');
      const defaults=state.config.defaults || {};
      for(const [id,key] of [['neighbors','kNeighbors'],['n-clusters','nClusters'],['alpha','alpha'],['top-n','topN'],['seed','seed'],['test-fraction','testFraction']])if(defaults[key]!=null)$(id).value=defaults[key];
      $('alpha-output').textContent=pct($('alpha').value);setStatus('loadingData');
      state.data=normalizeData(await api('data'));state.original=structuredClone(state.data);updateUserOptions();
      if(state.data.users.some(user=>user.id===defaults.userId))$('user-id').value=defaults.userId;
      renderAll();setBusy(false);await analyze();
    } catch(error){setStatus('error',true,error.message);}
    finally {setBusy(false);notifyHeight();}
  }

  $('lang-en').addEventListener('click',()=>setLanguage('en'));$('lang-uk').addEventListener('click',()=>setLanguage('uk'));
  document.querySelectorAll('[data-tab]').forEach(button=>button.addEventListener('click',()=>{
    document.querySelectorAll('[data-tab]').forEach(tab=>{tab.classList.toggle('active',tab===button);if(tab===button)tab.setAttribute('aria-current','page');else tab.removeAttribute('aria-current');});
    document.querySelectorAll('.view').forEach(view=>view.classList.toggle('active',view.id==='view-'+button.dataset.tab));notifyHeight();
  }));
  $('experiment-form').addEventListener('submit',event=>{event.preventDefault();analyze();});
  for(const id of ['user-id','neighbors','n-clusters','alpha','top-n','seed','test-fraction'])$(id).addEventListener('change',()=>invalidate());
  $('alpha').addEventListener('input',()=>{$('alpha-output').textContent=pct($('alpha').value);});
  $('ratings-table').addEventListener('change',event=>{
    const input=event.target;if(!input.matches('input[data-user]'))return;
    const raw=input.value.trim(),rating=Number(raw);
    if(raw!==''&&(!Number.isFinite(rating)||rating<1||rating>5)){input.classList.add('invalid');setStatus('invalidRating',true);return;}
    input.classList.remove('invalid');state.data.ratings=state.data.ratings.filter(row=>!(row.userId===input.dataset.user&&row.bookId===input.dataset.book));
    if(raw!=='')state.data.ratings.push({userId:input.dataset.user,bookId:input.dataset.book,rating});markDirty();
  });
  for(const [id,key,delta] of [['prev-users','userPage',-1],['next-users','userPage',1],['prev-books','bookPage',-1],['next-books','bookPage',1]])$(id).addEventListener('click',()=>{state[key]+=delta;renderData();});
  $('reset-data').addEventListener('click',()=>{if(!state.original)return;state.data=structuredClone(state.original);state.source='synthetic';state.dirty=false;state.userPage=0;state.bookPage=0;state.result=null;updateUserOptions();$('n-clusters').value=state.config?.defaults?.nClusters || 6;renderAll();$('import-status').textContent='';$('import-json').value='';analyze();});
  $('export-results').addEventListener('click',()=>{if(state.result)download('genre-atlas-results.json',state.result);});
  $('export-data').addEventListener('click',()=>{if(state.data)download('genre-atlas-data.json',state.data);});
  $('import-data').addEventListener('click',()=>importCollection($('import-json').value));
  $('import-file').addEventListener('change',async event=>{const file=event.target.files?.[0];if(!file)return;try {if(file.size>5*1024*1024)throw new Error('Maximum file size is 5 MB.');const content=await file.text();$('import-json').value=content;importCollection(content);} catch(error){setStatus('invalidImport',true,error.message);} finally {event.target.value='';}});
  document.addEventListener('toggle',notifyHeight,true);
  if(typeof ResizeObserver!=='undefined')new ResizeObserver(notifyHeight).observe(document.body);
  initialize();
})();
