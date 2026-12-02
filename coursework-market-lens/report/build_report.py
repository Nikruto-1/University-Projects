"""Build native Word coursework from recorded experiments and authored text."""
from pathlib import Path
import json,re,textwrap
from docx import Document
from docx.shared import Cm,Pt,RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH,WD_TAB_ALIGNMENT,WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.table import WD_TABLE_ALIGNMENT,WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.style import WD_STYLE_TYPE
from PIL import Image

ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'deliverables';OUT.mkdir(exist_ok=True)
read=lambda p:json.loads((ROOT/p).read_text('utf-8'))
e=read('results/experiment.json');v=read('results/verification.json');lv=read('results/live-verification.json');sources=read('report/sources.json')
fmt=lambda x,n=4:f'{x:.{n}f}'.replace('.',',')
ints=lambda x:f'{x:,}'.replace(',',' ')
tokens={k:ints(e[k]) for k in ['raw_rows','clean_rows','symbols','feature_rows','removed_rows']}
tokens.update(date_min=e['archive_period'][0],date_max=e['archive_period'][1],rounding_rows=ints(e['rounding_only_preserved']),duplicates=str(e['duplicate_keys']),missing_total=str(sum(e['missing'].values())),historical_checks=str(v['passed']),live_checks=str(lv['passed']),csv_mib=fmt(e['csv_bytes']/1048576,2),parquet_mib=fmt(e['parquet_bytes']/1048576,2),csv_ms=fmt(e['query_timings']['csv']['median_ms'],2),parquet_ms=fmt(e['query_timings']['parquet']['median_ms'],2),query_ratio=fmt(e['query_timings']['csv']['median_ms']/e['query_timings']['parquet']['median_ms'],2))
for name,m in e['folds'][-1]['models'].items():
 tokens[name+'_accuracy']=fmt(m['accuracy']);tokens[name+'_balanced']=fmt(m['balanced_accuracy'])
for name,b in e['bootstrap'].items():tokens[name+'_delta']=fmt(b['daily_macro_accuracy_delta']*100,3)
used=[]
def substitute(s):
 s=re.sub(r'\{\{(\w+)\}\}',lambda m:tokens[m[1]],s)
 def cite(m):
  key=m[1]
  if key not in sources:return m[0]
  if key not in used:used.append(key)
  return '['+str(used.index(key)+1)+']'
 return re.sub(r'\[([a-z][a-z0-9]*)\]',cite,s)

doc=Document();sec=doc.sections[0];sec.page_width=Cm(21);sec.page_height=Cm(29.7);sec.left_margin=Cm(2.5);sec.right_margin=Cm(1);sec.top_margin=Cm(2);sec.bottom_margin=Cm(2);sec.header_distance=Cm(1);sec.footer_distance=Cm(1);sec.different_first_page_header_footer=True
for name in ['Normal','Title','Heading 1','Heading 2','Heading 3','Caption']:
 st=doc.styles[name];st.font.name='Times New Roman';st.font.size=Pt(14);st.font.color.rgb=RGBColor(0,0,0)
 rf=st.element.get_or_add_rPr().get_or_add_rFonts()
 for attr in ['ascii','hAnsi','eastAsia','cs']:rf.set(qn('w:'+attr),'Times New Roman')
 for attr in ['asciiTheme','hAnsiTheme','eastAsiaTheme','cstheme']:
  if qn('w:'+attr) in rf.attrib:del rf.attrib[qn('w:'+attr)]
 pf=st.paragraph_format;pf.line_spacing=1.5;pf.space_before=Pt(0);pf.space_after=Pt(0);pf.first_line_indent=Cm(1.25);pf.widow_control=True
doc.styles['Normal'].paragraph_format.alignment=WD_ALIGN_PARAGRAPH.JUSTIFY
for name in ['Heading 1','Heading 2','Heading 3']:
 st=doc.styles[name];st.font.bold=True;pf=st.paragraph_format;pf.alignment=WD_ALIGN_PARAGRAPH.CENTER;pf.first_line_indent=Cm(0);pf.keep_with_next=True;pf.space_after=Pt(14)
doc.styles['Heading 1'].paragraph_format.page_break_before=True
doc.styles['Heading 2'].paragraph_format.space_before=Pt(14)
doc.styles['Caption'].paragraph_format.first_line_indent=Cm(0);doc.styles['Caption'].paragraph_format.alignment=WD_ALIGN_PARAGRAPH.CENTER
for n in [1,2]:
 name=f'toc {n}'
 st=doc.styles[name] if name in doc.styles else doc.styles.add_style(name,WD_STYLE_TYPE.PARAGRAPH)
 st.font.name='Times New Roman';st.font.size=Pt(14);pf=st.paragraph_format;pf.line_spacing=1;pf.space_after=Pt(3);pf.first_line_indent=Cm(0);pf.left_indent=Cm(.5 if n==2 else 0);pf.tab_stops.add_tab_stop(Cm(17.5),WD_TAB_ALIGNMENT.RIGHT,WD_TAB_LEADER.DOTS)
