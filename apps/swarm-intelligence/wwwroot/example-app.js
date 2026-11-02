'use strict';
const kind=document.documentElement.dataset.example;
const isTsp=kind==='tsp';
const $=id=>document.getElementById(id);
let language='en',config=null,result=null,busy=false;
try{const q=new URLSearchParams(location.search).get('lang');language=q==='uk'?'uk':q==='en'?'en':localStorage.getItem('workedExample.language')==='uk'?'uk':'en';}catch{}
const strings={
 en:{back:'Back to individual assignment',eyebrow:'COMPUTATIONAL TECHNOLOGIES / HANDOUT EXAMPLE',tspTitle:'One tour. Three swarm methods.',rastriginTitle:'Exploring the Rastrigin landscape.',tspSubtitle:'The exact ten points from work 01, with ACO, permutation PSO and ABC running on C#.',rastriginSubtitle:'The complete Generational GA and Memetic GA example from work 02, implemented in C#.',assignment:'Assignment from the handout',tspCondition:'Repeat the worked travelling salesman example. Find a closed Euclidean tour through all ten supplied points with ACO, permutation PSO and ABC; compare the best route lengths.',rastriginCondition:'Repeat the worked experiment: minimize the ten-dimensional Rastrigin function on [−5.12, 5.12] with Generational GA and Memetic GA. Compare final quality, execution time, efficiency and convergence over repeated runs.',tspScope:'ACO: 30 ants, α=1, β=5, ρ=0.5, Q=100. PSO: 40 particles, w=0.8, c1=c2=1.5. ABC: 40 sources, limit=50. The Held–Karp reference is calculated outside every heuristic timer. C# Random does not reproduce Python random bit for bit.',rastriginScope:'Full class-based version from the handout: 60 individuals, crossover 0.9, mutation 0.1 with σ=0.1, tournament size 3 and one elite. Memetic GA additionally applies 30 Gaussian local-search attempts with σ=0.05 to five top individuals per generation. C# uses paired seeds and a known zero reference without injecting the optimum into either population.',settings:'Experiment settings',iterations:'Iterations',generations:'Generations',population:'Population',repeats:'Repeats per method',seed:'Starting seed',run:'Run C# experiment ↗',running:'Computing on C#…',ready:'Ready for an experiment',empty:'Run the experiment to calculate real results.',connection:'Connecting to the C# server…',complete:'Completed on C#. Download JSON to retain the full results.',download:'Download full JSON',source:'MEASURED RESULTS / C#',best:'Best value found',reference:'Exact / known reference',algorithms:'Algorithms',totalRuns:'Measured runs',summary:'Repeated-run summary',method:'Method',mean:'Mean best ± sample SD',minimum:'Minimum',maximum:'Maximum',time:'Time ± sample SD · ms',evaluations:'Mean objective evaluations',efficiency:'Mean efficiency · 1/(value·s)',convergence:'Mean best-so-far convergence',generationAxis:'Generation',iterationAxis:'Iteration',distribution:'Final-value distributions',timeChart:'Mean execution time',efficiencyChart:'Mean efficiency',routes:'Best measured closed tours',coordinates:'Coordinates of the best measured solutions',dimension:'Dimension',runDetails:'Every measured run',value:'Best value',seedLabel:'Seed',timeLabel:'Time · ms',evaluationLabel:'Objective evaluations',notes:'How to read the results',tspNotes:'Distances use the units of the supplied coordinates. Each city is visited exactly once and the tour returns to its start. The exact reference is a separate calculation; a heuristic may miss it. Histories include iteration zero. Repeats use consecutive seeds. ABC freezes roulette weights and their sum for each observer phase.',rastriginNotes:'f(x)=10n+Σ[xᵢ²−10cos(2πxᵢ)], n=10. Lower is better; the known minimum is zero at x=0. Histories include generation zero. The full handout version refreshes fitness after local search. Box plots use interpolated quartiles, 1.5×IQR whiskers and individual outliers.',timingNotes:'Timers include initialization and optimization, but exclude JIT warmup, HTTP, serialization and the exact reference. Mean efficiency is the mean of 1/((best+10⁻¹²)×seconds) over runs. Timing and efficiency depend on the server and are not a claim about industrial performance. SD is undefined for one run.',author:'Created by Mykola Kosmachevskyi · АД-221',invalid:'Check the integer settings and their bounds.',failed:'The C# server could not complete the experiment.',busy:'Another example is running. Try again after it finishes.',unit:'coordinate units',minimumLabel:'Minimum'},
 uk:{back:'До індивідуального завдання',eyebrow:'ОБЧИСЛЮВАЛЬНІ ТЕХНОЛОГІЇ / ПРИКЛАД ІЗ МЕТОДИЧКИ',tspTitle:'Один маршрут. Три ройові методи.',rastriginTitle:'Дослідження функції Растрігіна.',tspSubtitle:'Саме десять точок із роботи 01; ACO, перестановочний PSO та ABC обчислюються на C#.',rastriginSubtitle:'Повний приклад Generational GA і Memetic GA з роботи 02, реалізований мовою C#.',assignment:'Завдання з методички',tspCondition:'Повторити практичний приклад задачі комівояжера. Для десяти заданих точок знайти замкнений евклідів маршрут методами ACO, перестановочного PSO та ABC і порівняти найкращі довжини.',rastriginCondition:'Повторити практичний експеримент: мінімізувати десятивимірну функцію Растрігіна на [−5.12, 5.12] генераційним і меметичним GA. Порівняти якість, час, ефективність та збіжність за серією повторів.',tspScope:'ACO: 30 мурах, α=1, β=5, ρ=0.5, Q=100. PSO: 40 частинок, w=0.8, c1=c2=1.5. ABC: 40 джерел, limit=50. Еталон Гелда–Карпа обчислюється поза таймерами евристик. C# Random не повторює бітову послідовність Python random.',rastriginScope:'Повна версія з класами наприкінці методички: 60 особин, схрещування 0.9, мутація 0.1 із σ=0.1, турнір із трьох особин та одна еліта. Меметичний GA додатково виконує 30 гаусових локальних спроб із σ=0.05 для п’яти найкращих особин покоління. У C# використано парні seed; відомий нульовий еталон не підставляється в популяції.',settings:'Параметри експерименту',iterations:'Ітерацій',generations:'Поколінь',population:'Популяція',repeats:'Повторів кожного методу',seed:'Початковий seed',run:'Виконати на C# ↗',running:'Обчислюється на C#…',ready:'Готово до експерименту',empty:'Запустіть експеримент для отримання фактичних результатів.',connection:'З’єднання із сервером C#…',complete:'Обчислено на C#. Завантажте JSON, щоб зберегти повні результати.',download:'Завантажити повний JSON',source:'ФАКТИЧНІ РЕЗУЛЬТАТИ / C#',best:'Найкраще знайдене значення',reference:'Точний / відомий еталон',algorithms:'Алгоритмів',totalRuns:'Виміряних запусків',summary:'Підсумок повторних запусків',method:'Метод',mean:'Середнє найкраще ± вибіркове SD',minimum:'Мінімум',maximum:'Максимум',time:'Час ± вибіркове SD · мс',evaluations:'Середня кількість оцінювань',efficiency:'Середня ефективність · 1/(значення·с)',convergence:'Середня збіжність найкращого значення',generationAxis:'Покоління',iterationAxis:'Ітерація',distribution:'Розподіл кінцевих значень',timeChart:'Середній час виконання',efficiencyChart:'Середня ефективність',routes:'Найкращі виміряні замкнені маршрути',coordinates:'Координати найкращих знайдених розв’язків',dimension:'Вимір',runDetails:'Кожний фактично виміряний запуск',value:'Найкраще значення',seedLabel:'Seed',timeLabel:'Час · мс',evaluationLabel:'Оцінювань функції',notes:'Як читати результати',tspNotes:'Довжина вимірюється в одиницях заданих координат. Кожна точка відвідується один раз із поверненням до початку. Точний еталон є окремим обчисленням; евристика може його не досягнути. Історія містить ітерацію 0, повтори використовують послідовні seed. В ABC ваги рулетки та їхня сума фіксуються для фази спостерігачів.',rastriginNotes:'f(x)=10n+Σ[xᵢ²−10cos(2πxᵢ)], n=10. Менше — краще; відомий мінімум дорівнює нулю при x=0. Історія містить покоління 0. У повному прикладі пристосованість оновлюється після локального пошуку. Діаграми розмаху: інтерпольовані квартилі, вуса 1.5×IQR та окремі викиди.',timingNotes:'Час включає ініціалізацію й оптимізацію; прогрів JIT, HTTP, серіалізація та точний еталон виключені. Середня ефективність — середнє 1/((best+10⁻¹²)×секунди) за запусками. Час та ефективність залежать від сервера і не характеризують промислову продуктивність. Для одного запуску SD не визначено.',author:'Виконав Микола Космачевський · АД-221',invalid:'Перевірте цілі параметри та їхні межі.',failed:'Сервер C# не зміг виконати експеримент.',busy:'Інший приклад ще обчислюється. Повторіть після його завершення.',unit:'од. координат',minimumLabel:'Мінімум'}
};
const t=key=>strings[language][key]??key;
strings.en.tspTimingNotes='Timers include initialization and optimization, but exclude JIT warmup, HTTP, serialization and the exact reference. Reported time depends on the server. SD is undefined for one run.';
strings.uk.tspTimingNotes='Час включає ініціалізацію й оптимізацію; прогрів JIT, HTTP, серіалізація та точний еталон виключені. Виміряний час залежить від сервера. Для одного запуску SD не визначено.';
const name=id=>({aco:'ACO',pso:'Permutation PSO',abc:'ABC',generational:'Generational GA',memetic:'Memetic GA'}[id]??id);
const colors=['#176f75','#745cc3','#c48738'];
const esc=x=>String(x??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const number=(v,d=3)=>v==null?'—':new Intl.NumberFormat(language==='uk'?'uk-UA':'en-US',{maximumFractionDigits:d}).format(v);
const sd=values=>{if(values.length<2)return null;const mean=values.reduce((s,v)=>s+v,0)/values.length;return Math.sqrt(values.reduce((s,v)=>s+(v-mean)**2,0)/(values.length-1));};
function translate(){
 document.documentElement.lang=language;
 document.querySelectorAll('[data-t]').forEach(e=>e.textContent=t(e.dataset.t));
 $('title').textContent=t(isTsp?'tspTitle':'rastriginTitle');$('subtitle').textContent=t(isTsp?'tspSubtitle':'rastriginSubtitle');
 $('condition').textContent=t(isTsp?'tspCondition':'rastriginCondition');$('scope').textContent=t(isTsp?'tspScope':'rastriginScope');$('modelNotes').textContent=t(isTsp?'tspNotes':'rastriginNotes');
 document.querySelector('[data-t="timingNotes"]').textContent=t(isTsp?'tspTimingNotes':'timingNotes');
 $('budgetLabel').textContent=t(isTsp?'iterations':'generations');$('back').href='./?lang='+language;
 $('run').textContent=t(busy?'running':'run');document.querySelectorAll('[data-language]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.language===language)));
 document.title=(isTsp?'TSP':'Rastrigin')+' · '+t('assignment')+' · Master’s Hub';
 if(result)render();else $('empty').textContent=t('empty');
}
function svgFrame(title,body,width=620,height=290){return `<svg viewBox="0 0 ${width} ${height}" role="img" aria-label="${esc(title)}">${body}</svg>`;}
function lineChart(){
 const width=620,height=290,left=58,right=15,top=20,bottom=38,w=width-left-right,h=height-top-bottom;
 const max=Math.max(1,...result.algorithms.flatMap(a=>a.meanHistory)),last=result.algorithms[0].meanHistory.length-1;
 const x=i=>left+i/Math.max(last,1)*w,y=v=>top+(1-v/(max*1.05))*h;let body='';
 for(let i=0;i<=4;i++){const value=max*i/4,yy=y(value);body+=`<line x1="${left}" y1="${yy}" x2="${width-right}" y2="${yy}" class="grid"/><text x="${left-8}" y="${yy+4}" text-anchor="end">${esc(number(value,1))}</text><text x="${x(Math.round(last*i/4))}" y="${height-12}" text-anchor="middle">${Math.round(last*i/4)}</text>`;}
 result.algorithms.forEach((a,i)=>body+=`<polyline points="${a.meanHistory.map((v,j)=>`${x(j)},${y(v)}`).join(' ')}" stroke="${colors[i]}" fill="none" stroke-width="2.5"/>`);
 $('convergence').innerHTML=svgFrame(t('convergence'),body);
}
function barChart(id,key,title){
 const max=Math.max(1e-12,...result.algorithms.map(a=>a[key]))*1.15;let body='';
 result.algorithms.forEach((a,i)=>{const x=90+i*220,height=a[key]/max*185;body+=`<rect x="${x}" y="${230-height}" width="120" height="${height}" rx="5" fill="${colors[i]}"/><text x="${x+60}" y="${218-height}" text-anchor="middle">${esc(number(a[key]))}</text><text x="${x+60}" y="260" text-anchor="middle">${esc(name(a.algorithm))}</text>`;});
 $(id).innerHTML=svgFrame(title,body,620,290);
}
function boxChart(){
 const values=result.algorithms.flatMap(a=>a.runs.map(r=>r.best));const max=Math.max(1,...values)*1.15;
 const y=v=>230-v/max*190;const q=(v,p)=>{const n=(v.length-1)*p,k=Math.floor(n);return v[k]+(v[Math.min(k+1,v.length-1)]-v[k])*(n-k);};let body='';
 for(let i=0;i<=4;i++){const v=max*i/4;body+=`<line x1="55" y1="${y(v)}" x2="600" y2="${y(v)}" class="grid"/><text x="48" y="${y(v)+4}" text-anchor="end">${esc(number(v,1))}</text>`;}
 result.algorithms.forEach((a,i)=>{const v=a.runs.map(r=>r.best).sort((x,y)=>x-y),q1=q(v,.25),median=q(v,.5),q3=q(v,.75),iqr=q3-q1;
 const inliers=v.filter(x=>x>=q1-1.5*iqr&&x<=q3+1.5*iqr),low=inliers[0],high=inliers.at(-1),x=150+i*230;
 body+=`<line x1="${x}" y1="${y(low)}" x2="${x}" y2="${y(high)}" stroke="${colors[i]}"/><path d="M${x-25},${y(low)}h50 M${x-25},${y(high)}h50" stroke="${colors[i]}"/><rect x="${x-48}" y="${y(q3)}" width="96" height="${Math.max(1,y(q1)-y(q3))}" fill="${colors[i]}22" stroke="${colors[i]}"/><line x1="${x-48}" y1="${y(median)}" x2="${x+48}" y2="${y(median)}" stroke="${colors[i]}" stroke-width="3"/><text x="${x}" y="260" text-anchor="middle">${esc(name(a.algorithm))}</text>`;
 v.filter(x=>x<low||x>high).forEach(v=>body+=`<circle cx="${x}" cy="${y(v)}" r="4" fill="${colors[i]}"/>`);
 });$('distribution').innerHTML=svgFrame(t('distribution'),body);
}
function bestRun(a){return a.runs.reduce((best,r)=>r.best<best.best?r:best);}
function details(){
 if(isTsp){
  const xs=result.points.map(p=>p[0]),ys=result.points.map(p=>p[1]),xmin=Math.min(...xs),xmax=Math.max(...xs),ymin=Math.min(...ys),ymax=Math.max(...ys);
  $('solutions').innerHTML=result.algorithms.map((a,i)=>{const r=bestRun(a),x=v=>25+(v-xmin)/(xmax-xmin)*300,y=v=>225-(v-ymin)/(ymax-ymin)*200;
   const route=[...r.tour,r.tour[0]];let body=`<polyline points="${route.map(j=>`${x(result.points[j][0])},${y(result.points[j][1])}`).join(' ')}" fill="none" stroke="${colors[i]}" stroke-width="2.5"/>`;
   result.points.forEach((p,j)=>body+=`<circle cx="${x(p[0])}" cy="${y(p[1])}" r="5" fill="${colors[i]}"/><text x="${x(p[0])+7}" y="${y(p[1])-7}">${j+1}</text>`);
   return `<article class="route"><h3>${name(a.algorithm)} · ${number(r.best)} ${t('unit')}</h3>${svgFrame(name(a.algorithm),body,350,250)}<p>Seed ${r.seed} · ${route.map(j=>j+1).join(' → ')}</p></article>`;
  }).join('');
 }else{
  $('solutions').innerHTML=`<div class="table-wrap"><table><thead><tr><th>${t('dimension')}</th>${result.algorithms.map(a=>`<th>${name(a.algorithm)}</th>`).join('')}<th>${t('reference')}</th></tr></thead><tbody>${Array.from({length:result.dimensions},(_,i)=>`<tr><td>x${i+1}</td>${result.algorithms.map(a=>`<td>${number(bestRun(a).solution[i],6)}</td>`).join('')}<td>0</td></tr>`).join('')}</tbody></table></div>`;
 }
}
function render(){
 $('results').hidden=false;$('empty').hidden=true;$('download').disabled=false;
 $('solutions').className=isTsp?'routes':'';
 $('metrics').innerHTML=[[t('best'),Math.min(...result.algorithms.map(a=>a.minBest))],[t('reference'),result.reference],[t('algorithms'),result.algorithms.length],[t('totalRuns'),result.algorithms.reduce((n,a)=>n+a.runs.length,0)]].map(([label,value])=>`<article class="metric"><span>${label}</span><strong>${number(value,4)}</strong></article>`).join('');
 $('summary').innerHTML=`<thead><tr><th>${t('method')}</th><th>${t('mean')}</th><th>${t('minimum')}</th><th>${t('maximum')}</th><th>${t('time')}</th><th>${t('evaluations')}</th>${isTsp?'':`<th>${t('efficiency')}</th>`}</tr></thead><tbody>${result.algorithms.map(a=>`<tr><th>${name(a.algorithm)}</th><td>${number(a.meanBest)} ± ${number(a.sdBest)}</td><td>${number(a.minBest)}</td><td>${number(a.maxBest)}</td><td>${number(a.meanElapsedMs)} ± ${number(sd(a.runs.map(r=>r.elapsedMs)))}</td><td>${number(a.meanEvaluations,1)}</td>${isTsp?'':`<td>${number(a.meanEfficiency)}</td>`}</tr>`).join('')}</tbody>`;
 $('legend').innerHTML=result.algorithms.map((a,i)=>`<span><i style="background:${colors[i]}"></i>${name(a.algorithm)}</span>`).join('');
 $('solutionsHeading').textContent=t(isTsp?'routes':'coordinates');lineChart();details();
 $('extraCharts').hidden=isTsp;if(!isTsp){boxChart();barChart('timeChart','meanElapsedMs',t('timeChart'));barChart('efficiencyChart','meanEfficiency',t('efficiencyChart'));}
 $('runs').innerHTML=`<thead><tr><th>${t('method')}</th><th>${t('seedLabel')}</th><th>${t('value')}</th><th>${t('timeLabel')}</th><th>${t('evaluationLabel')}</th></tr></thead><tbody>${result.algorithms.flatMap(a=>a.runs.map(r=>`<tr><td>${name(a.algorithm)}</td><td>${r.seed}</td><td>${number(r.best,6)}</td><td>${number(r.elapsedMs)}</td><td>${number(r.evaluations)}</td></tr>`)).join('')}</tbody>`;
}
async function run(event){
 event.preventDefault();if(busy||!config)return;
 const budget=Number($('budget').value),repeats=Number($('repeats').value),seed=Number($('seed').value),population=Number($('population').value);
 if(![budget,repeats,seed,population].every(Number.isInteger)){$('status').textContent=t('invalid');return;}
 const body=isTsp?{iterations:budget,repeats,seed}:{population,generations:budget,repeats,seed};
 busy=true;$('run').disabled=true;$('run').textContent=t('running');$('status').textContent=t('running');$('download').disabled=true;
 try{
  const response=await fetch(`api/examples/${kind}/run`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)});const data=await response.json();
  if(!response.ok)throw Error(response.status===429?t('busy'):response.status===400?t('invalid'):t('failed'));
  if(data.source!=='csharp'||data.kind!==kind||!data.algorithms?.length)throw Error(t('failed'));
  result=data;render();$('status').textContent=t('complete');
 }catch(error){$('status').textContent=error.message;$('download').disabled=!result;}
 finally{busy=false;$('run').disabled=false;$('run').textContent=t('run');}
}
document.querySelectorAll('[data-language]').forEach(button=>button.addEventListener('click',()=>{language=button.dataset.language;try{localStorage.setItem('workedExample.language',language);}catch{}translate();$('status').textContent=t(busy?'running':result?'complete':'ready');}));
$('form').addEventListener('submit',run);
$('download').addEventListener('click',()=>{if(!result)return;const url=URL.createObjectURL(new Blob([JSON.stringify(result,null,2)],{type:'application/json'}));const link=document.createElement('a');link.href=url;link.download=kind+'-handout-example.json';link.click();setTimeout(()=>URL.revokeObjectURL(url),1000);});
async function init(){
 translate();$('status').textContent=t('connection');$('populationField').hidden=isTsp;
 try{const response=await fetch(`api/examples/${kind}/config`);if(!response.ok)throw Error(t('failed'));config=await response.json();
  $('budget').value=isTsp?config.defaults.iterations:config.defaults.generations;$('budget').max=isTsp?500:400;
  $('repeats').value=config.defaults.repeats;$('repeats').max=isTsp?5:10;$('seed').value=config.defaults.seed;$('population').value=config.defaults.population??60;
  $('run').disabled=false;$('status').textContent=t('ready');
 }catch(error){$('status').textContent=t('failed');}
}
init();
