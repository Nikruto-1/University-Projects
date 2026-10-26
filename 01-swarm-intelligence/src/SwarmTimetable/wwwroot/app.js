'use strict';

const appState = {
  view: 'overview', algorithm: 'cuckoo', group: 'all',
  result: null, config: null, comparison: null, busy: false, compareBusy: false,
  reportRows: []
};
const $ = id => document.getElementById(id);
const el = (selector, root = document) => root.querySelector(selector);
const many = (selector, root = document) => [...root.querySelectorAll(selector)];
const safe = value => String(value == null ? '' : value).replace(/[&<>"']/g, v => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[v]));
const names = { pso:'PSO', abc:'ABC', cuckoo:'Cuckoo Search' };
const fullNames = { pso:'Рій частинок (PSO)', abc:'Бджолина колонія (ABC)', cuckoo:'Пошук зозулі (Cuckoo Search)' };
const colors = { pso:'#6178dc', abc:'#d19c58', cuckoo:'#208a7c' };
const slots = ['Пн 08:30','Пн 10:25','Пн 12:20','Вт 08:30','Вт 10:25','Вт 12:20','Ср 08:30','Ср 10:25','Ср 12:20'];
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
  $('crumbCurrent').textContent = { overview:'Огляд', schedule:'Розклад занять', experiments:'Порівняння методів', theory:'Про роботу' }[name];
  $('sidebar').classList.remove('open');
  window.scrollTo({ top:0, behavior:'smooth' });
}
function selectAlgorithm(value) {
  appState.algorithm=value;
  many('[data-alg]').forEach(node => node.classList.toggle('active',node.dataset.alg===value));
  const param = $('algorithmParam');
  const data = {
    pso: { label:'Інерція частинки (w)', min:0, max:1, step:.05, val:.7, suffix:'w', help:'Рій частинок враховує найкращу позицію кожної частинки та досвід усього рою.' },
    abc: { label:'Межа без поліпшення (limit)', min:1, max:200, step:1, val:20, suffix:'limit', help:'Робочі й бджоли-спостерігачі покращують розклади, а розвідники замінюють невдалі рішення.' },
    cuckoo:{ label:'Імовірність відкидання (pa)', min:.01, max:.99, step:.05, val:.35, suffix:'pa', help:'Пошук зозулі вдосконалює варіанти розкладу й замінює слабкі рішення.' }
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
  if (!Number.isInteger(count) || count<5 || count>90 || !Number.isInteger(it) || it<5 || it>300 || !Number.isInteger(seed) || seed<0 || seed>1000000 || !Number.isFinite(parameter)) throw Error('Перевірте введені параметри.');
  return input;
}
async function requestJson(url, init) {
  const response = await fetch(url, init);
  let data;
  try { data = await response.json(); } catch { throw Error('Немає відповіді сервера C#. Перевірте, чи запущено dotnet run.'); }
  if (!response.ok) throw Error(data.error || 'Помилка виконання запиту.');
  return data;
}
function apiPost(path,data) { return requestJson(path,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)}); }
async function runOptimization() {
  if (appState.busy || appState.compareBusy) return;
  let params;
  try { params=readInput(); } catch (err) { notify(err.message,true); return; }
  const btn=$('runBtn'); appState.busy=true; btn.disabled=true; $('runBtnText').textContent='Обчислення на C#…';
  try {
    const result=await apiPost('/api/run',params);
    if (!Array.isArray(result.schedule) || !Array.isArray(result.history)) throw Error('Некоректні дані сервера.');
    appState.result=result; updateResult(); notify('Оптимізацію завершено: '+result.bestViolations+' порушень.');
  } catch(err) {
    notify(err.message+' Відкрийте проєкт через ASP.NET Core (.NET 8).',true);
  } finally { btn.disabled=false; appState.busy=false; $('runBtnText').textContent='Запустити оптимізацію'; }
}
function setStatus(id, num) {
  const node=$(id), bad=num>0;
  node.textContent=bad ? String(num)+' конфл.' : 'OK'; node.style.color=bad?'#b97d42':'#258872';
  const icon=el('.check-icon',node.parentElement);
  if (icon) { icon.textContent=bad?'!':'✓'; icon.classList.toggle('warn',bad); }
}
function updateResult() {
  const result = appState.result;
  if (!result) return;
  const sample = result.source==='report_example';
  $('resultStatus').innerHTML=sample?'<span class="status-dot"></span> Приклад зі звіту':'<span class="status-dot"></span> Обчислено на C#';
  $('statViolations').textContent=result.bestViolations;
  $('statViolationsHelp').textContent=result.bestViolations===0?'Коректний розклад':'Виявлено обмеження';
  $('statLessons').innerHTML=result.schedule.length+'<span class="stat-unit">/ 18</span>';
  $('statIterations').textContent=result.iterations;
  $('statAlgorithm').textContent=names[result.algorithm]||result.algorithm;
  $('statTime').textContent=sample?'—':result.elapsedMs;
  $('statTimeHelp').textContent=sample?'Після нового запуску':'Мілісекунд на сервері C#';
  $('chartAlgo').textContent=names[result.algorithm]||'Cuckoo';
  const faultyLessons=new Set((result.conflicts||[]).flatMap(c=>c.lessons||[]));
  const percent=Math.round(100*Math.max(0,result.schedule.length-faultyLessons.size)/Math.max(1,result.schedule.length));
  $('qualityRate').textContent=percent+'%';
  $('qualityRate').closest('.quality-ring').style.setProperty('--percent',percent+'%');
  const counts = {room:0,teacher:0,group:0,capacity:0,unavailable:0};
  (result.conflicts||[]).forEach(c => {if (counts[c.type]!==undefined) counts[c.type]++;});
  setStatus('roomStatus',counts.room); setStatus('teacherStatus',counts.teacher);
  setStatus('groupStatus',counts.group); setStatus('otherStatus',counts.capacity+counts.unavailable);
  $('scheduleStatus').textContent=sample?'Збережений приклад':'Поточний запуск: '+names[result.algorithm];
  $('scheduleViolationCaption').textContent='Порушень: '+result.bestViolations;
  el('.summary-dot').classList.toggle('green',result.bestViolations===0);
  if (result.history&&result.history.length>1) drawChart('convergenceChart',[{key:'violations',name:'Порушення',values:result.history,color:colors[result.algorithm]||colors.cuckoo}]);
  else $('convergenceChart').innerHTML='<div class="chart-empty"><div class="empty-chart-icon">⌁</div><b>Дані очікують на запуск</b><span>Натисніть «Запустити оптимізацію», щоб побачити реальний графік.</span></div>';
  renderSchedule(); renderRows(); renderConflicts();
}
function renderSchedule() {
  const out=$('timetable');
  const schedule=(appState.result?.schedule || []).filter(item => appState.group==='all' || item.group===appState.group);
  const days=['ПОНЕДІЛОК','ВІВТОРОК','СЕРЕДА'];
  let html='<div class="t-head first">ЧАС</div>'+days.map(day=>'<div class="t-head">'+day+'</div>').join('');
  for(let time=0;time<3;time++){
    html+='<div class="t-time">'+safe(['08:30','10:25','12:20'][time])+'<small>'+String(time+1)+' пара</small></div>';
    for(let day=0;day<3;day++){
      const index=day*3+time;
      const lessons=schedule.filter(row=>row.slot===index).sort((a,b)=>a.group.localeCompare(b.group));
      html+='<div class="t-slot">'+(lessons.length?lessons.map(row=>'<div class="class-chip group-'+safe(row.group)+'"><strong>'+safe(row.subject)+'</strong><span>'+safe(row.group)+' · '+safe(row.roomName)+' · '+safe(row.teacher)+'</span></div>').join(''):'<span class="empty-slot">—</span>')+'</div>';
    }
  }
  out.innerHTML=html;
}
function renderRows() {
  const schedule=(appState.result?.schedule||[]).slice().sort((a,b)=>a.slot-b.slot||a.group.localeCompare(b.group));
  $('lessonsRows').innerHTML=schedule.map(item=>'<tr><td>'+item.id+'</td><td class="subject-cell">'+safe(item.subject)+'</td><td><span class="group-label">'+safe(item.group)+'</span></td><td>'+safe(item.teacher)+'</td><td>'+safe(item.slotLabel)+'</td><td>'+safe(item.roomName)+'</td><td>'+item.students+'</td></tr>').join('');
}
function renderConflicts(){
  const arr=appState.result?.conflicts||[];
  $('conflictList').innerHTML=arr.length?arr.map(c=>'<div class="conflict-item">⚠ '+safe(c.detail)+'</div>').join(''):'<div class="conflict-empty"><i>✓</i> Конфліктів не виявлено. Усі обмеження виконуються.</div>';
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
  $(mountId).innerHTML='<svg class="chart-svg" role="img" aria-label="Залежність кількості порушень від ітерацій" viewBox="0 0 '+width+' '+height+'" preserveAspectRatio="none">'+markup+'</svg>';
}
function renderReport(){
  $('compareRows').innerHTML=appState.reportRows.map(row=>{
    const algorithm = row['Алгоритм']==='Cuckoo'?'cuckoo':row['Алгоритм'].toLowerCase();
    const success=Number(row['Успішні запуски, %']);
    return '<tr><td><span class="method-pill '+safe(algorithm)+'">'+safe(row['Алгоритм'])+'</span></td><td>'+safe(row['Параметри'])+'</td><td><strong>'+safe(row['Середнє порушень'])+'</strong></td><td>'+safe(row['Найкраще'])+'</td><td>'+safe(row['Найгірше'])+'</td><td><span class="success-track"><span style="width:'+success+'%"></span></span><strong>'+success+'%</strong></td></tr>';
  }).join('');
}
async function compareAlgorithms(){
  if(appState.compareBusy||appState.busy)return;
  let input;
  try {input=readInput();input.repeats=Number($('repeats').value);} catch (err) {notify(err.message,true);return;}
  const btn=$('compareBtn');appState.compareBusy=true;btn.disabled=true;btn.querySelector('span').textContent='Виконується…';
  try {
    const comparison=await apiPost('/api/compare',input);
    appState.comparison=comparison;
    $('compareSubtitle').textContent='Реальний розрахунок на C#: '+comparison.repeats+' повторів кожного методу, '+comparison.iterations+' ітерацій, '+comparison.agents+' агентів';
    $('compareLabel').textContent='LIVE / C#';
    $('compareRows').innerHTML=comparison.algorithms.map(row=>'<tr><td><span class="method-pill '+row.algorithm+'">'+names[row.algorithm]+'</span></td><td>'+comparison.agents+' агентів / '+comparison.iterations+' ітерацій</td><td><strong>'+row.average.toFixed(2)+'</strong></td><td>'+row.best+'</td><td>'+row.worst+'</td><td><span class="success-track"><span style="width:'+row.successRate+'%"></span></span><strong>'+row.successRate+'%</strong></td></tr>').join('');
    drawChart('compareChart',comparison.algorithms.map(row=>({name:names[row.algorithm],values:row.history,color:colors[row.algorithm]})));
    notify('Порівняння завершено: '+comparison.algorithms.length+' методи × '+comparison.repeats+' запусків.');
  } catch(err){notify(err.message+' Відкрийте сайт через ASP.NET Core (.NET 8).',true);}
  finally{btn.disabled=false;appState.compareBusy=false;btn.querySelector('span').textContent='Порівняти методи';}
}
function exportCSV(){
  const data=appState.result?.schedule;
  if (!data?.length){notify('Немає розкладу для експорту.',true);return;}
  const headers=['№','Дисципліна','Група','Викладач','Час','Аудиторія','Студенти'];
  const lines=[headers,...data.map(r=>[r.id,r.subject,r.group,r.teacher,r.slotLabel,r.roomName,r.students])];
  const content='\uFEFF'+lines.map(arr=>arr.map(value=>'"'+String(value).replace(/"/g,'""')+'"').join(';')).join('\r\n');
  const blob=new Blob([content],{type:'text/csv;charset=utf-8'});
  const a=document.createElement('a'); a.href=URL.createObjectURL(blob); a.download='rozklad_variant_9.csv';
  document.body.appendChild(a); a.click(); a.remove(); setTimeout(()=>URL.revokeObjectURL(a.href),1000);
  notify('Розклад збережено у CSV.');
}
async function init(){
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
  appState.result=window.SWARM_SAMPLE || null;
  if (appState.result) updateResult();
  else notify('Не вдалося завантажити демонстраційний розклад.',true);
  try {appState.config=await requestJson('/api/config');} catch { /* Публічний статичний перегляд без C# API */ }
  appState.reportRows=window.SWARM_REPORT_ROWS || [];
  renderReport();
}
init();
