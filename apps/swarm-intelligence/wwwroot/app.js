'use strict';

const appState = {
  view: 'overview', algorithm: 'cuckoo', group: 'all',
  result: null, config: null, comparison: null, busy: false, compareBusy: false
};
const $ = id => document.getElementById(id);
const el = (selector, root = document) => root.querySelector(selector);
const many = (selector, root = document) => [...root.querySelectorAll(selector)];
const safe = value => String(value == null ? '' : value).replace(/[&<>"']/g, v => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[v]));
const names = { pso:'PSO', abc:'ABC', cuckoo:'Cuckoo Search' };
const fullNames = { pso:swarmText("Рій частинок (PSO)","Particle swarm (PSO)"), abc:swarmText("Бджолина колонія (ABC)","Artificial bee colony (ABC)"), cuckoo:swarmText("Пошук зозулі (Cuckoo Search)","Cuckoo Search") };
const colors = { pso:'#6178dc', abc:'#d19c58', cuckoo:'#208a7c' };
const slots = [swarmText("Пн 08:30","Mon 08:30"),swarmText("Пн 10:25","Mon 10:25"),swarmText("Пн 12:20","Mon 12:20"),swarmText("Вт 08:30","Tue 08:30"),swarmText("Вт 10:25","Tue 10:25"),swarmText("Вт 12:20","Tue 12:20"),swarmText("Ср 08:30","Wed 08:30"),swarmText("Ср 10:25","Wed 10:25"),swarmText("Ср 12:20","Wed 12:20")];
let toastTimeout;

function notify(message, isError=false) {
  const node = $('toast');
  node.textContent = message; node.classList.toggle('error',isError); node.classList.add('show');
  clearTimeout(toastTimeout); toastTimeout=setTimeout(() => node.classList.remove('show'), 4300);
}

function showView(name) {
  if (!['overview','schedule','experiments','theory'].includes(name)) return;
  appState.view = name;
  many('.page-view').forEach(node => node.classList.toggle('active', node.id === 'view-' + name));
  many('[data-view]').forEach(node => node.classList.toggle('active', node.dataset.view === name));
  $('crumbCurrent').textContent = { overview:swarmText("Огляд","Overview"), schedule:swarmText("Розклад занять","Timetable"), experiments:swarmText("Порівняння методів","Method comparison"), theory:swarmText("Про роботу","About this work") }[name];
  $('sidebar').classList.remove('open');
  window.scrollTo({ top:0, behavior:'smooth' });
}
function selectAlgorithm(value) {
  appState.algorithm=value;
  many('[data-alg]').forEach(node => node.classList.toggle('active',node.dataset.alg===value));
  const param = $('algorithmParam');
  const data = {
    pso: { label:swarmText("Інерція частинки (w)","Particle inertia (w)"), min:0, max:1, step:.05, val:.7, suffix:'w', help:swarmText("Рій частинок враховує найкращу позицію кожної частинки та досвід усього рою.","Particles use their personal best position and the best position of the swarm.") },
    abc: { label:swarmText("Межа без поліпшення (limit)","Unsuccessful-trial limit"), min:1, max:200, step:1, val:20, suffix:'limit', help:swarmText("Робочі й бджоли-спостерігачі покращують розклади, а розвідники замінюють невдалі рішення.","Employed and observer bees improve timetables; scouts replace stagnating sources.") },
    cuckoo:{ label:swarmText("Імовірність відкидання (pa)","Abandonment probability (pa)"), min:.01, max:.99, step:.05, val:.35, suffix:'pa', help:swarmText("Пошук зозулі вдосконалює варіанти розкладу й замінює слабкі рішення.","Cuckoo search improves candidate timetables and replaces weak solutions.") }
  }[value];
  $('paramLabel').textContent=data.label;
  param.min=data.min; param.max=data.max; param.step=data.step; param.value=data.val;
  $('paramSuffix').textContent=data.suffix;
  $('algorithmHelp').textContent=data.help;
}
function readInput() {
  const count = Number($('agents').value), it = Number($('iterations').value), seed = Number($('seed').value), parameter = Number($('algorithmParam').value);
  const input = { algorithm:appState.algorithm, agents:count, iterations:it, seed, w:.7, c1:1.4, c2:1.4, limit:20, pa:.35, lambda:1.5 };
  if (appState.algorithm==='pso') input.w=parameter;
  if (appState.algorithm==='abc') input.limit=parameter;
  if (appState.algorithm==='cuckoo') input.pa=parameter;
  if (!Number.isInteger(count) || count<5 || count>90 || !Number.isInteger(it) || it<5 || it>300 || !Number.isInteger(seed) || seed<0 || seed>1000000 || !Number.isFinite(parameter)) throw Error(swarmText("Перевірте введені параметри.","Check the entered settings."));
  return input;
}
async function requestJson(url, init) {
  const response = await fetch(url, init);
  let data;
  try { data = await response.json(); } catch { throw Error(swarmText("Сервер C# не повернув коректну відповідь. Оновіть сторінку та повторіть запит.","The C# server returned an invalid response. Reload the page and try again.")); }
  if (!response.ok) throw Error(swarmLabel(data.error) || swarmText("Помилка виконання запиту.","The request failed."));
  return data;
}
function apiPost(path,data) { return requestJson(path,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)}); }
async function runOptimization() {
  if (appState.busy || appState.compareBusy) return;
  let params;
  try { params=readInput(); } catch (err) { notify(err.message,true); return; }
  const btn=$('runBtn'); appState.busy=true; btn.disabled=true; $('runBtnText').textContent=swarmText("Обчислення на C#…","Computing in C#…");
  try {
    const result=await apiPost('api/run',params);
    if (!Array.isArray(result.schedule) || !Array.isArray(result.history)) throw Error(swarmText("Некоректні дані сервера.","Invalid server data."));
    appState.result=result; updateResult(); notify(swarmText("Оптимізацію завершено: ","Optimization complete: ")+result.bestViolations+swarmText(" порушень."," violations."));
  } catch(err) {
    notify(err.message,true);
  } finally { btn.disabled=false; appState.busy=false; $('runBtnText').textContent=swarmText("Запустити оптимізацію","Run optimization"); }
}
function setStatus(id, num) {
  const node=$(id), bad=num>0;
  node.textContent=bad ? String(num)+swarmText(" конфл."," conflicts") : 'OK'; node.style.color=bad?'#b97d42':'#258872';
  const icon=el('.check-icon',node.parentElement);
  if (icon) { icon.textContent=bad?'!':'✓'; icon.classList.toggle('warn',bad); }
}
function updateResult() {
  const result = appState.result;
  if (!result) return;
  const sample = result.source==='demo';
  $('resultStatus').innerHTML=sample?swarmText("<span class=\"status-dot\"></span> Демонстраційний приклад","<span class=\"status-dot\"></span> Saved demonstration"):swarmText("<span class=\"status-dot\"></span> Обчислено на C#","<span class=\"status-dot\"></span> Computed in C#");
  $('statViolations').textContent=result.bestViolations;
  $('statViolationsHelp').textContent=result.bestViolations===0?swarmText("Коректний розклад","Feasible timetable"):swarmText("Виявлено обмеження","Constraint violations found");
  $('statLessons').innerHTML=result.schedule.length+'<span class="stat-unit">/ 18</span>';
  $('statIterations').textContent=result.iterations;
  $('statAlgorithm').textContent=names[result.algorithm]||result.algorithm;
  $('statTime').textContent=sample?'—':result.elapsedMs;
  $('statTimeHelp').textContent=sample?swarmText("Після нового запуску","Available after a new run"):swarmText("Мілісекунд на сервері C#","Milliseconds on the C# server");
  $('chartAlgo').textContent=names[result.algorithm]||'Cuckoo';
  const faultyLessons=new Set((result.conflicts||[]).flatMap(c=>c.lessons||[]));
  const percent=Math.round(100*Math.max(0,result.schedule.length-faultyLessons.size)/Math.max(1,result.schedule.length));
  $('qualityRate').textContent=percent+'%';
  $('qualityRate').closest('.quality-ring').style.setProperty('--percent',percent+'%');
  const counts = {room:0,teacher:0,group:0,capacity:0,unavailable:0};
  (result.conflicts||[]).forEach(c => {if (counts[c.type]!==undefined) counts[c.type]++;});
  setStatus('roomStatus',counts.room); setStatus('teacherStatus',counts.teacher);
  setStatus('groupStatus',counts.group); setStatus('otherStatus',counts.capacity+counts.unavailable);
  $('scheduleStatus').textContent=sample?swarmText("Демонстраційний приклад","Saved demonstration"):swarmText("Поточний запуск: ","Current run: ")+names[result.algorithm];
  $('scheduleViolationCaption').textContent=swarmText("Порушень: ","Violations: ")+result.bestViolations;
  el('.summary-dot').classList.toggle('green',result.bestViolations===0);
  if (result.history&&result.history.length>1) drawChart('convergenceChart',[{key:'violations',name:swarmText("Порушення","Violations"),values:result.history,color:colors[result.algorithm]||colors.cuckoo}]);
  else $('convergenceChart').innerHTML=swarmText("<div class=\"chart-empty\"><div class=\"empty-chart-icon\">⌁</div><b>Дані очікують на запуск</b><span>Натисніть «Запустити оптимізацію», щоб побачити реальний графік.</span></div>","<div class=\"chart-empty\"><div class=\"empty-chart-icon\">⌁</div><b>Ready for a run</b><span>Choose Run optimization to see the measured convergence curve.</span></div>");
  renderSchedule(); renderRows(); renderConflicts();
}
function renderSchedule() {
  const out=$('timetable');
  const schedule=(appState.result?.schedule || []).filter(item => appState.group==='all' || item.group===appState.group);
  const days=[swarmText("ПОНЕДІЛОК","MONDAY"),swarmText("ВІВТОРОК","TUESDAY"),swarmText("СЕРЕДА","WEDNESDAY")];
  let html=swarmText("<div class=\"t-head first\">ЧАС</div>","<div class=\"t-head first\">TIME</div>")+days.map(day=>'<div class="t-head">'+day+'</div>').join('');
  for(let time=0;time<3;time++){
    html+='<div class="t-time">'+safe(['08:30','10:25','12:20'][time])+'<small>'+String(time+1)+swarmText(" пара</small></div>"," class period</small></div>");
    for(let day=0;day<3;day++){
      const index=day*3+time;
      const lessons=schedule.filter(row=>row.slot===index).sort((a,b)=>a.group.localeCompare(b.group));
      html+='<div class="t-slot">'+(lessons.length?lessons.map(row=>'<div class="class-chip group-'+safe(row.group)+'"><strong>'+safe(swarmLabel(row.subject))+'</strong><span>'+safe(swarmLabel(row.group))+' · '+safe(row.roomName)+' · '+safe(swarmLabel(row.teacher))+'</span></div>').join(''):'<span class="empty-slot">—</span>')+'</div>';
    }
  }
  out.innerHTML=html;
}
function renderRows() {
  const schedule=(appState.result?.schedule||[]).slice().sort((a,b)=>a.slot-b.slot||a.group.localeCompare(b.group));
  $('lessonsRows').innerHTML=schedule.map(item=>'<tr><td>'+item.id+'</td><td class="subject-cell">'+safe(swarmLabel(item.subject))+'</td><td><span class="group-label">'+safe(swarmLabel(item.group))+'</span></td><td>'+safe(swarmLabel(item.teacher))+'</td><td>'+safe(swarmLabel(item.slotLabel))+'</td><td>'+safe(item.roomName)+'</td><td>'+item.students+'</td></tr>').join('');
}
function renderConflicts(){
  const arr=appState.result?.conflicts||[];
  $('conflictList').innerHTML=arr.length?arr.map(c=>'<div class="conflict-item">⚠ '+safe(swarmConflict(c))+'</div>').join(''):swarmText("<div class=\"conflict-empty\"><i>✓</i> Конфліктів не виявлено. Усі обмеження виконуються.</div>","<div class=\"conflict-empty\"><i>✓</i> No conflicts found. All modeled constraints are satisfied.</div>");
}
function drawChart(mountId,series){
  if (!series.length || !series[0].values?.length) return;
  const width=Math.max(280,Math.floor($(mountId).clientWidth)),height=230,left=38,right=16,top=15,bottom=28;
  const w=width-left-right,h=height-top-bottom;
  const max=Math.max(1,...series.flatMap(s=>s.values));
  const maxY=Math.max(1,Math.ceil(max*1.18));
  const maxX=Math.max(...series.map(s=>s.values.length-1),1);
  const x = index => left+(index/maxX)*w;
  const y = val => top+(1-val/maxY)*h;
  let markup='';
  for(let index=0;index<=4;index++){
    const v=maxY*(4-index)/4, yy=y(v);
    markup+='<line class="gridline" x1="'+left+'" y1="'+yy+'" x2="'+(left+w)+'" y2="'+yy+'"/><text x="'+(left-8)+'" y="'+(yy+4)+'" text-anchor="end">'+(Number.isInteger(v)?v:v.toFixed(1))+'</text>';
  }
  for(let i=0;i<=4;i++){
    const value=Math.round(maxX*i/4),xx=x(value);
    markup+='<text x="'+xx+'" y="'+(height-5)+'" text-anchor="middle">'+value+'</text>';
  }
  for(const s of series){
    const points=s.values.map((v,i)=>x(i).toFixed(1)+','+y(v).toFixed(1)).join(' ');
    markup+='<polyline class="plot-path" points="'+points+'" stroke="'+s.color+'"/>';
    const lastIdx=s.values.length-1;
    markup+='<circle cx="'+x(lastIdx)+'" cy="'+y(s.values[lastIdx])+'" r="4.5" fill="'+s.color+'" stroke="white" stroke-width="2"/>';
  }
  $(mountId).innerHTML=swarmText("<svg class=\"chart-svg\" role=\"img\" aria-label=\"Залежність кількості порушень від ітерацій\" viewBox=\"0 0 ","<svg class=\"chart-svg\" role=\"img\" aria-label=\"Violation count over iterations\" viewBox=\"0 0 ")+width+' '+height+'" preserveAspectRatio="none">'+markup+'</svg>';
}
function renderComparison(comparison){
    $('compareSubtitle').textContent=swarmText("Реальний розрахунок на C#: ","Computed in C#: ")+comparison.repeats+swarmText(" повторів кожного методу, "," repeats per method, ")+comparison.iterations+swarmText(" ітерацій, "," iterations, ")+comparison.agents+swarmText(" агентів"," agents");
    $('compareLabel').textContent='LIVE / C#';
    $('compareRows').innerHTML=comparison.algorithms.map(row=>'<tr><td><span class="method-pill '+row.algorithm+'">'+names[row.algorithm]+'</span></td><td>'+comparison.agents+swarmText(" агентів / "," agents / ")+comparison.iterations+swarmText(" ітерацій</td><td><strong>"," iterations</td><td><strong>")+row.average.toFixed(2)+'</strong></td><td>'+row.best+'</td><td>'+row.worst+'</td><td><span class="success-track"><span style="width:'+row.successRate+'%"></span></span><strong>'+row.successRate+'%</strong></td></tr>').join('');
    drawChart('compareChart',comparison.algorithms.map(row=>({name:names[row.algorithm],values:row.history,color:colors[row.algorithm]})));
}
async function compareAlgorithms(){
  if(appState.compareBusy||appState.busy)return;
  let input;
  try {input=readInput();input.repeats=Number($('repeats').value);} catch (err) {notify(err.message,true);return;}
  const btn=$('compareBtn');appState.compareBusy=true;btn.disabled=true;btn.querySelector('span').textContent=swarmText("Виконується…","Running…");
  try {
    const comparison=await apiPost('api/compare',input);
    appState.comparison=comparison;
    renderComparison(comparison);
    notify(swarmText("Порівняння завершено: ","Comparison complete: ")+comparison.algorithms.length+swarmText(" методи × "," methods × ")+comparison.repeats+swarmText(" запусків."," runs."));
  } catch(err){notify(err.message,true);}
  finally{btn.disabled=false;appState.compareBusy=false;btn.querySelector('span').textContent=swarmText("Порівняти методи","Compare methods");}
}
function exportCSV(){
  const data=appState.result?.schedule;
  if (!data?.length){notify(swarmText("Немає розкладу для експорту.","No timetable to export."),true);return;}
  const headers=['№',swarmText("Дисципліна","Subject"),swarmText("Група","Group"),swarmText("Викладач","Teacher"),swarmText("Час","Time"),swarmText("Аудиторія","Room"),swarmText("Студенти","Students")];
  const lines=[headers,...data.map(r=>[r.id,swarmLabel(r.subject),swarmLabel(r.group),swarmLabel(r.teacher),swarmLabel(r.slotLabel),r.roomName,r.students])];
  const content='\uFEFF'+lines.map(arr=>arr.map(value=>'"'+String(value).replace(/"/g,'""')+'"').join(';')).join('\r\n');
  const blob=new Blob([content],{type:'text/csv;charset=utf-8'});
  const a=document.createElement('a'); a.href=URL.createObjectURL(blob); a.download='rozklad_variant_9.csv';
  document.body.appendChild(a); a.click(); a.remove(); setTimeout(()=>URL.revokeObjectURL(a.href),1000);
  notify(swarmText("Розклад збережено у CSV.","Timetable saved as CSV."));
}
function swarmRenderLanguage(){
  const parameter=$('algorithmParam').value;selectAlgorithm(appState.algorithm);$('algorithmParam').value=parameter;
  swarmTranslateStatic();
  $('crumbCurrent').textContent=swarmLabel({overview:'Огляд',schedule:'Розклад занять',experiments:'Порівняння методів',theory:'Про роботу'}[appState.view]);
  if(appState.result)updateResult();if(appState.comparison)renderComparison(appState.comparison);
  document.querySelectorAll('[data-swarm-language]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.swarmLanguage===swarmLanguage)));
  $('handoutExampleLink').href='examples.html?lang='+swarmLanguage;
}
async function init(){
  document.querySelectorAll('[data-swarm-language]').forEach(button=>button.addEventListener('click',()=>{if(!appState.busy&&!appState.compareBusy){swarmSetLanguage(button.dataset.swarmLanguage);swarmRenderLanguage();}}));
  many('[data-view]').forEach(node=>node.addEventListener('click',()=>showView(node.dataset.view)));
  many('[data-go]').forEach(node=>node.addEventListener('click',()=>showView(node.dataset.go)));
  many('[data-alg]').forEach(node=>node.addEventListener('click',()=>selectAlgorithm(node.dataset.alg)));
  many('[data-group]').forEach(node=>node.addEventListener('click',()=>{
    appState.group=node.dataset.group;
    many('[data-group]').forEach(b=>b.classList.toggle('active',b.dataset.group===appState.group));
    renderSchedule();
  }));
  for(const id of ['agents','iterations'])$(id).addEventListener('input',()=>$(id+'Value').textContent=$(id).value);
  $('runBtn').addEventListener('click',runOptimization);
  $('compareBtn').addEventListener('click',compareAlgorithms);
  $('exportBtn').addEventListener('click',exportCSV);
  $('menuToggle').addEventListener('click',()=>$('sidebar').classList.toggle('open'));
  swarmRenderLanguage();
  appState.result=window.SWARM_SAMPLE || null;
  if (appState.result) updateResult();
  else notify(swarmText("Не вдалося завантажити демонстраційний розклад.","Could not load the saved demonstration."),true);
  try {appState.config=await requestJson('api/config');} catch { /* A saved example remains available if the server is temporarily unreachable. */ }
}
init();