header=sec.header.paragraphs[0];header.alignment=WD_ALIGN_PARAGRAPH.RIGHT;header.paragraph_format.first_line_indent=Cm(0)
field=OxmlElement('w:fldSimple');field.set(qn('w:instr'),' PAGE ');header._p.append(field)
u=OxmlElement('w:updateFields');u.set(qn('w:val'),'true');doc.settings.element.append(u)
doc.core_properties.title='Інформаційна система аналізу та прогнозування динаміки фондового ринку на основі великих даних'
doc.core_properties.author='Микола Космачевський';doc.core_properties.subject='Курсова робота. Методи та інформаційні технології обробки великих даних'

def para(s='',center=False,bold=False):
 p=doc.add_paragraph(substitute(s));p.alignment=WD_ALIGN_PARAGRAPH.CENTER if center else WD_ALIGN_PARAGRAPH.JUSTIFY
 if center:p.paragraph_format.first_line_indent=Cm(0)
 if bold:
  for r in p.runs:r.bold=True
 return p
for text in ['МІНІСТЕРСТВО ОСВІТИ І НАУКИ УКРАЇНИ','НАЦІОНАЛЬНИЙ УНІВЕРСИТЕТ «ОДЕСЬКА ПОЛІТЕХНІКА»','Інститут комп’ютерних систем','Кафедра інформаційних технологій']:
 para(text,True)
for _ in range(3):para()
para('КУРСОВА РОБОТА',True,True)
para('з дисципліни «Методи та інформаційні технології обробки великих даних»',True)
para('на тему',True)
para('«Інформаційна система аналізу та прогнозування динаміки фондового ринку на основі великих даних»',True,True)
for _ in range(2):para()
for text in ['Виконав: здобувач групи АД-221','Космачевський Микола','Керівник: __________________________','Оцінка: ____________________________']:
 p=para(text);p.paragraph_format.left_indent=Cm(8);p.paragraph_format.first_line_indent=Cm(0);p.alignment=WD_ALIGN_PARAGRAPH.LEFT
for _ in range(3):para()
para('Одеса — 2026',True)
doc.add_page_break();para('ЗМІСТ',True,True)
p=para();p.paragraph_format.first_line_indent=Cm(0)
for typ,text in [('begin',None),(None,' TOC \\o "1-2" \\h \\z \\u '),('separate',None),('end',None)]:
 r=OxmlElement('w:r')
 if typ:
  el=OxmlElement('w:fldChar');el.set(qn('w:fldCharType'),typ)
 else:el=OxmlElement('w:instrText');el.set(qn('xml:space'),'preserve');el.text=text
 r.append(el);p._p.append(r)

exhibits=[];eq=0
def table(number,title,rows):
 p=para('Таблиця '+number+' – '+title,True);p.paragraph_format.keep_with_next=True;p.paragraph_format.space_before=Pt(14)
 t=doc.add_table(rows=0,cols=len(rows[0]));t.alignment=WD_TABLE_ALIGNMENT.CENTER;t.style='Table Grid';t.autofit=False
 n=len(rows[0]);widths={2:[6.5,11],3:[4.1,6.7,6.7],4:[4,4.4,4.7,4.4],5:[2.2,3.8,3.8,3.8,3.9],6:[2.4,3.1,3,3,3,3]}.get(n,[17.5/n]*n)
 for c,w in zip(t.columns,widths):c.width=Cm(w)
 for i,row in enumerate(rows):
  cells=t.add_row().cells
  trPr=cells[0]._tc.getparent().get_or_add_trPr();cant=OxmlElement('w:cantSplit');trPr.append(cant)
  if i==0:repeat=OxmlElement('w:tblHeader');trPr.append(repeat)
  for j,(cell,txt) in enumerate(zip(cells,row)):
   cell.width=Cm(widths[j]);cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
   p=cell.paragraphs[0];p.paragraph_format.first_line_indent=Cm(0);p.paragraph_format.line_spacing=1.5;p.paragraph_format.space_before=Pt(0);p.paragraph_format.space_after=Pt(0);p.alignment=WD_ALIGN_PARAGRAPH.LEFT
   p.paragraph_format.keep_with_next=(i<len(rows)-1)
   r=p.add_run(substitute(txt));r.font.name='Times New Roman';r.font.size=Pt(14);r.bold=(i==0)
 para().paragraph_format.space_after=Pt(0);exhibits.append(('table',number,title))

def figure(asset,number,title):
 path=ROOT/'results/figures'/(asset+'.png')
 if asset.startswith('screen-'):path=ROOT/'results/screenshots'/({'screen-market':'market','screen-live':'live','screen-experiments':'experiments'}[asset]+'.jpg')
 im=Image.open(path);w,h=im.size;width=min(17.5,11.8*w/h)
 p=para(center=True);p.paragraph_format.keep_with_next=True;p.paragraph_format.space_before=Pt(14);p.add_run().add_picture(str(path),width=Cm(width))
 p=para('Рисунок '+number+' – '+title,True);p.paragraph_format.space_after=Pt(14);exhibits.append(('figure',number,title))

