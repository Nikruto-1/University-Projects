import sys,json,pathlib,urllib.request,urllib.error,uuid,io,zipfile
from docx import Document
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from pypdf import PdfReader,PdfWriter
ROOT=pathlib.Path(__file__).resolve().parents[1];FIX=ROOT/'tests'/'fixtures';FIX.mkdir(exist_ok=True)
pdfmetrics.registerFont(TTFont('TestTimes',r'C:\Windows\Fonts\times.ttf'))
texts={'uk':'Резюме розробника. C#, ASP.NET Core, EF Core, SQL, Git. Досвід створення вебсервісів.','en':'Developer resume. C#, ASP.NET Core, EF Core, SQL, Git. Experience building web services.'}
for lang,text in texts.items():
 doc=Document();doc.add_heading('CV / Резюме',0);table=doc.add_table(rows=1,cols=1);table.cell(0,0).text=text;doc.save(FIX/f'resume-{lang}.docx')
 c=canvas.Canvas(str(FIX/f'resume-{lang}.pdf'));c.setFont('TestTimes',14);c.drawString(35,760,'CV / Резюме');c.setFont('TestTimes',10);c.drawString(35,730,text);c.save()
c=canvas.Canvas(str(FIX/'image-only.pdf'));c.rect(30,600,300,100,fill=1);c.save()
writer=PdfWriter();writer.append(str(FIX/'resume-en.pdf'));writer.encrypt('example-password');writer.write(str(FIX/'encrypted.pdf'))
checked=[]
def upload(name,data,expected=200):
 boundary=uuid.uuid4().hex;body=(f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{name}"\r\nContent-Type: application/octet-stream\r\n\r\n').encode()+data+f'\r\n--{boundary}--\r\n'.encode()
 req=urllib.request.Request((sys.argv[1] if len(sys.argv)>1 else 'http://127.0.0.1:5086/')+'api/resume/extract',data=body,headers={'Content-Type':'multipart/form-data; boundary='+boundary})
 try:
  with urllib.request.urlopen(req,timeout=20) as r:code=r.status;obj=json.load(r)
 except urllib.error.HTTPError as e:code=e.code;obj=json.load(e)
 assert code==expected,(name,code,obj);checked.append(name+' HTTP '+str(code));return obj
for lang,text in texts.items():
 for ext in ['pdf','docx']:
  obj=upload(f'resume-{lang}.{ext}',(FIX/f'resume-{lang}.{ext}').read_bytes());assert 'ASP.NET Core' in obj['text'] and 'EF Core' in obj['text'];assert ('розробника' if lang=='uk' else 'Developer') in obj['text'];checked.append('Unicode text preserved '+lang+' '+ext)
upload('image-only.pdf',(FIX/'image-only.pdf').read_bytes(),400)
upload('encrypted.pdf',(FIX/'encrypted.pdf').read_bytes(),400)
upload('fake.pdf',b'not a PDF',400);upload('legacy.doc',b'not DOCX',400);upload('large.txt',b'x'*(5*1024*1024+1),400)
upload('long.txt',b'a'*16001,400);upload('uk.txt',texts['uk'].encode(),200)
z=io.BytesIO()
with zipfile.ZipFile(z,'w') as archive:archive.writestr('wrong.xml','<p/>')
upload('missing.docx',z.getvalue(),400)
result={'passed':len(checked),'checks':checked,'formats':['PDF text layer','DOCX including tables','UTF-8 TXT'],'languages':['Ukrainian','English'],'limits':'5 MiB; 16000 characters; 15 PDF pages. Image-only/encrypted/corrupt files rejected.'}
(ROOT/'results'/'file-import-verification.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),'utf-8');print(json.dumps(result,ensure_ascii=False,indent=2))
