using System.IO.Compression;
using System.Xml.Linq;
using DaftarMan.Models;
using System.Text.Json.Nodes;
namespace DaftarMan.Services;
public static class ExcelReport
{
    public static byte[] Build(List<WorkItem> items, Dictionary<string,string> people, Dictionary<int,JsonObject>? details = null, JsonObject? catalog = null)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true)) {
            void Part(string name, string xml) { using var writer = new StreamWriter(zip.CreateEntry(name).Open()); writer.Write(xml); }
            Part("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            Part("_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Part("xl/workbook.xml", "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"گزارش کارها\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Part("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XElement Row(IEnumerable<string> values, int row) => new(ns+"row", new XAttribute("r",row), values.Select((value,i)=>new XElement(ns+"c", new XAttribute("r",$"{(char)('A'+i)}{row}"), new XAttribute("t","inlineStr"), new XElement(ns+"is",new XElement(ns+"t", value)))));
            string Label(string category,string id) => UnifiedOffice.Array(catalog??new(),category).OfType<JsonObject>().FirstOrDefault(x=>UnifiedOffice.Text(x,"id")==id) is JsonObject entry ? UnifiedOffice.Text(entry,"name") : id;
            var headers=new[]{"شناسه","عنوان","مسئول فعلی","وضعیت","سررسید شمسی","دقایق کار","امتیاز کیفیت","نوع فعالیت","اهمیت","پروژه","مرحله","موضوعات","افراد مرتبط","ارکان و نهادها","تاریخ پایان","ساعت شروع","ساعت پایان","شرح","نتیجه","اقدام بعدی","حریم"};
            var data = new XElement(ns+"sheetData", Row(headers,1));
            for(var i=0;i<items.Count;i++) {
                var w=items[i];var meta=details?.GetValueOrDefault(w.Id)??new JsonObject();string Text(string key)=>UnifiedOffice.Text(meta,key);
                var type=Text("type") switch{"event"=>"جلسه","follow"=>"پیگیری","instruction"=>"دستور","resolution"=>"مصوبه","note"=>"یادداشت","special"=>"امر ویژه",_=>"کار"};
                var status=Text("status");var statusDefinition=UnifiedOffice.Array(catalog??new(),"statuses").OfType<JsonObject>().FirstOrDefault(x=>UnifiedOffice.Text(x,"id")==status);var phase=UnifiedOffice.Text(statusDefinition??new(),"phase",status);var shown=UnifiedOffice.Status(phase)==w.Status&&status!=""?status:UnifiedOffice.StatusId(w,meta);var project=UnifiedOffice.Array(catalog??new(),"projects").OfType<JsonObject>().FirstOrDefault(p=>UnifiedOffice.Text(p,"id")==Text("projectId"));var stage=UnifiedOffice.Array(project??new(),"stages").OfType<JsonObject>().FirstOrDefault(s=>UnifiedOffice.Text(s,"id")==Text("stageId"));
                string Join(string key,string category)=>string.Join("، ",UnifiedOffice.Array(meta,key).Select(x=>Label(category,x?.ToString()??"")));
                var date=Text("type")=="note"&&Text("date")==""?"":Persian.Date(w.DueDate);var end=Text("endDate")==""?"":Persian.Date(UnifiedOffice.Date(Text("endDate"),w.DueDate));
                data.Add(Row([w.Id.ToString(),w.Title,people.GetValueOrDefault(w.HolderId,"—"),catalog==null?Persian.Status(w.Status):Label("statuses",shown),date,w.Events.Sum(e=>e.Minutes).ToString(),w.Quality?.ToString()??"",type,Label("priorities",Text("priority")),Label("projects",Text("projectId")),stage==null?"":UnifiedOffice.Text(stage,"name"),Join("topicIds","topics"),string.Join("، ",UnifiedOffice.Array(meta,"people").OfType<JsonObject>().Select(p=>Label("people",UnifiedOffice.Text(p,"personId")))),Join("organIds","organs"),end,Text("time"),Text("endTime"),w.Description,Text("result"),Text("nextAction"),w.IsPrivate?"شخصی":"سازمانی"],i+2));
            }
            var sheet = new XElement(ns+"worksheet", new XElement(ns+"sheetViews",new XElement(ns+"sheetView",new XAttribute("workbookViewId",0),new XAttribute("rightToLeft",1))), new XElement(ns+"cols", new XElement(ns+"col",new XAttribute("min",1),new XAttribute("max",headers.Length),new XAttribute("width",25),new XAttribute("customWidth",1))),data,new XElement(ns+"autoFilter",new XAttribute("ref",$"A1:U{items.Count+1}")));
            Part("xl/worksheets/sheet1.xml",sheet.ToString());
        }
        return output.ToArray();
    }
}
