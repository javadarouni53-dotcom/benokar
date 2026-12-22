using System.Security.Claims;
using System.Text;
using DaftarMan.Data;
using DaftarMan.Models;
using DaftarMan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace DaftarMan.Controllers;
[Authorize]
public class WorkController(AppDb db, Workflow workflow, AppStorage storage) : Controller
{
    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Admin => User.IsInRole("Admin");
    private IQueryable<WorkItem> Visible => workflow.Visible(Uid, Admin).Where(w => !db.ActivityDetails.Any(d => d.WorkItemId == w.Id && d.Json.Contains("\"deleted\":true")));
    private async Task People() { ViewBag.People = await db.Users.ToDictionaryAsync(p => p.Id, p => p.DisplayName); ViewBag.Uid = Uid; }
    public IActionResult Index(string? q,string? filter)=>RedirectToAction("Index","Activities",new{q,filter});
    [HttpGet] public async Task<IActionResult> Create(int? parentId)
    {
        await People(); ViewBag.Parents = await Visible.Select(w => new { w.Id, w.Title }).ToListAsync();
        return View(new WorkItem { DueDate = Persian.Today.AddDays(3), ParentId = parentId });
    }
    [HttpPost] public async Task<IActionResult> Create([Bind("Title,Description,AssigneeId,IsPrivate,ParentId,Priority")] WorkItem input, string due)
    {
        try {
            input.DueDate = Persian.Parse(due);
            if (input.Priority < 1 || input.Priority > 3) throw new InvalidOperationException("اولویت نامعتبر است.");
            if (input.IsPrivate) { input.AssigneeId = Uid; input.ParentId = null; }
            else {
                if (!await db.Users.AnyAsync(p => p.Id == input.AssigneeId && (p.Id == Uid || Admin || p.ManagerId == Uid))) throw new InvalidOperationException("گیرنده باید خودتان یا زیرمجموعهٔ شما باشد.");
                if (input.ParentId != null && !await Visible.AnyAsync(w => w.Id == input.ParentId && !w.IsPrivate && w.Status != WorkStatus.Completed)) throw new InvalidOperationException("کار والد معتبر نیست.");
            }
        } catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException or InvalidOperationException) { ModelState.AddModelError("", ex.Message); }
        if (!ModelState.IsValid) { await People(); ViewBag.Parents = await Visible.Select(w => new { w.Id, w.Title }).ToListAsync(); return View(input); }
        input.OwnerId = Uid; input.HolderId = input.AssigneeId;
        input.Events.Add(new WorkEvent { ActorId = Uid, Action = "create", Note = "ثبت و ارجاع اولیه" });
        input.Stages.Add(new WorkStage { PersonId = input.HolderId });
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.WorkItems.Add(input); await db.SaveChangesAsync();
        if (input.AssigneeId != Uid) { db.Referrals.Add(new Referral { WorkItemId = input.Id, FromId = Uid, ToId = input.AssigneeId }); await db.SaveChangesAsync(); }
        await transaction.CommitAsync();
        TempData["Success"] = "کار ثبت شد."; return RedirectToAction(nameof(Details), new { id = input.Id });
    }
    public async Task<IActionResult> Details(int id)
    {
        var w = await Visible.Include(w => w.Events).Include(w => w.Stages).Include(w => w.Files).FirstOrDefaultAsync(w => w.Id == id);
        if (w == null) return NotFound();
        await People(); ViewBag.Targets = await db.Users.Where(p => p.ManagerId == Uid && p.Id != Uid).ToListAsync();
        ViewBag.Children = await Visible.Where(x => x.ParentId == id).ToListAsync();
        return View(w);
    }
    [HttpPost] public async Task<IActionResult> Act(int id, int version, string operation, string? note, string? target, int minutes, int? quality)
    {
        var w = await Visible.Include(w => w.Events).Include(w => w.Stages).FirstOrDefaultAsync(w => w.Id == id);
        if (w == null) return NotFound();
        try {
            if (w.Version != version) throw new InvalidOperationException("کار تغییر کرده است؛ صفحه را تازه کنید.");
            if ((note?.Length ?? 0) > 8000 || quality is < 1 or > 5) throw new InvalidOperationException("متن یا امتیاز نامعتبر است.");
            if ((operation == "submit" || operation == "approve") && await db.WorkItems.AnyAsync(x => x.ParentId == id && x.Status != WorkStatus.Completed)) throw new InvalidOperationException("ابتدا زیرکارها باید تکمیل شوند.");
            await workflow.Act(w, Uid, operation, note ?? "", target, minutes, quality);
            TempData["Success"] = "عملیات ثبت شد.";
        } catch (DbUpdateConcurrencyException) { TempData["Error"] = "کار هم‌زمان تغییر کرده؛ دوباره بررسی کنید."; }
        catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpPost, RequestSizeLimit(11_000_000)] public async Task<IActionResult> Upload(int id, IFormFile file)
    {
        var w = await Visible.Include(w => w.Files).Include(w => w.Events).FirstOrDefaultAsync(w => w.Id == id);
        if (w == null) return NotFound();
        if (w.HolderId != Uid || w.Status == WorkStatus.Completed) return Forbid();
        if (file == null || file.Length < 1 || file.Length > 10_000_000 || w.Files.Count >= 20) { TempData["Error"] = "حداکثر ۲۰ پیوست، هرکدام تا ۱۰ مگابایت."; return RedirectToAction(nameof(Details), new { id }); }
        var stored = Guid.NewGuid().ToString("N");
        var folder = storage.Folder("uploads"); Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, stored);
        await using (var stream = System.IO.File.Create(path)) await file.CopyToAsync(stream);
        w.Files.Add(new WorkFile { Name = Path.GetFileName(file.FileName), StoredName = stored });
        w.Events.Add(new WorkEvent { ActorId = Uid, Action = "file", Note = Path.GetFileName(file.FileName) }); w.Version++;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { System.IO.File.Delete(path); TempData["Error"] = "کار تغییر کرده؛ بارگذاری را تکرار کنید."; }
        return RedirectToAction(nameof(Details), new { id });
    }
    public async Task<IActionResult> Download(int id, int fileId)
    {
        var w = await Visible.Include(x => x.Files).FirstOrDefaultAsync(x => x.Id == id);
        var f = w?.Files.FirstOrDefault(x => x.Id == fileId);
        if (f == null) return NotFound();
        return PhysicalFile(Path.Combine(storage.Folder("uploads"), f.StoredName), "application/octet-stream", f.Name);
    }
    public IActionResult Reports()=>RedirectToAction("Index","Activities",new{view="reports"});
    public async Task<IActionResult> ExportXlsx()
    {
        var people = await db.Users.ToDictionaryAsync(p => p.Id, p => p.DisplayName);
        var items = await Visible.Include(w => w.Events).ToListAsync();
        var ids=items.Select(w=>w.Id).ToList();
        var details=(await db.ActivityDetails.Where(d=>ids.Contains(d.WorkItemId)).ToListAsync()).ToDictionary(d=>d.WorkItemId,d=>UnifiedOffice.Object(d.Json));
        var catalog=await db.OfficeCatalogs.SingleOrDefaultAsync(x=>x.Id==1);
        return File(ExcelReport.Build(items, people,details,catalog==null?null:UnifiedOffice.Object(catalog.Json)), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "daftar-report.xlsx");
    }
    public async Task<IActionResult> Export()
    {
        var people = await db.Users.ToDictionaryAsync(p => p.Id, p => p.DisplayName);
        var list = await Visible.Include(w => w.Events).ToListAsync();
        string Cell(string v) { if (v.Length > 0 && "=+-@\t\r".Contains(v[0])) v = "'" + v; return "\"" + v.Replace("\"", "\"\"") + "\""; }
        var lines = new List<string> { "شناسه,عنوان,مسئول,وضعیت,سررسید,دقایق کار,امتیاز" };
        lines.AddRange(list.Select(w => string.Join(",", w.Id, Cell(w.Title), Cell(people[w.HolderId]), Cell(Persian.Status(w.Status)), Persian.Date(w.DueDate), w.Events.Sum(e => e.Minutes), w.Quality?.ToString() ?? "")));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", lines))).ToArray(), "text/csv; charset=utf-8", "daftar-report.csv");
    }
}
