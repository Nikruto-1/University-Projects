using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace CareerMatch;

public static class ResumeReader
{
    public const long MaxBytes=5*1024*1024;
    public static object Read(byte[] bytes,string fileName)
    {
        string extension=Path.GetExtension(fileName).ToLowerInvariant(),text;
        if(bytes.Length==0||bytes.Length>MaxBytes)throw new ArgumentException("Розмір файла має бути від 1 байта до 5 МБ.");
        if(extension==".txt"){
            try{text=new UTF8Encoding(false,true).GetString(bytes).TrimStart('\uFEFF');}
            catch(DecoderFallbackException){throw new ArgumentException("TXT має бути у кодуванні UTF-8. Збережіть його як UTF-8 або завантажте DOCX/PDF.");}
        }
        else if(extension==".docx"){
            if(bytes.Length<4||bytes[0]!=0x50||bytes[1]!=0x4b)throw new ArgumentException("Файл не є коректним DOCX. Старий формат .doc потрібно зберегти як .docx.");
            using var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);
            if(zip.Entries.Count>2000||zip.Entries.Sum(e=>e.Length)>20*1024*1024)throw new ArgumentException("DOCX має надмірний розпакований обсяг.");
            var entry=zip.GetEntry("word/document.xml")??throw new ArgumentException("У DOCX не знайдено текстового документа.");
            if(entry.Length>2*1024*1024)throw new ArgumentException("Текстова частина DOCX завелика для резюме.");
            using var reader=XmlReader.Create(entry.Open(),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2*1024*1024});
            var xml=XDocument.Load(reader);XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            text=string.Join('\n',xml.Descendants(w+"p").Select(p=>string.Concat(p.Descendants().Where(n=>n.Name==w+"t"||n.Name==w+"tab"||n.Name==w+"br").Select(n=>n.Name==w+"t"?n.Value:" "))));
        }
        else if(extension==".pdf"){
            if(!Encoding.ASCII.GetString(bytes.Take(Math.Min(1024,bytes.Length)).ToArray()).Contains("%PDF-"))throw new ArgumentException("Файл не має заголовка PDF.");
            using var pdf=PdfDocument.Open(bytes);
            if(pdf.NumberOfPages>15)throw new ArgumentException("Для резюме підтримано PDF до 15 сторінок.");
            text=string.Join('\n',pdf.GetPages().Select(p=>ContentOrderTextExtractor.GetText(p)));
        }
        else throw new ArgumentException("Підтримано .pdf, .docx та .txt. Старий Word .doc збережіть у форматі .docx.");
        text=Regex.Replace(text.Replace("\0",""),@"[\t\p{Zs}]+"," ").Trim();
        if(string.IsNullOrWhiteSpace(text))throw new ArgumentException("Не знайдено текстового шару. PDF-скан або зображення потребує OCR; розпізнавання зображень у цій версії не виконується.");
        if(text.Length>16000)throw new ArgumentException("Витягнуто понад 16000 символів. Завантажте коротше резюме або вставте потрібний фрагмент.");
        bool uk=Regex.IsMatch(text,"[А-Яа-яІіЇїЄєҐґ]"),en=Regex.IsMatch(text,"[A-Za-z]");
        return new{text,characters=text.Length,format=extension.TrimStart('.'),languages=uk&&en?"uk/en":uk?"uk":"en",notice="Перевірте порядок рядків і навички після витягнення. Файл обробляється в пам’яті й не зберігається застосунком. Визначення мови приблизне; технічні назви часто англійські."};
    }
}