def process(path):
 global eq
 lines=(ROOT/'report'/path).read_text('utf-8').splitlines();i=0
 while i<len(lines):
  s=lines[i].strip();i+=1
  if not s:continue
  if s.startswith('# '):doc.add_paragraph(substitute(s[2:]),style='Heading 1')
  elif s.startswith('## '):doc.add_paragraph(substitute(s[3:]),style='Heading 2')
  elif s.startswith('@table '):
   num,title=s[7:].split('|',1);rows=[]
   while lines[i].strip()!='@end':rows.append(lines[i].split('|'));i+=1
   i+=1;table(num,title,rows)
  elif s.startswith('@figure '):figure(*s[8:].split('|',2))
  elif s.startswith('@equation '):
   eq+=1;p=para();p.paragraph_format.first_line_indent=Cm(0);p.paragraph_format.tab_stops.add_tab_stop(Cm(8.7),WD_TAB_ALIGNMENT.CENTER);p.paragraph_format.tab_stops.add_tab_stop(Cm(17.5),WD_TAB_ALIGNMENT.RIGHT);p.add_run('\t')
   math=OxmlElement('m:oMath');mr=OxmlElement('m:r');mt=OxmlElement('m:t');mt.text=s[10:];mr.append(mt);math.append(mr);p._p.append(math);p.add_run('\t('+str(eq)+')')
  elif s.startswith('@generated '):
   what,num,title=s[11:].split('|',2)
   if what=='folds':
    rows=[['Рік','Рядків train','Рядків test','Остання навчальна ціль']]
    for f in e['folds']:rows.append([str(f['year']),ints(f['train_rows']),ints(f['test_rows']),f['train_last_target_date']])
   else:
    rows=[['Рік / модель','Accuracy','Balanced accuracy','ROC-AUC','Brier','Log loss']]
    for f in e['folds']:
     for name,m in f['models'].items():rows.append([str(f['year'])+' / '+{'baseline':'Base','logistic':'LR','forest':'RF'}[name]]+[fmt(m[k]) for k in ['accuracy','balanced_accuracy','roc_auc','brier','log_loss']])
   para('Позначення в таблиці: Base — базова частота, LR — логістична регресія, RF — випадковий ліс.') if what=='metrics' else None
   table(num,title,rows)
  else:para(s)

for path in ['intro.md','chapter1.md','chapter2.md','chapter3.md','conclusions.md']:process(path)
doc.add_paragraph('СПИСОК ВИКОРИСТАНИХ ДЖЕРЕЛ',style='Heading 1')
for i,key in enumerate(used,1):
 s=sources[key];text=str(i)+'. '+s['title']
 if s.get('url'):text+=' URL: '+s['url']+' (дата звернення: 02.12.2026).'
 p=para(text);p.paragraph_format.first_line_indent=Cm(0);p.paragraph_format.left_indent=Cm(.8);p.paragraph_format.first_line_indent=Cm(-.8)
doc.add_paragraph('ДОДАТОК А. ФРАГМЕНТИ ПРОГРАМНОЇ РЕАЛІЗАЦІЇ',style='Heading 1')
para('Наведено фрагменти фактичного вихідного коду. Повні модулі та результати перевірок входять до електронного комплекту. Передавання персонального ключа API для відтворення історичного експерименту не потрібне.')
for filename,start,end,title in [('pipeline.py','def build_features','def', 'А.1. Формування часових ознак'),('live.py','def normalize_trade','def','А.2. Нормалізація живої події')]:
 doc.add_paragraph(title,style='Heading 2');code=(ROOT/filename).read_text('utf-8');pos=code.find(start)
 if pos<0:raise ValueError(start)
 rest=code[pos:];match=re.search(r'\n(?:class |(?:async )?def )',rest[1:]);snippet=rest[:match.start()+1] if match else rest[:2500]
 for line in [part for original in snippet.rstrip().splitlines() for part in (textwrap.wrap(original.expandtabs(4),width=82,replace_whitespace=False,drop_whitespace=False,subsequent_indent='    ') or [''])]:
  p=para(line.expandtabs(4));p.alignment=WD_ALIGN_PARAGRAPH.LEFT;p.paragraph_format.first_line_indent=Cm(0);p.paragraph_format.line_spacing=1
  for r in p.runs:r.font.name='Courier New';r.font.size=Pt(10)
para('Для історичної перевірки запускається verify.py; контракт живого адаптера перевіряє verify_live.py. Підсумки збережено у results/verification.json і results/live-verification.json. Окремий файл live-provider-verification.json відрізняє реальне зовнішнє підключення від ізольованих контрактних тестів.')
doc.save(OUT/'Kursova_Market_Lens_Kosmachevskyi.docx')
(OUT/'report-build.json').write_text(json.dumps({'sources':used,'exhibits':exhibits,'tokens':tokens},ensure_ascii=False,indent=2),'utf-8')
print('Saved DOCX; sources:',len(used),'exhibits:',len(exhibits))
