using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Controllers;
public class CalendarInput
{
    public int Id { get; set; }
    public int Version { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(300)] public string Location { get; set; } = "";
    public string StartDate { get; set; } = "";
    public string EndDate { get; set; } = "";
    public TimeOnly StartTime { get; set; } = new(9,0);
    public TimeOnly EndTime { get; set; } = new(10,0);
    public bool AllDay { get; set; }
    public bool IsPrivate { get; set; }
    public bool Completed { get; set; }
    public string Color { get; set; } = "green";
}
public record CalendarPage(DateTime First, DateTime GridStart, int Days, List<CalendarEvent> Events, Dictionary<string,string> People, string UserId, bool Admin, string Query, string Filter, string Mode);
[Authorize]
public class CalendarController(AppDb db) : Controller
{
    string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public IQueryable<CalendarEvent> Visible() => db.CalendarEvents.Where(x=>!x.IsPrivate || x.OwnerId==Uid);
    bool CanEdit(CalendarEvent e) => e.OwnerId==Uid || (!e.IsPrivate && User.IsInRole("Admin"));
    public IActionResult Index(int? year,int? month)=>RedirectToAction("Index","Activities",new{view="calendar",year,month});
    [HttpPost] public Task<IActionResult> Save(CalendarInput input)=>Task.FromResult<IActionResult>(StatusCode(410,"نسخهٔ جدید فعال است؛ صفحه را تازه کنید و از ثبت فعالیت استفاده کنید."));
    [HttpPost] public Task<IActionResult> Delete(int id,int version)=>Task.FromResult<IActionResult>(StatusCode(410,"ویرایش و حذف از تقویم یکپارچه انجام می‌شود؛ صفحه را تازه کنید."));
    public async Task<IActionResult> Export()
    {
        static string Escape(string s)=>s.Replace("\\","\\\\").Replace("\r","").Replace("\n","\\n").Replace(";","\\;").Replace(",","\\,");
        var lines=new List<string>{"BEGIN:VCALENDAR","VERSION:2.0","PRODID:-//DaftarMan//Calendar//FA","CALSCALE:GREGORIAN"};
        foreach(var e in await Visible().OrderBy(x=>x.Start).ToListAsync()) {
            lines.AddRange(["BEGIN:VEVENT",$"UID:daftarman-{e.Id}@calendar",$"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}"]);
            if(e.AllDay)lines.AddRange([$"DTSTART;VALUE=DATE:{e.Start:yyyyMMdd}",$"DTEND;VALUE=DATE:{e.End.AddDays(1):yyyyMMdd}"]);
            else {var tz=TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");lines.AddRange([$"DTSTART:{TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(e.Start,DateTimeKind.Unspecified),tz):yyyyMMddTHHmmssZ}",$"DTEND:{TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(e.End,DateTimeKind.Unspecified),tz):yyyyMMddTHHmmssZ}"]);}
            lines.AddRange(["SUMMARY:"+Escape(e.Title),"DESCRIPTION:"+Escape(e.Description),"LOCATION:"+Escape(e.Location),"END:VEVENT"]);
        }
        lines.Add("END:VCALENDAR");
        // Fold on UTF-8 octet boundaries, as required by RFC 5545.
        var output=new StringBuilder();foreach(var line in lines){int bytes=0;foreach(var rune in line.EnumerateRunes()){if(bytes+rune.Utf8SequenceLength>75){output.Append("\r\n ");bytes=1;}output.Append(rune.ToString());bytes+=rune.Utf8SequenceLength;}output.Append("\r\n");}
        return File(Encoding.UTF8.GetBytes(output.ToString()),"text/calendar; charset=utf-8","daftar-calendar.ics");
    }
}
