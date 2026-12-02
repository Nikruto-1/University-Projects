"""Check the final native Word/PDF export against the supplied coursework guide."""
from pathlib import Path
import json,re,zipfile
from pypdf import PdfReader
from docx import Document
from PIL import Image,ImageDraw

ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'deliverables';RESULTS=ROOT/'results';stem='Kursova_Market_Lens_Kosmachevskyi_Formatted_Corrected'
r=PdfReader(OUT/(stem+'.pdf'));doc=Document(OUT/(stem+'.docx'));build=json.loads((OUT/'report-build.json').read_text('utf-8'))
norm=lambda s:re.sub(r'\s+',' ',s).strip()
texts=[norm(p.extract_text()) for p in r.pages];checks=[]
def check(name,condition):
 if not condition:raise AssertionError(name)
 checks.append(name)
headings=[p.text for p in doc.paragraphs if p.style.name=='Heading 1']
starts={}
for h in headings:
 target=norm(h)
 candidates=[i+1 for i,s in enumerate(texts) if norm(re.sub(r'^\d+\s+','',s)).startswith(target)]
 check('unique body start '+h,len(candidates)==1);starts[h]=candidates[0]
chapters=[next(h for h in headings if h.startswith(str(i)+' ')) for i in [1,2,3]]
conclusion=next(h for h in headings if h.startswith('ЗАГАЛЬНІ'))
refs=next(h for h in headings if h.startswith('СПИСОК'))
appendix=next(h for h in headings if h.startswith('ДОДАТОК'))
lengths=[starts[chapters[i+1]]-starts[chapters[i]] for i in range(2)]+[starts[conclusion]-starts[chapters[2]]]
check('main part 50–60 pages',50<=sum(lengths)<=60)
check('each chapter at least 15 pages',all(x>=15 for x in lengths))
check('introduction 2–3 pages',2<=starts[chapters[0]]-starts['ВСТУП']<=3)
check('conclusions 2–3 pages',2<=starts[refs]-starts[conclusion]<=3)
check('appendices no more than quarter main',len(r.pages)-starts[appendix]+1<=sum(lengths)/4)
check('20–40 used sources',20<=len(build['sources'])<=40)
body=' '.join(texts[starts['ВСТУП']-1:starts[refs]-1]);citations=list(map(int,re.findall(r'\[(\d+)\]',body)))
check('citations in first-appearance order',list(dict.fromkeys(citations))==list(range(1,len(build['sources'])+1)))
check('no unresolved tokens or source keys','{{' not in body and not re.search(r'\[[a-z][a-z0-9]*\]',body))
check('A4',abs(doc.sections[0].page_width.cm-21)<.02 and abs(doc.sections[0].page_height.cm-29.7)<.02)
sec=doc.sections[0];check('margins 25/10/20/20 mm',all(abs(a-b)<.02 for a,b in [(sec.left_margin.cm,2.5),(sec.right_margin.cm,1),(sec.top_margin.cm,2),(sec.bottom_margin.cm,2)]))
normal=doc.styles['Normal'];check('TNR14 and 1.5 lines',normal.font.name=='Times New Roman' and normal.font.size.pt==14 and normal.paragraph_format.line_spacing==1.5)
check('no added body paragraph spacing',(normal.paragraph_format.space_before or 0)==0 and (normal.paragraph_format.space_after or 0)==0)
with zipfile.ZipFile(OUT/(stem+'.docx')) as z:
 xml=z.read('word/document.xml').decode();check('native populated Word TOC',' TOC ' in xml and 'PAGEREF' in xml);check('23 bibliography entries',len(build['sources'])==23)
for typ in ['table','figure']:
 nums=[x[1] for x in build['exhibits'] if x[0]==typ]
 for chapter in ['1','2','3']:
  actual=[int(x.split('.')[1]) for x in nums if x.startswith(chapter+'.')]
  if actual:check(typ+' numbering starts chapter.0 for '+chapter,actual==list(range(len(actual))))
check('RTF signature',(OUT/(stem+'.rtf')).read_bytes().startswith(b'{\\rtf'))
cover=texts[0]
check('full institute name','Навчально-науковий інститут комп’ютерних систем' in cover)
check('correct supervisor','Микола РУДНІЧЕНКО, к.т.н., доцент' in cover)
check('no grade field','оцінк' not in cover.lower())
for number in ['А.1','А.2']:
 check('listing caption '+number,any(p.text.startswith('Лістинг '+number+' – ') for p in doc.paragraphs))
 check('listing body reference '+number,'лістингу '+number in body)
code_runs=[run for p in doc.paragraphs for run in p.runs if run.font.name=='Courier New' and run.text.strip()]
check('listings Courier New 10',bool(code_runs) and all(run.font.size.pt==10 for run in code_runs))
check('listing syntax highlighting',len({str(run.font.color.rgb) for run in code_runs})>=3)
check('listing quarter-point rules',xml.count('w:sz="2"')>=4)
report={'passed':len(checks),'checks':checks,'pages':len(r.pages),'main_pages':sum(lengths),'chapter_pages':lengths,'intro_pages':starts[chapters[0]]-starts['ВСТУП'],'conclusion_pages':starts[refs]-starts[conclusion],'sources':len(build['sources']),'body_starts':starts,'visual_review':'Final PDF pages rendered with Poppler; reviewed separately.'}
(RESULTS/'report-verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),'utf-8')
pages=sorted((RESULTS/'rendered').glob('corrected-*.png'))
check('all final pages rendered',len(pages)==len(r.pages))
for start in range(0,len(pages),4):
 ims=[Image.open(p).convert('RGB') for p in pages[start:start+4]];w,h=ims[0].size
 sheet=Image.new('RGB',(w*2,(h+24)*2),'#ddd');draw=ImageDraw.Draw(sheet)
 for j,im in enumerate(ims):
  x=(j%2)*w;y=(j//2)*(h+24);sheet.paste(im,(x,y+24));draw.text((x+8,y+5),str(start+j+1),fill='black')
 sheet.save(RESULTS/'rendered'/f'corrected-review-{start//4+1:02}.jpg',quality=90)
print(json.dumps({k:v for k,v in report.items() if k in ['passed','pages','main_pages','chapter_pages','intro_pages','conclusion_pages','sources']},ensure_ascii=False))
